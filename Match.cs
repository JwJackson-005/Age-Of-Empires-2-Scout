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
    static string Field(Row r, string key) {
        return r.ContainsKey(key) ? Convert.ToString(r[key], CultureInfo.InvariantCulture).Trim() : "";
    }
    static Row[] Rows(Row r, string key) {
        object v;
        if (!r.TryGetValue(key,out v) || !(v is object[])) throw new FormatException(key);
        return ((object[])v).Cast<Row>().ToArray();
    }
    static Row Parse(string json) {
        return (Row)new JavaScriptSerializer().DeserializeObject(json);
    }
    public static string Profile(string json) {
        return Field(Rows(Parse(json),"profiles").Single(),"profileId");
    }
    static string Civ(Row p) {
        // Companion keys match the catalog even when the display name is
        // singular or localized. Keep unresolved picks pending for the next poll.
        var catalog=Catalog.Load();
        return catalog.Name(Field(p,"civ")) ?? catalog.Name(Field(p,"civName")) ?? Waiting;
    }
    public static Match Read(string json,string profile,DateTime now) {
        // A newer completed game also supersedes an older orphaned live record.
        var latest = Rows(Parse(json),"matches").Select(r => {
            DateTime start;
            DateTime.TryParse(Field(r,"started"),CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal|DateTimeStyles.AssumeUniversal,out start);
            return new {r,start};
        }).Where(x=>x.start<=now.AddMinutes(2) && x.start>=now.AddHours(-6))
          .OrderByDescending(x=>x.start).FirstOrDefault();
        if(latest==null) return null;
        var m=latest.r;
        if(Field(m,"matchId")=="" || !m.ContainsKey("finished") || m["finished"]!=null ||
           (Field(m,"abandoned")!="" && Field(m,"abandoned")!="False")) return null;
        var teams=Rows(m,"teams");
        if(teams.Length!=2 || teams.Any(t=>Rows(t,"players").Length!=1)) return null;
        var players=teams.Select(t=>Rows(t,"players")[0]).ToArray();
        if(players.Any(p=>Field(p,"won")!="" || Field(p,"profileId")=="") ||
           players.Count(p=>Field(p,"profileId")==profile)!=1) return null;
        var me=players.First(p=>Field(p,"profileId")==profile);
        var other=players.First(p=>p!=me);
        return new Match { Id=Field(m,"matchId"), Start=latest.start, Map=Field(m,"mapName"),
            You=Civ(me), Enemy=Civ(other), YourName=Field(me,"name"), EnemyName=Field(other,"name") };
    }
}

public class Session {
    public Match Current;
    string lastOpened;
    DateTime newest;
    public bool Apply(Match m) {
        if(m==null) { Current=null; return false; }
        if(m.Start<newest) return false;
        newest=m.Start;
        Current=m;
        if(m.Id==lastOpened) return false;
        lastOpened=m.Id;
        return true;
    }
}
