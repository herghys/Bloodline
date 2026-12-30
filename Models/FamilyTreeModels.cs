using System.Text.Json.Serialization;

namespace FamilyBuilder.Models;

public enum Gender
{
    Male,
    Female,
    M1A1,
    AttackHelicopter
}

public enum RelationshipStatus
{
    Married,
    Partner,
    Divorced,
    Widowed
}

public enum ParentRelationType
{
    Biological,
    Step,
    Adopted
}

public class PartnerLink
{
    public string PartnerId { get; set; } = string.Empty;
    public RelationshipStatus Status { get; set; } = RelationshipStatus.Married;
}

public class TreeDisplaySettings
{
    public string FontSize { get; set; } = "normal"; // small, normal, large
    public string NamingTradition { get; set; } = "none"; // none, patriarchal, matriarchal
    public bool ShowBirthDate { get; set; } = true;
    public bool ShowDeathDate { get; set; } = true;
    public bool ShowProfession { get; set; } = true;
    public bool ShowCountry { get; set; } = true;
    public bool ShowPortrait { get; set; } = true;
    public bool ShowBioToggle { get; set; } = true;
    public bool ShowMarriedSurname { get; set; } = true;
    public bool AllowUnrestrictedLinks { get; set; } = false;
}

public class FamilyTreeData
{
    public string Title { get; set; } = "My Family Tree";
    public string Theme { get; set; } = "royal";
    public TreeDisplaySettings Settings { get; set; } = new();
    public int Version { get; set; } = 4;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public List<PersonNode> People { get; set; } = new();
}

public class PersonNode
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string FirstName { get; set; } = "New";
    public string LastName { get; set; } = "Person";
    public string MarriedLastName { get; set; } = string.Empty;
    public string? NamingTradition { get; set; } // null/empty = tree default, "none", "patriarchal", "matriarchal"
    public Gender Gender { get; set; } = Gender.Male;
    public string BirthDate { get; set; } = string.Empty;
    public string DeathDate { get; set; } = string.Empty;
    public string Profession { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string? CountryCode { get; set; }
    public string? FlagDataUrl { get; set; }
    public string Notes { get; set; } = string.Empty;
    public string? PhotoDataUrl { get; set; }
    public List<string> ParentIds { get; set; } = new();
    public Dictionary<string, ParentRelationType> ParentTypes { get; set; } = new();
    public List<PartnerLink> Partners { get; set; } = new();

    public ParentRelationType GetParentType(string parentId) =>
        ParentTypes != null && ParentTypes.TryGetValue(parentId, out var t)
            ? t
            : ParentRelationType.Biological;

    public string GetEffectiveNamingTradition(string? globalDefault) =>
        string.IsNullOrWhiteSpace(NamingTradition)
            ? (string.IsNullOrWhiteSpace(globalDefault) ? "none" : globalDefault)
            : NamingTradition;

    // Legacy single-spouse & birth-surname properties kept for backward-compatible JSON/.ftree import.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? SpouseId { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public RelationshipStatus? SpouseStatus { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? BirthLastName { get; set; }

    [JsonIgnore]
    public string FullName => $"{FirstName} {LastName}".Trim();

    public string GetDisplayName(bool useMarriedSurname)
    {
        if (useMarriedSurname && !string.IsNullOrWhiteSpace(MarriedLastName))
            return $"{FirstName} {MarriedLastName}".Trim();

        return FullName;
    }

    [JsonIgnore]
    public string Initials
    {
        get
        {
            var f = string.IsNullOrWhiteSpace(FirstName) ? "" : FirstName.Trim()[0].ToString().ToUpperInvariant();
            var l = string.IsNullOrWhiteSpace(LastName) ? "" : LastName.Trim()[0].ToString().ToUpperInvariant();
            var combined = $"{f}{l}";
            return string.IsNullOrEmpty(combined) ? "?" : combined;
        }
    }

    [JsonIgnore]
    public string? ResolvedFlagUrl =>
        !string.IsNullOrEmpty(FlagDataUrl)
            ? FlagDataUrl
            : (!string.IsNullOrWhiteSpace(CountryCode)
                ? $"https://flagcdn.com/w40/{CountryCode.Trim().ToLowerInvariant()}.png"
                : null);

    [JsonIgnore]
    public string LifespanText => GetDatesText(showBirth: true, showDeath: true);

    public string GetDatesText(bool showBirth, bool showDeath)
    {
        var hasBirth = showBirth && !string.IsNullOrWhiteSpace(BirthDate);
        var hasDeath = showDeath && !string.IsNullOrWhiteSpace(DeathDate);
        if (hasBirth && hasDeath) return $"{BirthDate.Trim()} – {DeathDate.Trim()}";
        if (hasBirth) return $"b. {BirthDate.Trim()}";
        if (hasDeath) return $"d. {DeathDate.Trim()}";
        return string.Empty;
    }
}

public record LayoutNode(PersonNode Person, double X, double Y, int Generation);

public record LayoutLine(double X1, double Y1, double X2, double Y2, string Kind);

public class TreeLayoutResult
{
    public List<LayoutNode> Nodes { get; set; } = new();
    public List<LayoutLine> Lines { get; set; } = new();
    public double Width { get; set; } = 900;
    public double Height { get; set; } = 600;
    public double CardWidth { get; set; } = 256;
    public double CardHeight { get; set; } = 92;
}
