using WeakestLink.Network;

namespace WeakestLink.Tests;

public sealed class VotingBroadcastPayloadTests
{
    [Fact]
    public void Serialize_ThenTryDeserialize_RoundTripsAllFields()
    {
        var payload = new VotingBroadcastPayload
        {
            State = "Discussion",
            Stage = 4,
            VotesAccepted = true,
            SecondsRemaining = 17,
            StrongestLink = "Максим",
            Prediction = "Елена",
            Reason = "Ничья: решение за сильным звеном Максим.",
            ResultsText = "> Елена   3 голоса",
            TieMessage = "Ничья между двумя игроками.",
            SelectedPlayer = "Елена",
            TallyText = "ВЫБЫВАЕТ Елена (3 голоса)."
        };

        var encoded = VotingBroadcastPayload.Serialize(payload);
        var success = VotingBroadcastPayload.TryDeserialize(encoded, out var decoded);

        Assert.True(success);
        Assert.NotNull(decoded);
        Assert.Equal(payload.State, decoded!.State);
        Assert.Equal(payload.Stage, decoded.Stage);
        Assert.Equal(payload.VotesAccepted, decoded.VotesAccepted);
        Assert.Equal(payload.SecondsRemaining, decoded.SecondsRemaining);
        Assert.Equal(payload.StrongestLink, decoded.StrongestLink);
        Assert.Equal(payload.Prediction, decoded.Prediction);
        Assert.Equal(payload.Reason, decoded.Reason);
        Assert.Equal(payload.ResultsText, decoded.ResultsText);
        Assert.Equal(payload.TieMessage, decoded.TieMessage);
        Assert.Equal(payload.SelectedPlayer, decoded.SelectedPlayer);
        Assert.Equal(payload.TallyText, decoded.TallyText);
    }

    [Theory]
    [InlineData("")]
    [InlineData("%%%")]
    [InlineData("bm90LWpzb24=")]
    public void TryDeserialize_InvalidPayload_ReturnsFalse(string encodedPayload)
    {
        var success = VotingBroadcastPayload.TryDeserialize(encodedPayload, out var decoded);

        Assert.False(success);
        Assert.Null(decoded);
    }
}
