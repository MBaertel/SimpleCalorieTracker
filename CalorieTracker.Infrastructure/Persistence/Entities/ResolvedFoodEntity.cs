namespace CalorieTracker.Infrastructure.Persistence.Entities;

internal class ResolvedFoodEntity
{
    public Guid            Id         { get; set; }
    public string          QueryKey   { get; set; } = string.Empty;
    public string          ResultJson { get; set; } = string.Empty;
    public DateTimeOffset  ResolvedAt { get; set; }
    public DateTimeOffset  ExpiresAt  { get; set; }
}