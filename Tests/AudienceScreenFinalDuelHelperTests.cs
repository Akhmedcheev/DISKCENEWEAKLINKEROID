using WeakestLink.Views;

namespace WeakestLink.Tests;

public sealed class AudienceScreenFinalDuelHelperTests
{
    [Fact]
    public void SelectVisibleGroup_UsesFirstFiveSlots_ForRegularFinal()
    {
        var playerOne = new bool?[] { true, false, true, null, null };
        var playerTwo = new bool?[] { false, true, false, null, null };

        var (visibleOne, visibleTwo, groupIndex) = AudienceScreenFinalDuelHelper.SelectVisibleGroup(playerOne, playerTwo);

        Assert.Equal(0, groupIndex);
        Assert.Equal(playerOne, visibleOne);
        Assert.Equal(playerTwo, visibleTwo);
    }

    [Fact]
    public void SelectVisibleGroup_ShowsSuddenDeathWindow_WhenNewAnswersAppear()
    {
        var playerOne = new bool?[] { true, false, true, false, true, true };
        var playerTwo = new bool?[] { false, true, false, true, false };

        var (visibleOne, visibleTwo, groupIndex) = AudienceScreenFinalDuelHelper.SelectVisibleGroup(playerOne, playerTwo);

        Assert.Equal(1, groupIndex);
        Assert.Equal(new bool?[] { true, null, null, null, null }, visibleOne);
        Assert.Equal(new bool?[] { null, null, null, null, null }, visibleTwo);
    }

    [Fact]
    public void SelectVisibleGroup_FallsBack_WhenLatestGroupIsEmptyForBothPlayers()
    {
        var playerOne = new bool?[] { true, false, true, false, true, null, null, null, null, null };
        var playerTwo = new bool?[] { false, true, false, true, false, null, null, null, null, null };

        var (visibleOne, visibleTwo, groupIndex) = AudienceScreenFinalDuelHelper.SelectVisibleGroup(playerOne, playerTwo);

        Assert.Equal(0, groupIndex);
        Assert.Equal(new bool?[] { true, false, true, false, true }, visibleOne);
        Assert.Equal(new bool?[] { false, true, false, true, false }, visibleTwo);
    }

    [Fact]
    public void ParseScore_ParsesKnownTokens_AndKeepsEmptySlots()
    {
        var parsed = AudienceScreenFinalDuelHelper.ParseScore("1,0,,1");

        Assert.Equal(new bool?[] { true, false, null, true }, parsed);
    }
}
