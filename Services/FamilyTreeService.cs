using FamilyBuilder.Models;

namespace FamilyBuilder.Services;

public class FamilyTreeService
{
    public FamilyTreeData CreateEmpty() => SampleTreeFactory.CreateEmpty();
    public FamilyTreeData CreateSample() => SampleTreeFactory.CreateHouseValemont();

    public string Serialize(FamilyTreeData data) => TreeSerializer.Serialize(data);
    public byte[] SerializeCompressed(FamilyTreeData data) => TreeSerializer.SerializeCompressed(data);
    public FamilyTreeData DeserializeAuto(byte[] bytes) => TreeSerializer.DeserializeAuto(bytes);
    public FamilyTreeData Deserialize(string json) => TreeSerializer.Deserialize(json);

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
