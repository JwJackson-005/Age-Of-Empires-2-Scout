using System;
using System.Linq;
using System.Globalization;
using System.Text.Json;

public class Match {
    public string Id, Map, You, Enemy, YourName, EnemyName;
    public DateTime Start;
    public bool Pending { get { return You == Waiting || Enemy == Waiting; } }

    const string Waiting = "Pending";
    const int MaximumFutureMinutes = 2;
    const int MaximumMatchAgeHours = 6;

    public static string Profile(string json) {
        using var document = JsonDocument.Parse(json);
        return Field(Rows(document.RootElement, "profiles").Single(), "profileId");
    }

    public static Match Read(string json, string profile, DateTime now) {
        // A newer completed game also supersedes an older orphaned live record.
        using var document = JsonDocument.Parse(json);
        var latest = Rows(document.RootElement, "matches")
            .Select(match => new { Match = match, Start = ReadStart(match) })
            .Where(match => match.Start <= now.AddMinutes(MaximumFutureMinutes) &&
                match.Start >= now.AddHours(-MaximumMatchAgeHours))
            .OrderByDescending(match => match.Start)
            .FirstOrDefault();

        if (latest == null || !IsUnfinished(latest.Match)) {
            return null;
        }

        var teams = Rows(latest.Match, "teams");
        if (teams.Length != 2 || teams.Any(team => Rows(team, "players").Length != 1)) {
            return null;
        }

        var players = teams.Select(team => Rows(team, "players")[0]).ToArray();
        if (players.Any(player => Field(player, "won") != "" || Field(player, "profileId") == "") ||
            players.Count(player => Field(player, "profileId") == profile) != 1) {
            return null;
        }

        var localPlayer = players.First(player => Field(player, "profileId") == profile);
        var opponent = players.First(player => Field(player, "profileId") != profile);
        return new Match {
            Id = Field(latest.Match, "matchId"),
            Start = latest.Start,
            Map = Field(latest.Match, "mapName"),
            You = Civ(localPlayer),
            Enemy = Civ(opponent),
            YourName = Field(localPlayer, "name"),
            EnemyName = Field(opponent, "name")
        };
    }

    static DateTime ReadStart(JsonElement match) {
        DateTime start;
        DateTime.TryParse(Field(match, "started"), CultureInfo.InvariantCulture,
            DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out start);
        return start;
    }

    static bool IsUnfinished(JsonElement match) {
        // Missing finish status is ambiguous; only an explicit null indicates live play.
        if (Field(match, "matchId") == "" || !match.TryGetProperty("finished", out var finished) || finished.ValueKind != JsonValueKind.Null) {
            return false;
        }

        string abandoned = Field(match, "abandoned");
        return abandoned == "" || abandoned == "False";
    }

    static string Civ(JsonElement player) {
        // Companion keys match the catalog even when the display name is
        // singular or localized. Keep unresolved picks pending for the next poll.
        var catalog = Catalog.Load();
        return catalog.Name(Field(player, "civ")) ?? catalog.Name(Field(player, "civName")) ?? Waiting;
    }

    static string Field(JsonElement row, string key) {
        if (!row.TryGetProperty(key, out var value) || value.ValueKind == JsonValueKind.Null) {
            return "";
        }

        // Match the previous invariant scalar conversion: numeric IDs and
        // strings are compared consistently, and JSON false means "False".
        if (value.ValueKind == JsonValueKind.Number) {
            if (value.TryGetInt64(out long integer)) {
                return integer.ToString(CultureInfo.InvariantCulture);
            }
            if (value.TryGetDecimal(out decimal number)) {
                return number.ToString(CultureInfo.InvariantCulture);
            }
            return value.GetDouble().ToString(CultureInfo.InvariantCulture);
        }
        if (value.ValueKind == JsonValueKind.True) {
            return "True";
        }
        if (value.ValueKind == JsonValueKind.False) {
            return "False";
        }

        return value.ToString().Trim();
    }

    static JsonElement[] Rows(JsonElement row, string key) {
        if (row.ValueKind != JsonValueKind.Object || !row.TryGetProperty(key, out var value) ||
            value.ValueKind != JsonValueKind.Array) {
            throw new FormatException(key);
        }
        var rows = value.EnumerateArray().ToArray();
        if (rows.Any(item => item.ValueKind != JsonValueKind.Object)) {
            throw new FormatException(key);
        }
        return rows;
    }

}

public class Session {
    public Match Current;
    string lastOpenedMatchId;
    DateTime newestMatchStart;

    public bool Apply(Match m) {
        if (m == null) {
            Current = null;
            return false;
        }

        if (m.Start < newestMatchStart) {
            return false;
        }

        newestMatchStart = m.Start;
        Current = m;
        if (m.Id == lastOpenedMatchId) {
            return false;
        }

        lastOpenedMatchId = m.Id;
        return true;
    }
}
