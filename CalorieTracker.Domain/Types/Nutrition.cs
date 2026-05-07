namespace CalorieTracker.Domain.Types;

public readonly struct Nutrition
{
    public decimal Calories { get; init; }
    public decimal Protein  { get; init; }
    public decimal Carbs    { get; init; }
    public decimal Fat      { get; init; }
    public decimal Sugar    { get; init; }
    public decimal Salt     { get; init; }
    public decimal Fiber    { get; init; }

    public Nutrition(decimal calories, decimal protein, decimal carbs, decimal fat,
                     decimal sugar, decimal salt, decimal fiber)
    {
        Calories = calories;
        Protein  = protein;
        Carbs    = carbs;
        Fat      = fat;
        Sugar    = sugar;
        Salt     = salt;
        Fiber    = fiber;
    }

    public static Nutrition operator +(Nutrition a, Nutrition b) => new(
        a.Calories + b.Calories,
        a.Protein  + b.Protein,
        a.Carbs    + b.Carbs,
        a.Fat      + b.Fat,
        a.Sugar    + b.Sugar,
        a.Salt     + b.Salt,
        a.Fiber    + b.Fiber);

    public static Nutrition operator *(Nutrition a, decimal factor) => new(
        a.Calories * factor,
        a.Protein  * factor,
        a.Carbs    * factor,
        a.Fat      * factor,
        a.Sugar    * factor,
        a.Salt     * factor,
        a.Fiber    * factor);
}
