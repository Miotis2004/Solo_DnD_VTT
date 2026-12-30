namespace SoloDnDVTT.Domain.Entities;

/// <summary>Marker interface for persisted entities with a string identifier.</summary>
public interface IEntity
{
    string? Id { get; set; }
}