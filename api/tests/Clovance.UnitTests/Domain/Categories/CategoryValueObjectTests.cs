using Clovance.ApiService.Domain.Categories;

namespace Clovance.UnitTests.Domain.Categories;

public class CategoryValueObjectTests
{
    [Fact]
    public void CategoryName_TrimsTheValue()
    {
        Assert.Equal("Groceries", CategoryName.Create("  Groceries  ").Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void CategoryName_WhenEmpty_Throws(string value)
    {
        Assert.Throws<ArgumentException>(() => CategoryName.Create(value));
    }

    [Fact]
    public void CategoryName_WhenTooLong_Throws()
    {
        Assert.Throws<ArgumentException>(() => CategoryName.Create(new string('a', 101)));
    }

    [Fact]
    public void CategoryColor_AcceptsSixDigitHex()
    {
        Assert.Equal("#22C55E", CategoryColor.Create("#22C55E").Value);
    }

    [Theory]
    [InlineData("22C55E")]
    [InlineData("#22C55")]
    [InlineData("#22C55E9")]
    [InlineData("#GGGGGG")]
    public void CategoryColor_WhenInvalid_Throws(string value)
    {
        Assert.Throws<ArgumentException>(() => CategoryColor.Create(value));
    }
}
