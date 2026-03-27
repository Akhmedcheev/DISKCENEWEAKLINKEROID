using System.Text;
using System.Text.Json;

namespace WeakestLink.Network;

public sealed class VotingBroadcastPayload
{
    public string State { get; set; } = string.Empty;
    public int Stage { get; set; }
    public bool VotesAccepted { get; set; }
    public int SecondsRemaining { get; set; }
    public string StrongestLink { get; set; } = string.Empty;
    public string Prediction { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string ResultsText { get; set; } = string.Empty;
    public string TieMessage { get; set; } = string.Empty;
    public string SelectedPlayer { get; set; } = string.Empty;
    public string TallyText { get; set; } = string.Empty;

    public static string Serialize(VotingBroadcastPayload payload)
    {
        var json = JsonSerializer.Serialize(payload);
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
    }

    public static bool TryDeserialize(string? encodedPayload, out VotingBroadcastPayload? payload)
    {
        payload = null;

        if (string.IsNullOrWhiteSpace(encodedPayload))
        {
            return false;
        }

        try
        {
            var json = Encoding.UTF8.GetString(Convert.FromBase64String(encodedPayload));
            payload = JsonSerializer.Deserialize<VotingBroadcastPayload>(json);
            return payload is not null;
        }
        catch
        {
            return false;
        }
    }
}
