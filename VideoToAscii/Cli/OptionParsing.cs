using System.CommandLine.Parsing;
using System.Globalization;

using VideoToAscii.Models;

namespace VideoToAscii.Cli;

internal static class OptionParsing
{
    private const int LongestSide = 1000;

    public static CellSize? ParseSize(ArgumentResult result)
    {
        var text = result.Tokens.Single().Value;

        if (text.ToLowerInvariant().Split('x') is [var columnsText, var rowsText]
            && int.TryParse(columnsText, NumberStyles.None, CultureInfo.InvariantCulture, out var columns)
            && int.TryParse(rowsText, NumberStyles.None, CultureInfo.InvariantCulture, out var rows)
            && columns is >= 2 and <= LongestSide
            && rows is >= 1 and <= LongestSide)
        {
            return new CellSize(columns, rows);
        }

        result.AddError($"'{text}' is not a valid size. Use columns x rows, for example 120x30.");
        return null;
    }

    public static double ParseNumber(ArgumentResult result, double minimum, double maximum)
    {
        var text = result.Tokens.Single().Value;

        if (double.TryParse(text, CultureInfo.InvariantCulture, out var number) && number >= minimum && number <= maximum)
            return number;

        result.AddError(string.Create(CultureInfo.InvariantCulture, $"'{text}' is not a number between {minimum} and {maximum}."));
        return default;
    }

    public static int ParseWholeNumber(ArgumentResult result, int minimum, int maximum)
    {
        var text = result.Tokens.Single().Value;

        if (int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number >= minimum && number <= maximum)
            return number;

        result.AddError(maximum == int.MaxValue
            ? $"'{text}' is not a whole number of at least {minimum}."
            : $"'{text}' is not a whole number between {minimum} and {maximum}.");
        return default;
    }

    public static TimeSpan ParseTime(ArgumentResult result)
    {
        var text = result.Tokens.Single().Value;
        var seconds = 0.0;

        foreach (var part in text.Split(':'))
        {
            if (!double.TryParse(part, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number))
            {
                result.AddError($"'{text}' is not a valid time. Use seconds or minutes and seconds, for example 90 or 1:30.");
                return default;
            }

            seconds = (seconds * 60) + number;
        }

        return TimeSpan.FromSeconds(Math.Min(seconds, TimeSpan.MaxValue.TotalSeconds / 2));
    }
}
