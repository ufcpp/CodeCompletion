using System.ComponentModel;
using ObjectFilter.Reflection;

namespace ObjectFilter.Tests;

public class DefaultTypeProviderTests
{
    [Description("Example type")]
    public sealed class Example
    {
        [DisplayName("Display name")]
        public string Name { get; set; } = "";
        public string? Optional { get; set; }
        public int Count { get; set; }
        public int? OptionalCount { get; set; }
    }

    public closed class Animal;
    public sealed class Dog : Animal;
    public class Cat : Animal;
    public sealed class Kitten : Cat;

    [Fact]
    public void FindsDirectSubtypesOfClosedClass()
    {
        var provider = new DefaultTypeProvider();

        var subtypes = provider.GetSubTypes(typeof(Animal));

        Assert.Equal(2, subtypes.Count);
        Assert.Contains(typeof(Dog), subtypes);
        Assert.Contains(typeof(Cat), subtypes);
        Assert.DoesNotContain(typeof(Kitten), subtypes);
        Assert.Empty(provider.GetSubTypes(typeof(Cat)));
        Assert.Empty(provider.GetSubTypes(typeof(Dog)));
    }

    [Fact]
    public void FindsElementTypesWithoutTreatingStringAsCollection()
    {
        var provider = new DefaultTypeProvider();
        Assert.Equal(typeof(int), provider.GetElementType(typeof(int[])));
        Assert.Equal(typeof(string), provider.GetElementType(typeof(List<string>)));
        Assert.Null(provider.GetElementType(typeof(string)));
        Assert.Null(provider.GetElementType(typeof(int)));
    }

    [Fact]
    public void ReadsPropertiesNullabilityAndDescriptions()
    {
        var provider = new DefaultTypeProvider();
        var name = provider.GetProperty(typeof(Example), nameof(Example.Name))!;
        Assert.Contains(name, provider.GetProperties(typeof(Example)));
        Assert.False(provider.IsNullable(name));
        Assert.True(provider.IsNullable(provider.GetProperty(typeof(Example), nameof(Example.Optional))!));
        Assert.False(provider.IsNullable(provider.GetProperty(typeof(Example), nameof(Example.Count))!));
        Assert.True(provider.IsNullable(provider.GetProperty(typeof(Example), nameof(Example.OptionalCount))!));
        Assert.Equal("Display name", provider.GetDerscription(name));
        Assert.Equal("Example type", provider.GetDerscription(typeof(Example)));
        Assert.Null(provider.GetProperty(typeof(Example), "Missing"));
        Assert.Empty(provider.GetSubTypes(typeof(Example)));
    }
}
