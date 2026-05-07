using AutoFixture;
using AutoFixture.AutoNSubstitute;
using NUnit.Framework;

namespace CalorieTracker.Unit.Tests;

/// <summary>
/// Base for all unit tests. Re-creates a fresh AutoSubstitute fixture before each test so
/// frozen substitutes never leak between test cases.
/// </summary>
public abstract class UnitTestBase
{
    protected IFixture AutoSubstitute { get; private set; } = null!;

    [SetUp]
    public virtual void SetUp()
    {
        AutoSubstitute = new Fixture().Customize(new AutoNSubstituteCustomization());
    }
}