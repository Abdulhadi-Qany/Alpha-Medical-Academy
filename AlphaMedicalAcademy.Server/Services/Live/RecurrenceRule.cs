namespace AlphaMedicalAcademy.Server.Services.Live;

// Minimal RRULE expander supporting FREQ=DAILY|WEEKLY with optional INTERVAL and COUNT.
internal static class RecurrenceRule
{
    public static List<DateTimeOffset> Expand(string? rule, DateTimeOffset start, int maxOccurrences = 52)
    {
        var occurrences = new List<DateTimeOffset> { start };
        if (string.IsNullOrWhiteSpace(rule)) return occurrences;

        var parts = rule.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        string freq = "DAILY";
        var interval = 1;
        int? count = null;
        foreach (var part in parts)
        {
            var kv = part.Split('=', 2);
            if (kv.Length != 2) continue;
            switch (kv[0].ToUpperInvariant())
            {
                case "FREQ": freq = kv[1].ToUpperInvariant(); break;
                case "INTERVAL": interval = int.TryParse(kv[1], out var iv) && iv > 0 ? iv : 1; break;
                case "COUNT": count = int.TryParse(kv[1], out var c) && c > 0 ? c : null; break;
            }
        }

        var total = count ?? maxOccurrences + 1;
        var step = freq == "WEEKLY" ? TimeSpan.FromDays(7 * interval) : TimeSpan.FromDays(interval);
        var current = start;
        while (occurrences.Count < total && occurrences.Count < maxOccurrences)
        {
            current = current.Add(step);
            occurrences.Add(current);
        }
        return occurrences;
    }
}