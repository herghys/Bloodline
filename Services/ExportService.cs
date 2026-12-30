using System.Globalization;
using System.Net;
using System.Text;
using FamilyBuilder.Models;

namespace FamilyBuilder.Services;

public static class ExportService
{
    public static string BuildSvg(FamilyTreeData tree, TreeLayoutResult layout, string theme, bool transparentBg = false)
    {
        var isModern = theme == "modern";
        var w = Math.Max(400, layout.Width);
        var h = Math.Max(300, layout.Height + 48);
        var bg = isModern ? "#f3f5f8" : "#f2efe8";
        var cardBg = isModern ? "#ffffff" : "#fcfbf7";
        var cardBorder = isModern ? "#cbd5e1" : "#bfb49c";
        var accent = isModern ? "#0f172a" : "#1f2a3c";
        var gold = isModern ? "#cbd5e1" : "#c9a863";
        var textColor = isModern ? "#0f172a" : "#1e232b";
        var mutedColor = isModern ? "#64748b" : "#5f646d";
        var fontSans = "Segoe UI, -apple-system, Arial, sans-serif";
        var fontDisplay = isModern ? fontSans : "Georgia, 'Times New Roman', serif";

        var sb = new StringBuilder();
        sb.AppendLine($@"<svg xmlns=""http://www.w3.org/2000/svg"" width=""{F(w)}"" height=""{F(h)}"" viewBox=""0 0 {F(w)} {F(h)}"">");

        if (!transparentBg)
        {
            sb.AppendLine($@"<rect width=""{F(w)}"" height=""{F(h)}"" fill=""{bg}""/>");
        }

        // Title header
        var titleEsc = Esc(tree.Title);
        sb.AppendLine($@"<text x=""{F(w / 2.0)}"" y=""34"" text-anchor=""middle"" font-family=""{fontDisplay}"" font-size=""22"" font-weight=""700"" fill=""{accent}"">{titleEsc}</text>");

        sb.AppendLine(@"<g transform=""translate(0, 44)"">");

        // Connector lines
        foreach (var line in layout.Lines)
        {
            var (stroke, dash, width) = line.Kind switch
            {
                "spouse-divorced" => ("#8e3b3b", "5 4", "2"),
                "spouse-widowed" => ("#666c75", "2 3", "2"),
                "parent-step" => ("#5b6472", "6 4", "1.8"),
                "parent-adopted" => ("#1f7a5c", "3 4", "2.2"),
                "parent-unusual" => ("#b33a3a", "6 3", "2.2"),
                "parent-alt-1" => ("#8c6d3f", "", "2"),
                "parent-alt-2" => ("#356282", "", "2"),
                "parent-alt-3" => ("#6e446b", "", "2"),
                "parent-alt-4" => ("#356e64", "", "2"),
                var k when k.StartsWith("spouse-crossgen-", StringComparison.Ordinal) => ("#8c6d3f", "5 3", "2"),
                _ => ("#2c3646", "", "2")
            };

            var dashAttr = string.IsNullOrEmpty(dash) ? "" : $@" stroke-dasharray=""{dash}""";
            sb.AppendLine($@"<line x1=""{F(line.X1)}"" y1=""{F(line.Y1)}"" x2=""{F(line.X2)}"" y2=""{F(line.Y2)}"" stroke=""{stroke}"" stroke-width=""{width}"" stroke-linecap=""square""{dashAttr}/>");

            if (line.Kind == "spouse-divorced")
            {
                var mx = (line.X1 + line.X2) / 2.0;
                var my = (line.Y1 + line.Y2) / 2.0;
                sb.AppendLine($@"<line x1=""{F(mx - 5)}"" y1=""{F(my + 7)}"" x2=""{F(mx - 1)}"" y2=""{F(my - 7)}"" stroke=""#8e3b3b"" stroke-width=""2""/>");
                sb.AppendLine($@"<line x1=""{F(mx + 1)}"" y1=""{F(my + 7)}"" x2=""{F(mx + 5)}"" y2=""{F(my - 7)}"" stroke=""#8e3b3b"" stroke-width=""2""/>");
            }
        }

        // Member cards
        var showBirth = tree.Settings?.ShowBirthDate ?? true;
        var showDeath = tree.Settings?.ShowDeathDate ?? true;
        var showProf = tree.Settings?.ShowProfession ?? true;
        var showCountry = tree.Settings?.ShowCountry ?? true;
        var showPortrait = tree.Settings?.ShowPortrait ?? true;
        var useMarried = tree.Settings?.ShowMarriedSurname ?? true;

        foreach (var node in layout.Nodes)
        {
            var p = node.Person;
            var x = node.X;
            var y = node.Y;
            var cw = layout.CardWidth;
            var ch = layout.CardHeight;
            var rx = isModern ? 12 : 4;
            var name = Truncate(p.GetDisplayName(useMarried), isModern ? 22 : 24);
            var dates = p.GetDatesText(showBirth, showDeath);
            var prof = showProf ? Truncate(p.Profession, isModern ? 22 : 24) : string.Empty;
            var country = showCountry ? Truncate(p.Country, isModern ? 22 : 24) : string.Empty;

            sb.AppendLine($@"<g transform=""translate({F(x)}, {F(y)})"">");
            sb.AppendLine($@"<rect width=""{F(cw)}"" height=""{F(ch)}"" rx=""{rx}"" fill=""{cardBg}"" stroke=""{cardBorder}"" stroke-width=""1.2""/>");

            if (!isModern)
            {
                sb.AppendLine($@"<rect width=""3"" height=""{F(ch)}"" fill=""{accent}""/>");
            }

            if (isModern)
            {
                var cx = cw / 2.0;
                var ty = showPortrait ? 106.0 : 42.0;

                if (showPortrait)
                {
                    var clipId = $"clip_{p.Id}";
                    sb.AppendLine($@"<defs><clipPath id=""{clipId}""><circle cx=""{F(cx)}"" cy=""52"" r=""34""/></clipPath></defs>");
                    sb.AppendLine($@"<circle cx=""{F(cx)}"" cy=""52"" r=""35"" fill=""#f1f5f9"" stroke=""#cbd5e1"" stroke-width=""1.5""/>");
                    if (!string.IsNullOrEmpty(p.PhotoDataUrl) && p.PhotoDataUrl.StartsWith("data:", StringComparison.Ordinal))
                    {
                        sb.AppendLine($@"<image href=""{Esc(p.PhotoDataUrl)}"" x=""{F(cx - 34)}"" y=""18"" width=""68"" height=""68"" preserveAspectRatio=""xMidYMid slice"" clip-path=""url(#{clipId})""/>");
                    }
                    else
                    {
                        sb.AppendLine($@"<text x=""{F(cx)}"" y=""59"" text-anchor=""middle"" font-family=""{fontDisplay}"" font-size=""20"" font-weight=""700"" fill=""{accent}"">{Esc(p.Initials)}</text>");
                    }
                }

                sb.AppendLine($@"<text x=""{F(cx)}"" y=""{F(ty)}"" text-anchor=""middle"" font-family=""{fontDisplay}"" font-size=""13"" font-weight=""700"" fill=""{textColor}"">{Esc(name)}</text>");
                var lineY = ty + 16;
                if (!string.IsNullOrEmpty(prof))
                {
                    sb.AppendLine($@"<text x=""{F(cx)}"" y=""{F(lineY)}"" text-anchor=""middle"" font-family=""{fontSans}"" font-size=""10.5"" font-style=""italic"" fill=""{mutedColor}"">{Esc(prof)}</text>");
                    lineY += 15;
                }
                if (!string.IsNullOrEmpty(dates))
                {
                    sb.AppendLine($@"<text x=""{F(cx)}"" y=""{F(lineY)}"" text-anchor=""middle"" font-family=""{fontSans}"" font-size=""10.5"" fill=""{mutedColor}"">{Esc(dates)}</text>");
                    lineY += 15;
                }
                if (!string.IsNullOrEmpty(country))
                {
                    sb.AppendLine($@"<text x=""{F(cx)}"" y=""{F(lineY)}"" text-anchor=""middle"" font-family=""{fontSans}"" font-size=""10"" fill=""{mutedColor}"">{Esc(country)}</text>");
                }
            }
            else
            {
                var tx = showPortrait ? 70.0 : 14.0;
                if (showPortrait)
                {
                    var clipId = $"clip_{p.Id}";
                    sb.AppendLine($@"<defs><clipPath id=""{clipId}""><rect x=""13"" y=""18"" width=""46"" height=""54"" rx=""4""/></clipPath></defs>");
                    sb.AppendLine($@"<rect x=""13"" y=""18"" width=""46"" height=""54"" rx=""4"" fill=""#efeadd"" stroke=""{gold}"" stroke-width=""1.5""/>");
                    if (!string.IsNullOrEmpty(p.PhotoDataUrl) && p.PhotoDataUrl.StartsWith("data:", StringComparison.Ordinal))
                    {
                        sb.AppendLine($@"<image href=""{Esc(p.PhotoDataUrl)}"" x=""13"" y=""18"" width=""46"" height=""54"" preserveAspectRatio=""xMidYMid slice"" clip-path=""url(#{clipId})""/>");
                    }
                    else
                    {
                        sb.AppendLine($@"<text x=""36"" y=""50"" text-anchor=""middle"" font-family=""{fontDisplay}"" font-size=""14"" font-weight=""700"" fill=""{accent}"">{Esc(p.Initials)}</text>");
                    }
                }

                sb.AppendLine($@"<text x=""{F(tx)}"" y=""28"" font-family=""{fontDisplay}"" font-size=""12.5"" font-weight=""700"" fill=""{accent}"">{Esc(name)}</text>");
                var lineY = 44.0;
                if (!string.IsNullOrEmpty(prof))
                {
                    sb.AppendLine($@"<text x=""{F(tx)}"" y=""{F(lineY)}"" font-family=""{fontSans}"" font-size=""10.5"" font-style=""italic"" fill=""{mutedColor}"">{Esc(prof)}</text>");
                    lineY += 14;
                }
                if (!string.IsNullOrEmpty(dates))
                {
                    sb.AppendLine($@"<text x=""{F(tx)}"" y=""{F(lineY)}"" font-family=""{fontSans}"" font-size=""10.5"" fill=""{mutedColor}"">{Esc(dates)}</text>");
                    lineY += 14;
                }
                if (!string.IsNullOrEmpty(country))
                {
                    sb.AppendLine($@"<text x=""{F(tx)}"" y=""{F(lineY)}"" font-family=""{fontSans}"" font-size=""10"" fill=""{mutedColor}"">{Esc(country)}</text>");
                }
            }

            sb.AppendLine("</g>");
        }

        sb.AppendLine("</g>");
        sb.AppendLine($@"<text x=""{F(w - 14)}"" y=""{F(h - 10)}"" text-anchor=""end"" font-family=""{fontSans}"" font-size=""9.5"" fill=""{mutedColor}"" opacity=""0.8"">Bloodline - https://bloodline-herghys.vercel.app</text>");
        sb.AppendLine("</svg>");
        return sb.ToString();
    }

    public static string BuildCsv(FamilyTreeData tree)
    {
        var byId = tree.People.ToDictionary(p => p.Id);
        var sb = new StringBuilder();
        sb.Append('\uFEFF'); // UTF-8 BOM for Excel
        sb.AppendLine("ID,First Name,Surname,Married Surname,Gender,Born,Passed,Profession,Country,Parents,Partners,Biography");

        foreach (var p in tree.People)
        {
            var parents = string.Join("; ", p.ParentIds
                .Where(byId.ContainsKey)
                .Select(id => $"{byId[id].FullName} ({p.GetParentType(id)})"));

            var partners = string.Join("; ", p.Partners
                .Where(l => byId.ContainsKey(l.PartnerId))
                .Select(l => $"{byId[l.PartnerId].FullName} ({l.Status})"));

            sb.AppendLine(string.Join(",",
                Csv(p.Id),
                Csv(p.FirstName),
                Csv(p.LastName),
                Csv(p.MarriedLastName),
                Csv(p.Gender.ToString()),
                Csv(p.BirthDate),
                Csv(p.DeathDate),
                Csv(p.Profession),
                Csv(p.Country),
                Csv(parents),
                Csv(partners),
                Csv(p.Notes)));
        }

        return sb.ToString();
    }

    public static string BuildPrintHtml(FamilyTreeData tree, TreeLayoutResult layout, string theme)
    {
        var svg = BuildSvg(tree, layout, theme, transparentBg: false);
        var byId = tree.People.ToDictionary(p => p.Id);
        var sb = new StringBuilder();
        sb.AppendLine("<!DOCTYPE html><html><head><meta charset=\"utf-8\">");
        sb.AppendLine($"<title>{WebUtility.HtmlEncode(tree.Title)} - Bloodline</title>");
        sb.AppendLine("<style>");
        sb.AppendLine("body{font-family:Segoe UI,Arial,sans-serif;margin:24px;color:#1e232b;}");
        sb.AppendLine("h1{font-family:Georgia,serif;margin:0 0 12px;font-size:24px;}");
        sb.AppendLine(".tree{overflow:auto;margin-bottom:24px;} svg{max-width:100%;height:auto;border:1px solid #ddd;}");
        sb.AppendLine("table{width:100%;border-collapse:collapse;font-size:12px;}");
        sb.AppendLine("th,td{border:1px solid #d6d0c4;padding:6px 8px;text-align:left;vertical-align:top;}");
        sb.AppendLine("th{background:#f2efe8;} @media print{body{margin:10px;}}");
        sb.AppendLine("</style></head><body>");
        sb.AppendLine($"<h1>{WebUtility.HtmlEncode(tree.Title)}</h1>");
        sb.AppendLine($"<div class=\"tree\">{svg}</div>");
        sb.AppendLine("<table><thead><tr><th>Name</th><th>Gender</th><th>Dates</th><th>Profession</th><th>Country</th><th>Parents</th><th>Partners</th><th>Biography</th></tr></thead><tbody>");
        foreach (var p in tree.People)
        {
            var name = p.GetDisplayName(tree.Settings?.ShowMarriedSurname ?? true);
            var parents = string.Join(", ", p.ParentIds.Where(byId.ContainsKey).Select(id => $"{byId[id].FullName} ({p.GetParentType(id)})"));
            var partners = string.Join(", ", p.Partners.Where(l => byId.ContainsKey(l.PartnerId)).Select(l => $"{byId[l.PartnerId].FullName} ({l.Status})"));
            sb.AppendLine($"<tr><td>{WebUtility.HtmlEncode(name)}</td><td>{p.Gender}</td><td>{WebUtility.HtmlEncode(p.LifespanText)}</td><td>{WebUtility.HtmlEncode(p.Profession)}</td><td>{WebUtility.HtmlEncode(p.Country)}</td><td>{WebUtility.HtmlEncode(parents)}</td><td>{WebUtility.HtmlEncode(partners)}</td><td>{WebUtility.HtmlEncode(p.Notes)}</td></tr>");
        }
        sb.AppendLine("</tbody></table>");
        sb.AppendLine("<p style=\"margin-top:20px;font-size:11px;color:#64748b;text-align:right;\">Created with Bloodline by Herghys - <a href=\"https://bloodline-herghys.vercel.app\" style=\"color:#334155;\">https://bloodline-herghys.vercel.app</a></p>");
        sb.AppendLine("</body></html>");
        return sb.ToString();
    }

    private static string F(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);
    private static string Esc(string? s) => WebUtility.HtmlEncode(s ?? string.Empty);
    private static string Csv(string? s) => "\"" + (s ?? string.Empty).Replace("\"", "\"\"") + "\"";
    private static string Truncate(string? s, int max)
    {
        var val = (s ?? string.Empty).Trim();
        return val.Length <= max ? val : val[..(max - 1)] + "…";
    }
}
