using FamilyBuilder.Models;

namespace FamilyBuilder.Services;

public class TreeLayoutService
{
    public const double CardWidth = 256;
    public const double CardHeight = 92;
    public const double ModernCardWidth = 196;
    public const double ModernCardHeight = 198;
    public const double HorizontalGap = 34;
    public const double SpouseGap = 40;
    public const double VerticalGap = 82;
    public const double PaddingX = 90;
    public const double PaddingY = 64;

    public TreeLayoutResult Compute(FamilyTreeData data, bool verticalCards = false)
    {
        var cardW = verticalCards ? ModernCardWidth : CardWidth;
        var cardH = verticalCards ? ModernCardHeight : CardHeight;

        var result = new TreeLayoutResult
        {
            CardWidth = cardW,
            CardHeight = cardH
        };
        if (data.People.Count == 0)
        {
            return result;
        }

        var byId = data.People.ToDictionary(p => p.Id);
        var generations = AssignGenerations(data.People, byId);

        // Group people into units (either a married pair or a single person) per generation.
        var maxGen = generations.Values.DefaultIfEmpty(0).Max();
        var rowUnits = new Dictionary<int, List<List<PersonNode>>>();

        for (var g = 0; g <= maxGen; g++)
        {
            rowUnits[g] = new List<List<PersonNode>>();
        }

        var placed = new HashSet<string>();
        foreach (var person in data.People.OrderBy(p => generations[p.Id]).ThenBy(p => p.BirthDate).ThenBy(p => p.FullName))
        {
            if (placed.Contains(person.Id))
                continue;

            var gen = generations[person.Id];
            var unit = new List<PersonNode> { person };
            placed.Add(person.Id);

            // Keep all unplaced same-generation partners grouped beside this person.
            foreach (var link in person.Partners)
            {
                if (byId.TryGetValue(link.PartnerId, out var partner)
                    && !placed.Contains(partner.Id)
                    && generations[partner.Id] == gen)
                {
                    unit.Add(partner);
                    placed.Add(partner.Id);
                }
            }

            rowUnits[gen].Add(unit);
        }

        // First pass: assign rough X positions per row.
        double GetUnitWidth(List<PersonNode> unit) =>
            unit.Count == 0 ? 0 : (unit.Count * cardW) + ((unit.Count - 1) * SpouseGap);

        var rowWidths = new Dictionary<int, double>();
        double maxRowWidth = 0;

        for (var g = 0; g <= maxGen; g++)
        {
            var units = rowUnits[g];
            if (units.Count == 0)
            {
                rowWidths[g] = 0;
                continue;
            }

            var w = units.Sum(GetUnitWidth) + HorizontalGap * (units.Count - 1);
            rowWidths[g] = w;
            if (w > maxRowWidth) maxRowWidth = w;
        }

        var nodeMap = new Dictionary<string, LayoutNode>();
        var totalWidth = Math.Max(900, maxRowWidth + PaddingX * 2);
        var totalHeight = Math.Max(560, (maxGen + 1) * cardH + maxGen * VerticalGap + PaddingY * 2);

        for (var g = 0; g <= maxGen; g++)
        {
            var units = rowUnits[g];
            if (units.Count == 0) continue;

            // Sort units after generation 0 by average X of their parents for cleaner lines.
            if (g > 0)
            {
                units.Sort((a, b) => GetParentAverageX(a, nodeMap, cardW).CompareTo(GetParentAverageX(b, nodeMap, cardW)));
            }

            var startX = (totalWidth - rowWidths[g]) / 2.0;
            var y = PaddingY + g * (cardH + VerticalGap);
            var cursorX = startX;

            foreach (var unit in units)
            {
                for (var i = 0; i < unit.Count; i++)
                {
                    var p = unit[i];
                    var node = new LayoutNode(p, cursorX, y, g);
                    nodeMap[p.Id] = node;
                    result.Nodes.Add(node);
                    cursorX += cardW + (i < unit.Count - 1 ? SpouseGap : 0);
                }

                cursorX += HorizontalGap;
            }
        }

        // Build partner connector lines.
        var drawnSpousePairs = new HashSet<string>();
        foreach (var node in result.Nodes)
        {
            foreach (var link in node.Person.Partners)
            {
                var sid = link.PartnerId;
                if (string.IsNullOrEmpty(sid) || !nodeMap.TryGetValue(sid, out var spouseNode))
                    continue;

                var pairKey = string.CompareOrdinal(node.Person.Id, sid) < 0
                    ? $"{node.Person.Id}|{sid}"
                    : $"{sid}|{node.Person.Id}";

                if (!drawnSpousePairs.Add(pairKey))
                    continue;

                var lineKind = link.Status switch
                {
                    RelationshipStatus.Divorced => "spouse-divorced",
                    RelationshipStatus.Widowed => "spouse-widowed",
                    _ => "spouse"
                };

                if (Math.Abs(node.Y - spouseNode.Y) < 1)
                {
                    var left = node.X <= spouseNode.X ? node : spouseNode;
                    var right = node.X <= spouseNode.X ? spouseNode : node;
                    result.Lines.Add(new LayoutLine(
                        left.X + cardW,
                        left.Y + cardH / 2.0,
                        right.X,
                        right.Y + cardH / 2.0,
                        lineKind));
                }
                else
                {
                    result.Lines.Add(new LayoutLine(
                        node.X + cardW / 2.0,
                        node.Y + cardH / 2.0,
                        spouseNode.X + cardW / 2.0,
                        spouseNode.Y + cardH / 2.0,
                        lineKind));
                }
            }
        }

        // Build parent-child orthogonal lines grouped by parent set.
        var childGroups = data.People
            .Where(p => p.ParentIds.Count > 0)
            .GroupBy(p => string.Join("|", p.ParentIds.Where(byId.ContainsKey).OrderBy(x => x)));

        foreach (var group in childGroups)
        {
            var parentIds = group.Key.Split('|', StringSplitOptions.RemoveEmptyEntries);
            var parentNodes = parentIds
                .Where(nodeMap.ContainsKey)
                .Select(id => nodeMap[id])
                .ToList();

            if (parentNodes.Count == 0)
                continue;

            double anchorX;
            double anchorY;

            if (parentNodes.Count == 2)
            {
                var left = parentNodes[0].X <= parentNodes[1].X ? parentNodes[0] : parentNodes[1];
                var right = parentNodes[0].X <= parentNodes[1].X ? parentNodes[1] : parentNodes[0];

                if (Math.Abs(left.Y - right.Y) < 1)
                {
                    anchorX = (left.X + cardW + right.X) / 2.0;
                    anchorY = left.Y + cardH / 2.0;
                }
                else
                {
                    // Anchor directly to the midpoint of the diagonal spouse connector line.
                    anchorX = ((left.X + cardW / 2.0) + (right.X + cardW / 2.0)) / 2.0;
                    anchorY = ((left.Y + cardH / 2.0) + (right.Y + cardH / 2.0)) / 2.0;
                }
            }
            else
            {
                anchorX = parentNodes.Average(n => n.X + cardW / 2.0);
                anchorY = parentNodes.Max(n => n.Y + cardH);
            }

            var childNodes = group
                .Where(c => nodeMap.ContainsKey(c.Id))
                .Select(c => nodeMap[c.Id])
                .ToList();

            if (childNodes.Count == 0)
                continue;

            var childTopY = childNodes.Min(c => c.Y);
            var busY = Math.Max(anchorY + 24, childTopY - (VerticalGap / 2.0));

            // Vertical trunk down from anchor to bus.
            result.Lines.Add(new LayoutLine(anchorX, anchorY, anchorX, busY, "parent"));

            var minBusX = Math.Min(anchorX, childNodes.Min(c => c.X + cardW / 2.0));
            var maxBusX = Math.Max(anchorX, childNodes.Max(c => c.X + cardW / 2.0));

            // Horizontal bus connecting trunk and all children.
            if (Math.Abs(maxBusX - minBusX) > 0.5)
            {
                result.Lines.Add(new LayoutLine(minBusX, busY, maxBusX, busY, "parent"));
            }

            // Vertical drops to each child card.
            foreach (var child in childNodes)
            {
                var cx = child.X + cardW / 2.0;
                result.Lines.Add(new LayoutLine(cx, busY, cx, child.Y, "parent"));
            }
        }

        result.Width = totalWidth;
        result.Height = totalHeight;
        return result;
    }

    private static double GetParentAverageX(List<PersonNode> unit, Dictionary<string, LayoutNode> nodeMap, double cardW)
    {
        var xs = new List<double>();
        foreach (var p in unit)
        {
            foreach (var pid in p.ParentIds)
            {
                if (nodeMap.TryGetValue(pid, out var pNode))
                {
                    xs.Add(pNode.X + cardW / 2.0);
                }
            }
        }

        return xs.Count == 0 ? double.MaxValue / 2 : xs.Average();
    }

    private static Dictionary<string, int> AssignGenerations(List<PersonNode> people, Dictionary<string, PersonNode> byId)
    {
        var gens = people.ToDictionary(p => p.Id, _ => 0);

        // Relax generations up to people.Count passes (guards against accidental cycles).
        for (var pass = 0; pass < people.Count; pass++)
        {
            var changed = false;
            foreach (var p in people)
            {
                foreach (var pid in p.ParentIds)
                {
                    if (!byId.ContainsKey(pid)) continue;
                    var needed = gens[pid] + 1;
                    if (needed > gens[p.Id])
                    {
                        gens[p.Id] = needed;
                        changed = true;
                    }
                }
            }

            // Keep partners on the same generation where possible.
            foreach (var p in people)
            {
                foreach (var link in p.Partners)
                {
                    if (!byId.ContainsKey(link.PartnerId)) continue;
                    var max = Math.Max(gens[p.Id], gens[link.PartnerId]);
                    if (gens[p.Id] < max)
                    {
                        gens[p.Id] = max;
                        changed = true;
                    }
                    if (gens[link.PartnerId] < max)
                    {
                        gens[link.PartnerId] = max;
                        changed = true;
                    }
                }
            }

            if (!changed) break;
        }

        return gens;
    }
}
