using MongoDB.Bson.Serialization.Attributes;

namespace SoloDnDVTT.Domain.Entities;

public sealed class Campaign : IEntity
{
    [BsonId]
    public string? Id { get; set; }

    public string Name { get; set; } = "";
    public string Description { get; set; } = "";

    /// <summary>Adventure ids belonging to this campaign.</summary>
    public List<string> AdventureIds { get; set; } = new();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}