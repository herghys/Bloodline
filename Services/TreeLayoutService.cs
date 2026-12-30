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
                if (g > 0 && unit.Count > 1)
                {
                    unit.Sort((a, b) =>
                        GetPersonParentAverageX(a, nodeMap, cardW)
                            .CompareTo(GetPersonParentAverageX(b, nodeMap, cardW)));
                }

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
        var crossGenIndex = 0;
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
                    // Cross-generation partner link: give each pair its own lane Y and distinct color.
                    var upper = node.Y <= spouseNode.Y ? node : spouseNode;
                    var lower = node.Y <= spouseNode.Y ? spouseNode : node;
                    var colorSlot = crossGenIndex % 5;
                    var crossKind = link.Status == RelationshipStatus.Divorced
                        ? "spouse-divorced"
                        : $"spouse-crossgen-{colorSlot}";

                    var xFrac = 0.16 + ((crossGenIndex % 3) * 0.10);
                    var startX = upper.X + (cardW * xFrac);
                    var startY = upper.Y + cardH;
                    var endX = lower.X + (cardW * xFrac);
                    var endY = lower.Y;
                    var laneY = upper.Y + cardH + 10 + ((crossGenIndex % 4) * 8);
                    crossGenIndex++;

                    result.Lines.Add(new LayoutLine(startX, startY, startX, laneY, crossKind));
                    result.Lines.Add(new LayoutLine(startX, laneY, endX, laneY, crossKind));
                    result.Lines.Add(new LayoutLine(endX, laneY, endX, endY, crossKind));
                }
            }
        }

        // Build parent-child orthogonal lines grouped by parent set.
        var childGroups = data.People
            .Where(p => p.ParentIds.Count > 0)
            .GroupBy(p => string.Join("|", p.ParentIds.Where(byId.ContainsKey).OrderBy(x => x)))
            .ToList();

        // Track placed horizontal bus intervals per target child row so overlapping buses never merge into one line.
        var placedBusesByRow = new Dictionary<int, List<(double MinX, double MaxX, double Y)>>();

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
            var minBusX = Math.Min(anchorX, childNodes.Min(c => c.X + cardW / 2.0));
            var maxBusX = Math.Max(anchorX, childNodes.Max(c => c.X + cardW / 2.0));
            var rowKey = (int)Math.Round(childTopY);

            if (!placedBusesByRow.TryGetValue(rowKey, out var rowBuses))
            {
                rowBuses = new List<(double, double, double)>();
                placedBusesByRow[rowKey] = rowBuses;
            }

            // Clean straight drop when a single child is nearly aligned with the parent anchor.
            if (childNodes.Count == 1)
            {
                var c = childNodes[0];
                var cx = c.X + cardW / 2.0;
                if (Math.Abs(cx - anchorX) <= 12)
                {
                    var dropKind = GetChildLineKind(c.Person, parentIds);
                    var alignedX = Math.Round((anchorX + cx) / 2.0);
                    result.Lines.Add(new LayoutLine(alignedX, anchorY, alignedX, c.Y, dropKind));
                    continue;
                }
            }

            // Compute busY safely using non-overlapping lanes whenever two buses share X range.
            double busY;
            var laneIndex = 0;
            var isUnusual = false;

            if (anchorY + 28 <= childTopY)
            {
                var preferredY = Math.Max(anchorY + 24, childTopY - (VerticalGap / 2.0));
                var minY = anchorY + 14;
                var maxY = childTopY - 14;
                busY = minY <= maxY ? Math.Clamp(preferredY, minY, maxY) : (anchorY + childTopY) / 2.0;

                if (minY <= maxY)
                {
                    double[] offsets = { 0, -14, 14, -26, 26 };
                    for (var i = 0; i < offsets.Length; i++)
                    {
                        var candidateY = Math.Clamp(preferredY + offsets[i], minY, maxY);
                        var overlaps = rowBuses.Any(b =>
                            Math.Abs(b.Y - candidateY) < 8
                            && !(maxBusX < b.MinX - 4 || minBusX > b.MaxX + 4));
                        if (!overlaps)
                        {
                            busY = candidateY;
                            laneIndex = i;
                            break;
                        }
                    }
                }
            }
            else
            {
                // Inverted or same-generation link: route slightly below the lower card with a warning color.
                isUnusual = true;
                var lowestBottom = Math.Max(parentNodes.Max(n => n.Y + cardH), childNodes.Max(c => c.Y + cardH));
                busY = lowestBottom + 22 + (rowBuses.Count % 3) * 10;
                totalHeight = Math.Max(totalHeight, busY + PaddingY);
            }

            rowBuses.Add((minBusX, maxBusX, busY));

            // Assign a distinct color when multiple buses share a row so parallel/crossing lines are easy to trace.
            var busKind = isUnusual
                ? "parent-unusual"
                : laneIndex switch
                {
                    1 => "parent-alt-1",
                    2 => "parent-alt-2",
                    3 => "parent-alt-3",
                    4 => "parent-alt-4",
                    _ => "parent"
                };

            // Vertical trunk down from anchor to bus.
            result.Lines.Add(new LayoutLine(anchorX, anchorY, anchorX, busY, busKind));

            // Horizontal bus connecting trunk and all children.
            if (Math.Abs(maxBusX - minBusX) > 0.5)
            {
                result.Lines.Add(new LayoutLine(minBusX, busY, maxBusX, busY, busKind));
            }

            // Vertical drops to each child card (snap to trunk if trunk is already above the card, eliminating jogs).
            foreach (var child in childNodes)
            {
                var cx = child.X + cardW / 2.0;
                if (anchorX >= child.X + 24 && anchorX <= child.X + cardW - 24)
                {
                    cx = anchorX;
                }
                var relKind = GetChildLineKind(child.Person, parentIds);
                var dropKind = relKind == "parent" ? busKind : relKind;
                result.Lines.Add(new LayoutLine(cx, busY, cx, child.Y, dropKind));
            }
        }

        result.Width = totalWidth;
        result.Height = totalHeight;
        return result;
    }

    private static string GetChildLineKind(PersonNode child, string[] groupParentIds)
    {
        var types = groupParentIds.Select(child.GetParentType).ToList();
        if (types.Count > 0 && types.All(t => t == ParentRelationType.Step))
            return "parent-step";
        if (types.Count > 0 && types.All(t => t == ParentRelationType.Adopted))
            return "parent-adopted";
        if (types.Any(t => t == ParentRelationType.Step))
            return "parent-step";
        if (types.Any(t => t == ParentRelationType.Adopted))
            return "parent-adopted";
        return "parent";
    }

    private static double GetPersonParentAverageX(PersonNode p, Dictionary<string, LayoutNode> nodeMap, double cardW)
    {
        var xs = new List<double>();
        foreach (var pid in p.ParentIds)
        {
            if (nodeMap.TryGetValue(pid, out var pNode))
            {
                xs.Add(pNode.X + cardW / 2.0);
            }
        }

        return xs.Count == 0 ? double.MaxValue / 2 : xs.Average();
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

            // Keep partners on the same generation only when it doesn't pull an ancestor/parent down to their children's row.
            foreach (var p in people)
            {
                foreach (var link in p.Partners)
                {
                    if (!byId.ContainsKey(link.PartnerId)) continue;
                    var partner = byId[link.PartnerId];
                    if (IsAncestor(byId, p.Id, partner.Id) || IsAncestor(byId, partner.Id, p.Id)) continue;

                    var max = Math.Max(gens[p.Id], gens[link.PartnerId]);
                    if (gens[p.Id] < max && !HasChildAtOrBelowGen(people, p.Id, gens, max))
                    {
                        gens[p.Id] = max;
                        changed = true;
                    }
                    if (gens[link.PartnerId] < max && !HasChildAtOrBelowGen(people, partner.Id, gens, max))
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

    private static bool HasChildAtOrBelowGen(List<PersonNode> people, string parentId, Dictionary<string, int> gens, int candidateGen) =>
        people.Any(c => c.ParentIds.Contains(parentId) && gens[c.Id] <= candidateGen);

    private static bool IsAncestor(Dictionary<string, PersonNode> byId, string possibleAncestorId, string personId)
    {
        var visited = new HashSet<string>();
        var stack = new Stack<string>();
        if (byId.TryGetValue(personId, out var start))
        {
            foreach (var pid in start.ParentIds) stack.Push(pid);
        }

        while (stack.Count > 0)
        {
            var currentId = stack.Pop();
            if (!visited.Add(currentId)) continue;
            if (currentId == possibleAncestorId) return true;
            if (byId.TryGetValue(currentId, out var current))
            {
                foreach (var pid in current.ParentIds) stack.Push(pid);
            }
        }
        return false;
    }
}
