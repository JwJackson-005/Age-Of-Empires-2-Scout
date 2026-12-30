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
        int count=0;
        foreach(var x in db.Cards.Keys) foreach(var y in db.Cards.Keys) {
            var pair=read(row.Replace("franks",y.ToLowerInvariant()).Replace("Britons",x));
            if(db.Find(pair.You)!=db.Cards[x] || db.Find(pair.Enemy)!=db.Cards[y]) throw new Exception(x+" / "+y);
            count++;
        }
        Check(count==3136,"all 3,136 ordered pairs through match parser and catalog");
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
