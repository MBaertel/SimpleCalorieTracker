namespace Infrastructure.Persistence.Entities
{
    /// <summary>Which version of a built-in data set was put into the database, so it is added once and not again.</summary>
    internal class DataSeedEntity
    {
        public string Name { get; set; } = string.Empty;
        public int Version { get; set; }
        public DateTime SeededAtUtc { get; set; }
    }
}
