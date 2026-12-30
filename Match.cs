using System;
using System.Linq;
using System.Globalization;
using System.Web.Script.Serialization;
using Row = System.Collections.Generic.Dictionary<string,object>;

public class Match {
    public string Id, Map, You, Enemy, YourName, EnemyName;
    public DateTime Start;
    public bool Pending { get { return You == Waiting || Enemy == Waiting; } }

    const string Waiting = "Pending";
    const int MaximumFutureMinutes = 2;
    const int MaximumMatchAgeHours = 6;

    public static string Profile(string json) {
        return Field(Rows(Parse(json), "profiles").Single(), "profileId");
    }

    public static Match Read(string json, string profile, DateTime now) {
        // A newer completed game also supersedes an older orphaned live record.
        var latest = Rows(Parse(json), "matches")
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
        var opponent = players.First(player => player != localPlayer);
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

    static DateTime ReadStart(Row match) {
        DateTime start;
        DateTime.TryParse(Field(match, "started"), CultureInfo.InvariantCulture,
            DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out start);
        return start;
    }

    static bool IsUnfinished(Row match) {
        // Missing finish status is ambiguous; only an explicit null indicates live play.
        if (Field(match, "matchId") == "" || !match.ContainsKey("finished") || match["finished"] != null) {
            return false;
        }

        string abandoned = Field(match, "abandoned");
        return abandoned == "" || abandoned == "False";
    }

    static string Civ(Row player) {
        // Companion keys match the catalog even when the display name is
        // singular or localized. Keep unresolved picks pending for the next poll.
        var catalog = Catalog.Load();
        return catalog.Name(Field(player, "civ")) ?? catalog.Name(Field(player, "civName")) ?? Waiting;
    }

    static string Field(Row row, string key) {
        return row.ContainsKey(key) ? Convert.ToString(row[key], CultureInfo.InvariantCulture).Trim() : "";
    }

    static Row[] Rows(Row row, string key) {
        object rowValue;
        if (!row.TryGetValue(key, out rowValue) || !(rowValue is object[])) {
            throw new FormatException(key);
        }
        return ((object[])rowValue).Cast<Row>().ToArray();
    }

    static Row Parse(string json) {
        return (Row)new JavaScriptSerializer().DeserializeObject(json);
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
