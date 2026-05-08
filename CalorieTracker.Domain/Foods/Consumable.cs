using CalorieTracker.Domain.Types;

namespace CalorieTracker.Domain.Foods;

public abstract class Consumable
{
    public Guid    Id          { get; protected set; }
    public string  Name        { get; set; }
    public string? Description { get; set; }
    public string? ImageUri    { get; set; }
    public string? Source      { get;  set; }

    protected Consumable(Guid id, string name, string? description)
    {
        Id          = id;
        Name        = name;
        Description = description;
    }

    public abstract Nutrition GetNutrition(decimal grams);
}
