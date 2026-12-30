using System.IO.Compression;
using System.Text;
using System.Text.Json;
using FamilyBuilder.Models;

namespace FamilyBuilder.Services;

public static class TreeSerializer
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public static string Serialize(FamilyTreeData data)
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

    public static byte[] SerializeCompressed(FamilyTreeData data)
    {
        var jsonBytes = Encoding.UTF8.GetBytes(Serialize(data));
        using var output = new MemoryStream();
        using (var gzip = new GZipStream(output, CompressionLevel.Optimal, leaveOpen: true))
        {
            gzip.Write(jsonBytes, 0, jsonBytes.Length);
        }
        return output.ToArray();
    }

    public static FamilyTreeData DeserializeAuto(byte[] bytes)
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

    public static FamilyTreeData Deserialize(string json)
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
}
