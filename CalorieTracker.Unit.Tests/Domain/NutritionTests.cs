using CalorieTracker.Domain.Types;
using NUnit.Framework;

namespace CalorieTracker.Unit.Tests.Domain;

[TestFixture]
public class NutritionTests
{
    private static readonly Nutrition A = new(100m, 10m, 20m, 5m, 3m, 1m, 2m);
    private static readonly Nutrition B = new( 50m,  5m, 10m, 2m, 1m, 0m, 1m);

    [Test]
    public void Add_SumsAllFields()
    {
        var result = A + B;

        Assert.Multiple(() =>
        {
            Assert.That(result.Calories, Is.EqualTo(150m));
            Assert.That(result.Protein,  Is.EqualTo(15m));
            Assert.That(result.Carbs,    Is.EqualTo(30m));
            Assert.That(result.Fat,      Is.EqualTo(7m));
            Assert.That(result.Sugar,    Is.EqualTo(4m));
            Assert.That(result.Salt,     Is.EqualTo(1m));
            Assert.That(result.Fiber,    Is.EqualTo(3m));
        });
    }

    [Test]
    public void Add_IsCommutative()
    {
        Assert.That(A + B, Is.EqualTo(B + A));
    }

    [Test]
    public void Multiply_ScalesAllFields()
    {
        var result = A * 2m;

        Assert.Multiple(() =>
        {
            Assert.That(result.Calories, Is.EqualTo(200m));
            Assert.That(result.Protein,  Is.EqualTo(20m));
            Assert.That(result.Carbs,    Is.EqualTo(40m));
            Assert.That(result.Fat,      Is.EqualTo(10m));
        });
    }

    [Test]
    public void Multiply_ByZero_ReturnsAllZero()
    {
        var result = A * 0m;

        Assert.That(result.Calories, Is.EqualTo(0m));
        Assert.That(result.Protein,  Is.EqualTo(0m));
    }

    [Test]
    public void Multiply_ByOne_ReturnsSameValues()
    {
        var result = A * 1m;

        Assert.That(result, Is.EqualTo(A));
    }

    [Test]
    public void Add_WithDefault_ReturnsSameValues()
    {
        Assert.That(A + new Nutrition(), Is.EqualTo(A));
    }
}