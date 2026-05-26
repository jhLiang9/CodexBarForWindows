using System.Text.RegularExpressions;
using CodexBar.Core.Models;

namespace CodexBar.Providers.Codex;

internal static class CodexStatusParser
{
    public static List<MeterValue> ParseStatusOutput(string output)
    {
        var meters = new List<MeterValue>();
        var sessionMatch = Regex.Match(output, @"session[:\s]+(\d+)/(\d+)", RegexOptions.IgnoreCase);
        if (sessionMatch.Success && double.TryParse(sessionMatch.Groups[1].Value, out var sUsed) && double.TryParse(sessionMatch.Groups[2].Value, out var sLimit))
            meters.Add(new MeterValue { Type = MeterType.Session, Used = sUsed, Limit = sLimit });

        var weeklyMatch = Regex.Match(output, @"weekly[:\s]+(\d+)/(\d+)", RegexOptions.IgnoreCase);
        if (weeklyMatch.Success && double.TryParse(weeklyMatch.Groups[1].Value, out var wUsed) && double.TryParse(weeklyMatch.Groups[2].Value, out var wLimit))
            meters.Add(new MeterValue { Type = MeterType.Weekly, Used = wUsed, Limit = wLimit });

        return meters;
    }
}
