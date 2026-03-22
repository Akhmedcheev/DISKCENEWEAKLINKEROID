namespace WeakestLink.Views;

internal static class AudienceScreenFinalDuelHelper
{
    public static (IReadOnlyList<bool?> PlayerOne, IReadOnlyList<bool?> PlayerTwo, int GroupIndex) SelectVisibleGroup(
        IReadOnlyList<bool?> playerOne,
        IReadOnlyList<bool?> playerTwo)
    {
        var maxCount = Math.Max(Math.Max(playerOne.Count, playerTwo.Count), 5);
        var groupIndex = Math.Max(0, (maxCount - 1) / 5);

        while (groupIndex > 0 &&
               GroupHasNoAnswers(playerOne, groupIndex) &&
               GroupHasNoAnswers(playerTwo, groupIndex))
        {
            groupIndex--;
        }

        return (SliceGroup(playerOne, groupIndex), SliceGroup(playerTwo, groupIndex), groupIndex);
    }

    public static IReadOnlyList<bool?> ParseScore(string? serialized)
    {
        if (string.IsNullOrWhiteSpace(serialized))
        {
            return Array.Empty<bool?>();
        }

        return serialized
            .Split(',', StringSplitOptions.TrimEntries)
            .Select(item => item switch
            {
                "1" => true,
                "0" => false,
                _ => (bool?)null
            })
            .ToArray();
    }

    private static bool GroupHasNoAnswers(IReadOnlyList<bool?> source, int groupIndex)
    {
        var start = groupIndex * 5;
        var end = start + 5;

        for (var index = start; index < end; index++)
        {
            if (index < source.Count && source[index].HasValue)
            {
                return false;
            }
        }

        return true;
    }

    private static IReadOnlyList<bool?> SliceGroup(IReadOnlyList<bool?> source, int groupIndex)
    {
        var values = new bool?[5];
        var start = groupIndex * 5;

        for (var offset = 0; offset < values.Length; offset++)
        {
            var sourceIndex = start + offset;
            if (sourceIndex < source.Count)
            {
                values[offset] = source[sourceIndex];
            }
        }

        return values;
    }
}
