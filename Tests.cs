using System;
using System.IO;
using System.Linq;
class Tests {
    static void Check(bool ok,string title) {
        if(!ok) throw new Exception(title);
        Console.WriteLine("PASS "+title);
    }
    static void Main(string[] args) {
        var now=new DateTime(2026,1,1,12,0,0,DateTimeKind.Utc);
        string row=@"{'matchId':1,'started':'2026-01-01T11:50:00Z','finished':null,
        'teams':[{'players':[{'profileId':9,'civ':'franks','won':null}]},
        {'players':[{'profileId':'7','civName':'Britons'}]}]}".Replace('\'','"');
        Func<string,Match> read=r=>Match.Read("{\"matches\":["+r+"]}","7",now);
        var a=read(row);
        Check(a.You=="Britons" && a.Enemy=="Franks","reversed roster and mixed IDs");
        Check(read(row.Replace("franks","britons")).Enemy=="Britons","mirror");
        Check(read(row.Replace("franks","random")).Pending,"random");
        Check(read(row.Replace("finished","absent"))==null,"missing finish status");
        Check(read(row.Replace("2026","2025"))==null,"stale");
        Check(read(row.Replace("11:50", "06:00")) != null, "six-hour age boundary");
        Check(read(row.Replace("11:50", "05:59")) == null, "older than six hours");
        Check(read(row.Replace("11:50", "12:02")) != null, "two-minute future tolerance");
        Check(read(row.Replace("11:50", "12:03")) == null, "too far in the future");
        Check(read(row.Replace("\"finished\":null", "\"finished\":null,\"abandoned\":true")) == null,
            "abandoned match");
        Check(read(row.Replace("\"finished\":null", "\"finished\":null,\"abandoned\":false")) != null,
            "explicitly not abandoned");
        Check(read(row.Replace("7","8"))==null,"missing self");
        Check(read(row.Replace("null","true"))==null,"finished");
        string next=row.Replace("Id\":1","Id\":2").Replace("11:50","11:55");
        Check(read(row+","+next.Replace("null","true"))==null,"newer result supersedes stale game");
        var s=new Session();
        Check(s.Apply(read(row.Replace("franks","random"))) && !s.Apply(a) && !s.Current.Pending,"update without reopening");
        Check(s.Apply(read(next+","+row)) && !s.Apply(a) && s.Current.Id=="2","next match and out-of-order response");
        Check(!s.Apply(null) && s.Current==null,"clear");
        Check(Match.Profile("{\"profiles\":[{\"profileId\":123}]}")=="123","Steam mapping");
        var db=Catalog.Load();
        Check(db.Cards.Count==56 && db.Cards.Values.All(c=>c.Caps.Length==11 && c.Armor.Length==5 &&
            new[]{c.Role,c.Bonuses,c.Units,c.Unique,c.Team,c.Smith,c.Other,c.Gaps,c.Absent}.All(v=>!String.IsNullOrWhiteSpace(v))),"complete catalog");
        // Observed /api/matches civ | civName | expected Scout key.
        // No player identifiers or match metadata are stored in these fixtures.
        var samples=new string[]{
            "armenians|Armenians|Armenians",
            "aztecs|Aztecs|Aztecs",
            "bengalis|Bengalis|Bengalis",
            "berbers|Berbers|Berbers",
            "bohemians|Bohemians|Bohemians",
            "britons|Britons|Britons",
            "bulgarians|Bulgarians|Bulgarians",
            "burgundians|Burgundians|Burgundians",
            "burmese|Burmese|Burmese",
            "byzantines|Byzantines|Byzantines",
            "celts|Celts|Celts",
            "chinese|Chinese|Chinese",
            "cumans|Cumans|Cumans",
            "danes|Danes|Danes",
            "dravidians|Dravidians|Dravidians",
            "ethiopians|Ethiopians|Ethiopians",
            "franks|Franks|Franks",
            "georgians|Georgians|Georgians",
            "goths|Goths|Goths",
            "gurjaras|Gurjaras|Gurjaras",
            "hindustanis|Hindustanis|Hindustanis",
            "huns|Huns|Huns",
            "incas|Inca|Incas",
            "italians|Italians|Italians",
            "japanese|Japanese|Japanese",
            "jurchens|Jurchens|Jurchens",
            "khitans|Khitans|Khitans",
            "khmer|Khmer|Khmer",
            "koreans|Koreans|Koreans",
            "lithuanians|Lithuanians|Lithuanians",
            "magyars|Magyars|Magyars",
            "malay|Malay|Malay",
            "malians|Malians|Malians",
            "mapuche|Mapuche|Mapuche",
            "mayans|Maya|Mayans",
            "mongols|Mongols|Mongols",
            "muisca|Muisca|Muisca",
            "persians|Persians|Persians",
            "poles|Poles|Poles",
            "portuguese|Portuguese|Portuguese",
            "romans|Romans|Romans",
            "saracens|Saracens|Saracens",
            "saxons|Saxons|Saxons",
            "shu|Shu|Shu",
            "sicilians|Sicilians|Sicilians",
            "slavs|Slavs|Slavs",
            "spanish|Spanish|Spanish",
            "tatars|Tatars|Tatars",
            "teutons|Teutons|Teutons",
            "tupi|Tupi|Tupi",
            "turks|Turks|Turks",
            "varangians|Varangians|Varangians",
            "vietnamese|Vietnamese|Vietnamese",
            "vikings|Vikings|Vikings",
            "wei|Wei|Wei",
            "wu|Wu|Wu",
        }.Select(v=>v.Split('|')).ToArray();
        Check(samples.Length==db.Cards.Count && samples.Select(v=>v[2]).OrderBy(v=>v)
            .SequenceEqual(db.Cards.Keys.OrderBy(v=>v)),"API fixtures cover the entire catalog exactly once");
        Func<string,string,string> fields=(key,name)=>"\"civ\":\""+key+"\",\"civName\":\""+name+"\"";
        var template=row.Replace("\"civName\":\"Britons\"","@local").Replace("\"civ\":\"franks\"","@other");
        Func<string,string,Match> parsePlayers=(me,other)=>read(template.Replace("@local",me).Replace("@other",other));
        foreach(var sample in samples) {
            var single=read(row.Replace("Britons",sample[1]).Replace("franks",sample[0]));
            if(single.You!=sample[2] || single.Enemy!=sample[2])throw new Exception("Single field: "+sample[2]);
        }
        Console.WriteLine("PASS civ alone and civName alone for all 56 civilizations");
        var fallback=parsePlayers(fields("mayans","Unrecognized"),fields("unlisted","Inca"));
        Check(fallback.You=="Mayans" && fallback.Enemy=="Incas","prefer key and fall back to display label");
        Check(parsePlayers(fields("mayans","Franks"),fields("incas","Maya")).You=="Mayans","conflicting label");
        Check(parsePlayers(fields("unknown","Unlisted"),fields("random","Random")).Pending,"unresolved picks");
        int count=0;
        foreach(var x in samples) foreach(var y in samples) {
            var pair=parsePlayers(fields(x[0],x[1]),fields(y[0],y[1]));
            if(pair.You!=x[2] || pair.Enemy!=y[2] || db.Find(pair.You)!=db.Cards[x[2]] ||
               db.Find(pair.Enemy)!=db.Cards[y[2]])throw new Exception(x[0]+" / "+y[0]);
            count++;
        }
        Check(count==3136,"all 3,136 ordered API pairs through parser and catalog");
        Check(db.Find("Pending")==null && db.Find("unlisted")==null,"no invented data");
        Check(db.Find("Britons").Gaps.Contains("Paladin") && !db.Find("Britons").Smith.Contains("Bracer")
            && db.Find("Franks").Gaps.Contains("Arbalester") && db.Find("Franks").Smith.Contains("Bracer"),"British and Frankish gaps");
        Check(db.Find("Persians").Caps[6]=="Savar" && !db.Find("Persians").Gaps.Contains("Paladin")
            && db.Find("Poles").Caps[5]=="Winged Hussar" && db.Find("Romans").Caps[0]=="Legionary","regional variants");
        Check(db.Find("Turks").Gaps.Contains("Pikeman") && db.Find("Turks").Gaps.Contains("Halberdier")
            && db.Find("Turks").Gaps.Contains("Elite Skirmisher"),"multi-tier gaps");
        if(args.Length>0) Check(Match.Read(File.ReadAllText(args[0]),"196240",new DateTime(2026,12,17,19,32,0,DateTimeKind.Utc))==null,"public history");
    }
}
