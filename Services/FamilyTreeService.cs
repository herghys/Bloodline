using System.IO.Compression;
using System.Text;
using System.Text.Json;
using FamilyBuilder.Models;

namespace FamilyBuilder.Services;

public class FamilyTreeService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public FamilyTreeData CreateEmpty() => new()
    {
        Title = "My Family Tree",
        UpdatedAt = DateTime.UtcNow,
        People = new List<PersonNode>()
    };

    public FamilyTreeData CreateSample()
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

    public string Serialize(FamilyTreeData data)
    {
        foreach (var p in data.People)
        {
            p.SpouseId = null;
            p.SpouseStatus = null;
            p.BirthLastName = null;
        }
        data.UpdatedAt = DateTime.UtcNow;
        return JsonSerializer.Serialize(data, JsonOptions);
    }

    public byte[] SerializeCompressed(FamilyTreeData data)
    {
        var jsonBytes = Encoding.UTF8.GetBytes(Serialize(data));
        using var output = new MemoryStream();
        using (var gzip = new GZipStream(output, CompressionLevel.Optimal, leaveOpen: true))
        {
            gzip.Write(jsonBytes, 0, jsonBytes.Length);
        }
        return output.ToArray();
    }

    public FamilyTreeData DeserializeAuto(byte[] bytes)
    {
        if (bytes.Length >= 2 && bytes[0] == 0x1F && bytes[1] == 0x8B)
        {
            using var input = new MemoryStream(bytes);
            using var gzip = new GZipStream(input, CompressionMode.Decompress);
            using var reader = new StreamReader(gzip, Encoding.UTF8);
            return Deserialize(reader.ReadToEnd());
        }

        return Deserialize(Encoding.UTF8.GetString(bytes));
    }

    public FamilyTreeData Deserialize(string json)
    {
        var data = JsonSerializer.Deserialize<FamilyTreeData>(json, JsonOptions)
            ?? throw new InvalidOperationException("Could not parse family tree JSON.");

        data.People ??= new List<PersonNode>();
        data.Settings ??= new TreeDisplaySettings();
        foreach (var p in data.People)
        {
            p.ParentIds ??= new List<string>();
            p.ParentTypes ??= new Dictionary<string, ParentRelationType>();
            p.Partners ??= new List<PartnerLink>();

            // Migrate legacy BirthLastName -> Surname (LastName) + MarriedLastName.
            if (!string.IsNullOrWhiteSpace(p.BirthLastName))
            {
                if (string.IsNullOrWhiteSpace(p.MarriedLastName))
                {
                    p.MarriedLastName = p.LastName;
                    p.LastName = p.BirthLastName;
                }
                p.BirthLastName = null;
            }

            // Migrate legacy single-spouse field into Partners list.
            if (!string.IsNullOrEmpty(p.SpouseId))
            {
                if (p.Partners.All(x => x.PartnerId != p.SpouseId))
                {
                    p.Partners.Add(new PartnerLink
                    {
                        PartnerId = p.SpouseId,
                        Status = p.SpouseStatus ?? RelationshipStatus.Married
                    });
                }
                p.SpouseId = null;
                p.SpouseStatus = null;
            }
        }

        // Ensure bidirectional consistency and prune orphaned parent relation types.
        var byId = data.People.ToDictionary(p => p.Id);
        foreach (var p in data.People)
        {
            p.ParentIds.RemoveAll(id => string.IsNullOrEmpty(id) || id == p.Id || !byId.ContainsKey(id));
            foreach (var key in p.ParentTypes.Keys.Where(k => !p.ParentIds.Contains(k)).ToList())
            {
                p.ParentTypes.Remove(key);
            }
            p.Partners.RemoveAll(l => string.IsNullOrEmpty(l.PartnerId) || l.PartnerId == p.Id || !byId.ContainsKey(l.PartnerId));
            foreach (var link in p.Partners.ToList())
            {
                var other = byId[link.PartnerId];
                if (other.Partners.All(x => x.PartnerId != p.Id))
                {
                    other.Partners.Add(new PartnerLink { PartnerId = p.Id, Status = link.Status });
                }
            }
        }

        return data;
    }

    public bool IsAncestor(FamilyTreeData data, string possibleAncestorId, string personId)
    {
        var byId = data.People.ToDictionary(p => p.Id);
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

    public void LinkPartner(FamilyTreeData data, PersonNode person, string partnerId, RelationshipStatus status = RelationshipStatus.Married)
    {
        if (string.IsNullOrEmpty(partnerId) || partnerId == person.Id) return;
        var other = data.People.FirstOrDefault(p => p.Id == partnerId);
        if (other is null) return;

        var existingA = person.Partners.FirstOrDefault(x => x.PartnerId == partnerId);
        if (existingA is null)
            person.Partners.Add(new PartnerLink { PartnerId = partnerId, Status = status });
        else
            existingA.Status = status;

        var existingB = other.Partners.FirstOrDefault(x => x.PartnerId == person.Id);
        if (existingB is null)
            other.Partners.Add(new PartnerLink { PartnerId = person.Id, Status = status });
        else
            existingB.Status = status;
    }

    public void UnlinkPartner(FamilyTreeData data, PersonNode person, string partnerId)
    {
        person.Partners.RemoveAll(x => x.PartnerId == partnerId);
        var other = data.People.FirstOrDefault(p => p.Id == partnerId);
        other?.Partners.RemoveAll(x => x.PartnerId == person.Id);
    }

    public void SetPartnerStatus(FamilyTreeData data, PersonNode person, string partnerId, RelationshipStatus status)
    {
        var linkA = person.Partners.FirstOrDefault(x => x.PartnerId == partnerId);
        if (linkA is not null) linkA.Status = status;

        var other = data.People.FirstOrDefault(p => p.Id == partnerId);
        var linkB = other?.Partners.FirstOrDefault(x => x.PartnerId == person.Id);
        if (linkB is not null) linkB.Status = status;
    }

    public PersonNode AddChild(FamilyTreeData data, PersonNode parent)
    {
        var primaryPartner = parent.Partners.LastOrDefault(x => x.Status is RelationshipStatus.Married or RelationshipStatus.Partner)
            ?? parent.Partners.LastOrDefault();
        var partnerNode = primaryPartner is null
            ? null
            : data.People.FirstOrDefault(p => p.Id == primaryPartner.PartnerId);

        var globalTradition = data.Settings?.NamingTradition ?? "none";
        var tradition = parent.GetEffectiveNamingTradition(globalTradition);
        var defaultLastName = (tradition, parent.Gender, partnerNode?.Gender) switch
        {
            ("patriarchal", _, Gender.Male) when partnerNode is not null && !string.IsNullOrWhiteSpace(partnerNode.LastName)
                => partnerNode.LastName,
            ("matriarchal", _, Gender.Female) when partnerNode is not null && !string.IsNullOrWhiteSpace(partnerNode.LastName)
                => partnerNode.LastName,
            _ => parent.LastName
        };

        var child = new PersonNode
        {
            FirstName = "Child",
            LastName = defaultLastName,
            ParentIds = new() { parent.Id }
        };

        if (primaryPartner is not null)
        {
            child.ParentIds.Add(primaryPartner.PartnerId);
        }

        data.People.Add(child);
        return child;
    }

    public PersonNode AddSpouse(FamilyTreeData data, PersonNode person)
    {
        var globalTradition = data.Settings?.NamingTradition ?? "none";
        var tradition = person.GetEffectiveNamingTradition(globalTradition);
        var marriedLastName = tradition switch
        {
            "patriarchal" when person.Gender == Gender.Male => person.LastName,
            "matriarchal" when person.Gender == Gender.Female => person.LastName,
            _ => string.Empty
        };

        var spouse = new PersonNode
        {
            FirstName = "Spouse",
            LastName = string.Empty,
            MarriedLastName = marriedLastName,
            Gender = person.Gender switch
            {
                Gender.Male => Gender.Female,
                Gender.Female => Gender.Male,
                _ => Gender.Female
            }
        };

        data.People.Add(spouse);
        LinkPartner(data, person, spouse.Id, RelationshipStatus.Married);
        return spouse;
    }

    public PersonNode AddParent(FamilyTreeData data, PersonNode child)
    {
        var parent = new PersonNode
        {
            FirstName = "Parent",
            LastName = child.LastName
        };

        data.People.Add(parent);
        if (child.ParentIds.Count < 2 && !child.ParentIds.Contains(parent.Id))
        {
            child.ParentIds.Add(parent.Id);
        }

        return parent;
    }

    public PersonNode AddSibling(FamilyTreeData data, PersonNode person)
    {
        var sibling = new PersonNode
        {
            FirstName = "Sibling",
            LastName = person.LastName,
            Country = person.Country,
            CountryCode = person.CountryCode,
            ParentIds = new List<string>(person.ParentIds)
        };

        data.People.Add(sibling);
        return sibling;
    }

    public void RemoveAllConnections(FamilyTreeData data, string personId)
    {
        var person = data.People.FirstOrDefault(p => p.Id == personId);
        if (person is null) return;

        person.ParentIds.Clear();
        person.ParentTypes?.Clear();
        person.Partners.Clear();

        foreach (var other in data.People)
        {
            other.ParentIds.RemoveAll(id => id == personId);
            other.ParentTypes?.Remove(personId);
            other.Partners.RemoveAll(x => x.PartnerId == personId);
        }
    }

    public void DeletePerson(FamilyTreeData data, string personId)
    {
        data.People.RemoveAll(p => p.Id == personId);
        foreach (var p in data.People)
        {
            p.ParentIds.RemoveAll(id => id == personId);
            p.ParentTypes?.Remove(personId);
            p.Partners.RemoveAll(x => x.PartnerId == personId);
        }
    }
}
