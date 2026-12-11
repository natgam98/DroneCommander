using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

/// <summary>
/// Deterministic check on the model's command. A move is allowed only if the operator's instruction
/// names its compass side (or, for RETURN_HOME, asks to go home); anything else becomes HOLD.
/// Compass words only: left, right, up, down and top are ambiguous ("fly up" is about height).
/// Words are matched case-insensitively, with one exception: the single letters N, S, E and W count
/// as compass directions only in upper case, as operators write them ("go N"). Lower-case single
/// letters are too common in ordinary text to count, and a letter straight after an apostrophe
/// never counts, so "drone's" and "DRONE'S" don't allow FLY_SOUTH.
/// </summary>
public static class CommandPolicy
{
    public const string Hold = "HOLD";

    // Each command and the whole words (lower case) that allow it.
    static readonly Dictionary<string, string[]> AllowingWords = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        ["FLY_NORTH"] = new[] { "north", "northern", "northward", "northwards" },
        ["FLY_SOUTH"] = new[] { "south", "southern", "southward", "southwards" },
        ["FLY_EAST"] = new[] { "east", "eastern", "eastward", "eastwards" },
        ["FLY_WEST"] = new[] { "west", "western", "westward", "westwards" },
        ["RETURN_HOME"] = new[] { "home", "base", "back", "return", "rtb" },
    };

    // The upper-case single letter that also allows each direction, matched case-sensitively.
    static readonly Dictionary<string, string> CompassLetters = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["FLY_NORTH"] = "N",
        ["FLY_SOUTH"] = "S",
        ["FLY_EAST"] = "E",
        ["FLY_WEST"] = "W",
    };

    // Words are runs of letters, so "northeast" is one word and "north-east" is two.
    static readonly Regex WordPattern = new Regex(@"\p{L}+", RegexOptions.CultureInvariant);

    /// <summary>
    /// Returns the command to propose and a short reason.
    /// The command must match exactly (upper case, as the grammar produces it); the instruction's words are matched case-insensitively.
    /// </summary>
    public static (string Command, string Reason) Check(string instruction, string modelCommand)
    {
        instruction ??= "";
        string command = modelCommand?.Trim() ?? "";

        if (command == Hold)
            return (Hold, "model chose HOLD");

        if (!AllowingWords.TryGetValue(command, out var allowing))
            return (Hold, $"blocked \"{command}\": not a known command");

        var matches = WordPattern.Matches(instruction).Cast<Match>().ToList();
        var words = new HashSet<string>(matches.Select(m => m.Value.ToLowerInvariant()));

        // Upper-case single letters, except one straight after an apostrophe (a possessive "S").
        var letters = new HashSet<string>(matches
            .Where(m => m.Length == 1 && char.IsUpper(m.Value[0]) && !AfterApostrophe(instruction, m.Index))
            .Select(m => m.Value),
            StringComparer.Ordinal);

        string found = allowing.FirstOrDefault(words.Contains);
        if (found == null && CompassLetters.TryGetValue(command, out var letter) && letters.Contains(letter))
            found = letter;

        if (found != null)
            return (command, $"allowed: instruction says \"{found}\"");

        string accepted = string.Join(", ", allowing);
        if (CompassLetters.TryGetValue(command, out var blockedLetter)) accepted += $" or {blockedLetter}";
        return (Hold, $"blocked {command}: instruction has none of {accepted}");
    }

    static bool AfterApostrophe(string text, int index) =>
        index > 0 && (text[index - 1] == '\'' || text[index - 1] == '’');
}
