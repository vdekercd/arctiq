using Arctiq.API.Helpers;

namespace Arctiq.API.Tests.Helpers;

public class SlugHelperTests
{
    [Theory]
    [InlineData("Hello World", "hello-world")]
    [InlineData("My Skill Name", "my-skill-name")]
    [InlineData("already-lowercase", "already-lowercase")]
    public void Slugify_ConvertsTolowercaseWithHyphens(string input, string expected)
    {
        Assert.Equal(expected, SlugHelper.Slugify(input));
    }

    [Theory]
    [InlineData("Hello  World", "hello-world")]
    [InlineData("a   b", "a-b")]
    public void Slugify_CollapsesMultipleSpaces(string input, string expected)
    {
        Assert.Equal(expected, SlugHelper.Slugify(input));
    }

    [Theory]
    [InlineData("hello---world", "hello-world")]
    [InlineData("a----b", "a-b")]
    public void Slugify_CollapsesConsecutiveHyphens(string input, string expected)
    {
        Assert.Equal(expected, SlugHelper.Slugify(input));
    }

    [Theory]
    [InlineData("Hello! @World#", "hello-world")]
    [InlineData("$pecial Ch@rs!", "pecial-ch-rs")]
    [InlineData("dots.and.stuff", "dots-and-stuff")]
    public void Slugify_RemovesSpecialCharacters(string input, string expected)
    {
        Assert.Equal(expected, SlugHelper.Slugify(input));
    }

    [Theory]
    [InlineData("  leading-and-trailing  ", "leading-and-trailing")]
    [InlineData(" spaced ", "spaced")]
    public void Slugify_TrimsWhitespace(string input, string expected)
    {
        Assert.Equal(expected, SlugHelper.Slugify(input));
    }

    [Theory]
    [InlineData("-leading-hyphen", "leading-hyphen")]
    [InlineData("trailing-hyphen-", "trailing-hyphen")]
    [InlineData("---both---", "both")]
    public void Slugify_TrimsLeadingAndTrailingHyphens(string input, string expected)
    {
        Assert.Equal(expected, SlugHelper.Slugify(input));
    }

    [Fact]
    public void Slugify_PreservesNumbers()
    {
        Assert.Equal("version-2-release", SlugHelper.Slugify("Version 2 Release"));
    }

    [Fact]
    public void Slugify_HandlesEmptyString()
    {
        Assert.Equal("", SlugHelper.Slugify(""));
    }

    [Fact]
    public void Slugify_HandlesSingleWord()
    {
        Assert.Equal("hello", SlugHelper.Slugify("Hello"));
    }
}
