using PatternGen.Core.Catalog;

namespace PatternGen.Core.Tests;

public class SpecificationParserTests
{
    [Fact]
    public void Parses_single_argument_call()
    {
        var check = SpecificationParser.Parse("IsClass(subject)");

        Assert.Equal("IsClass", check.Name);
        Assert.Equal(new[] { "subject" }, check.Args);
    }

    [Fact]
    public void Parses_multi_argument_call()
    {
        var check = SpecificationParser.Parse("NotSame(subject, observer)");

        Assert.Equal("NotSame", check.Name);
        Assert.Equal(new[] { "subject", "observer" }, check.Args);
    }

    [Fact]
    public void Parses_zero_argument_call()
    {
        var check = SpecificationParser.Parse("Always()");

        Assert.Equal("Always", check.Name);
        Assert.Empty(check.Args);
    }

    [Fact]
    public void Strips_quotes_from_string_literal_args()
    {
        var check = SpecificationParser.Parse("HasMethod(subject, \"Notify\")");

        Assert.Equal(new[] { "subject", "Notify" }, check.Args);
    }

    [Fact]
    public void Rejects_invalid_syntax()
    {
        Assert.Throws<CatalogLoadException>(() => SpecificationParser.Parse("not a call"));
        Assert.Throws<CatalogLoadException>(() => SpecificationParser.Parse("Missing("));
    }
}
