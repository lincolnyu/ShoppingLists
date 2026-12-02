using ShoppingLists.Core;

namespace ShoppingLists.Core.Tests;

public class NameMatcherTests
{
    private static readonly string[] Names = { "Banana", "Apple", "Pineapple", "Grapes", "apple juice", "Milk" };

    [Fact]
    public void EmptyInputGivesNothing()
    {
        Assert.Empty(NameMatcher.Match(Names, ""));
        Assert.Empty(NameMatcher.Match(Names, "   "));
        Assert.Empty(NameMatcher.Match(Names, null));
    }

    [Fact]
    public void OrdersByMatchPositionThenAlphabetically()
    {
        var result = NameMatcher.Match(Names, "ap");
        // position 0: "Apple", "apple juice"; position 4: "Grapes", "Pineapple"
        Assert.Equal(new[] { "Apple", "apple juice", "Grapes", "Pineapple" }, result);
    }

    [Fact]
    public void MatchIsCaseInsensitiveAndAnywhere()
    {
        Assert.Equal(new[] { "Milk" }, NameMatcher.Match(Names, "ILK"));
    }

    [Fact]
    public void NoMatchGivesEmpty()
    {
        Assert.Empty(NameMatcher.Match(Names, "xyz"));
    }
}
