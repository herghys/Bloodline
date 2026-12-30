using FamilyBuilder.Models;

namespace FamilyBuilder.Services;

public static class SampleTreeFactory
{
    public static FamilyTreeData CreateEmpty() => new()
    {
        Title = "My Family Tree",
        UpdatedAt = DateTime.UtcNow,
        People = new List<PersonNode>()
    };

    public static FamilyTreeData CreateHouseValemont()
    {
        var gp1 = new PersonNode
        {
            Id = "p001",
            FirstName = "Aldric",
            LastName = "Valemont",
            Gender = Gender.Male,
            BirthDate = "1182",
            DeathDate = "1254",
            Profession = "High Lord",
            Country = "Kingdom of Eldoria",
            Notes = "First High Lord of Valemont Keep. Forged the Silverwood Pact.",
            Partners = new() { new PartnerLink { PartnerId = "p002", Status = RelationshipStatus.Married } }
        };
        var gp2 = new PersonNode
        {
            Id = "p002",
            FirstName = "Lyra",
            LastName = "Ashborne",
            Gender = Gender.Female,
            BirthDate = "1188",
            DeathDate = "1261",
            Profession = "Keeper of Archives",
            Country = "Silverwood March",
            Notes = "Keeper of the Dawn Archives.",
            Partners = new() { new PartnerLink { PartnerId = "p001", Status = RelationshipStatus.Married } }
        };

        var p1 = new PersonNode
        {
            Id = "p003",
            FirstName = "Cassian",
            LastName = "Valemont",
            Gender = Gender.Male,
            BirthDate = "1214",
            Profession = "Warden",
            Country = "Kingdom of Eldoria",
            ParentIds = new() { "p001", "p002" },
            Notes = "Warden of the Northern March.",
            Partners = new() { new PartnerLink { PartnerId = "p004", Status = RelationshipStatus.Married } }
        };
        var p2 = new PersonNode
        {
            Id = "p004",
            FirstName = "Seraphina",
            LastName = "Duskwood",
            Gender = Gender.Female,
            BirthDate = "1219",
            Profession = "Lady of Duskwood",
            Country = "Duskwood Enclave",
            Notes = "Lady of the Duskwood Enclave.",
            Partners = new() { new PartnerLink { PartnerId = "p003", Status = RelationshipStatus.Married } }
        };
        var p3 = new PersonNode
        {
            Id = "p005",
            FirstName = "Isolde",
            LastName = "Valemont",
            Gender = Gender.Female,
            BirthDate = "1221",
            Profession = "Archmage",
            Country = "Kingdom of Eldoria",
            ParentIds = new() { "p001", "p002" },
            Notes = "Archmage of the Astral Spire."
        };

        var c1 = new PersonNode
        {
            Id = "p006",
            FirstName = "Thorian",
            LastName = "Valemont",
            Gender = Gender.Male,
            BirthDate = "1243",
            Profession = "Knight-Captain",
            Country = "Kingdom of Eldoria",
            ParentIds = new() { "p003", "p004" },
            Notes = "Knight-Captain of the Ashen Guard."
        };
        var c2 = new PersonNode
        {
            Id = "p007",
            FirstName = "Aurelia",
            LastName = "Valemont",
            Gender = Gender.Female,
            BirthDate = "1247",
            Profession = "Heir",
            Country = "Kingdom of Eldoria",
            ParentIds = new() { "p003", "p004" },
            Notes = "Heir of House Valemont."
        };

        return new FamilyTreeData
        {
            Title = "House Valemont",
            UpdatedAt = DateTime.UtcNow,
            People = new() { gp1, gp2, p1, p2, p3, c1, c2 }
        };
    }
}
