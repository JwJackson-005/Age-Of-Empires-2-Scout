using System;
using System.IO;
using System.Linq;
class Tests {
    static void Check(bool condition,string title) {
        if(!condition) throw new Exception(title);
        Console.WriteLine("PASS "+title);
    }
    static void Main(string[] args) {
        var referenceTime=new DateTime(2026,1,1,12,0,0,DateTimeKind.Utc);
        string matchJson=@"{'matchId':1,'started':'2026-01-01T11:50:00Z','finished':null,
        'teams':[{'players':[{'profileId':9,'civ':'franks','won':null}]},
        {'players':[{'profileId':'7','civName':'Britons'}]}]}".Replace('\'','"');
        Func<string,Match> readMatch=matchRowJson=>Match.Read("{\"matches\":["+matchRowJson+"]}","7",referenceTime);
        var initialMatch=readMatch(matchJson);
        Check(initialMatch.You=="Britons" && initialMatch.Enemy=="Franks","reversed roster and mixed IDs");
        Check(readMatch(matchJson.Replace("franks","britons")).Enemy=="Britons","mirror");
        Check(readMatch(matchJson.Replace("franks","random")).Pending,"random");
        Check(readMatch(matchJson.Replace("finished","absent"))==null,"missing finish status");
        Check(readMatch(matchJson.Replace("2026","2025"))==null,"stale");
        Check(readMatch(matchJson.Replace("11:50", "06:00")) != null, "six-hour age boundary");
        Check(readMatch(matchJson.Replace("11:50", "05:59")) == null, "older than six hours");
        Check(readMatch(matchJson.Replace("11:50", "12:02")) != null, "two-minute future tolerance");
        Check(readMatch(matchJson.Replace("11:50", "12:03")) == null, "too far in the future");
        Check(readMatch(matchJson.Replace("\"finished\":null", "\"finished\":null,\"abandoned\":true")) == null,
            "abandoned match");
        Check(readMatch(matchJson.Replace("\"finished\":null", "\"finished\":null,\"abandoned\":false")) != null,
            "explicitly not abandoned");
        Check(readMatch(matchJson.Replace("7","8"))==null,"missing self");
        Check(readMatch(matchJson.Replace("null","true"))==null,"finished");
        string nextMatchJson=matchJson.Replace("Id\":1","Id\":2").Replace("11:50","11:55");
        Check(readMatch(matchJson+","+nextMatchJson.Replace("null","true"))==null,"newer result supersedes stale game");
        var session=new Session();
        Check(session.Apply(readMatch(matchJson.Replace("franks","random"))) && !session.Apply(initialMatch) && !session.Current.Pending,"update without reopening");
        Check(session.Apply(readMatch(nextMatchJson+","+matchJson)) && !session.Apply(initialMatch) && session.Current.Id=="2","next match and out-of-order response");
        Check(!session.Apply(null) && session.Current==null,"clear");
        Check(Match.Profile("{\"profiles\":[{\"profileId\":123}]}")=="123","Steam mapping");
        Check(Match.Profile("{\"profiles\":[{\"profileId\":\" 123 \"}]}") == "123", "string profile ID is trimmed");
        Check(Match.Profile("{\"profiles\":[{\"profileId\":4294967295}]}") == "4294967295", "large numeric profile ID");
        Check(readMatch(matchJson.Replace("\"matchId\":1", "\"matchId\":\" 1 \"")).Id == "1", "string match ID is trimmed");
        var catalog=Catalog.Load();
        Check(catalog.Cards.Count==56 && catalog.Cards.Values.All(card=>card.Caps.Length==11 && card.Armor.Length==5 &&
            new[]{card.Role,card.Bonuses,card.Units,card.Unique,card.Team,card.Smith,card.Other,card.Gaps,card.Absent}.All(cardText=>!String.IsNullOrWhiteSpace(cardText))),"complete catalog");
        var trees = Branch.Load();
        Check(trees.Count == catalog.Cards.Count &&
            trees.Keys.OrderBy(civilization => civilization).SequenceEqual(catalog.Cards.Keys.OrderBy(civilization => civilization)),
            "embedded tree keys match all 56 catalog civilizations");
        Check(trees.Values.SelectMany(branches => branches).Sum(branch => branch.Nodes.Length) == 9738,
            "embedded tree entry coverage");
        Check(trees["Britons"].SelectMany(branch => branch.Nodes).Any(node => node.Name == "Longbowman" && !node.Missing),
            "tree fields deserialize with civilization availability");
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
        }.Select(sampleText=>sampleText.Split('|')).ToArray();
        Check(samples.Length==catalog.Cards.Count && samples.Select(sample=>sample[2]).OrderBy(civilizationName=>civilizationName)
            .SequenceEqual(catalog.Cards.Keys.OrderBy(civilizationName=>civilizationName)),"API fixtures cover the entire catalog exactly once");
        Func<string,string,string> civilizationFields=(civilizationKey,civilizationName)=>"\"civ\":\""+civilizationKey+"\",\"civName\":\""+civilizationName+"\"";
        var rosterTemplate=matchJson.Replace("\"civName\":\"Britons\"","@local").Replace("\"civ\":\"franks\"","@other");
        Func<string,string,Match> parsePlayers=(localPlayerFields,opponentFields)=>readMatch(rosterTemplate.Replace("@local",localPlayerFields).Replace("@other",opponentFields));
        foreach(var sample in samples) {
            var singleFieldMatch=readMatch(matchJson.Replace("Britons",sample[1]).Replace("franks",sample[0]));
            if(singleFieldMatch.You!=sample[2] || singleFieldMatch.Enemy!=sample[2])throw new Exception("Single field: "+sample[2]);
        }
        Console.WriteLine("PASS civ alone and civName alone for all 56 civilizations");
        var fallbackMatch=parsePlayers(civilizationFields("mayans","Unrecognized"),civilizationFields("unlisted","Inca"));
        Check(fallbackMatch.You=="Mayans" && fallbackMatch.Enemy=="Incas","prefer key and fall back to display label");
        Check(parsePlayers(civilizationFields("mayans","Franks"),civilizationFields("incas","Maya")).You=="Mayans","conflicting label");
        Check(parsePlayers(civilizationFields("unknown","Unlisted"),civilizationFields("random","Random")).Pending,"unresolved picks");
        int matchupCount=0;
        foreach(var localCivilizationSample in samples) foreach(var opponentCivilizationSample in samples) {
            var parsedMatchup=parsePlayers(civilizationFields(localCivilizationSample[0],localCivilizationSample[1]),civilizationFields(opponentCivilizationSample[0],opponentCivilizationSample[1]));
            if(parsedMatchup.You!=localCivilizationSample[2] || parsedMatchup.Enemy!=opponentCivilizationSample[2] || catalog.Find(parsedMatchup.You)!=catalog.Cards[localCivilizationSample[2]] ||
               catalog.Find(parsedMatchup.Enemy)!=catalog.Cards[opponentCivilizationSample[2]])throw new Exception(localCivilizationSample[0]+" / "+opponentCivilizationSample[0]);
            matchupCount++;
        }
        Check(matchupCount==3136,"all 3,136 ordered API pairs through parser and catalog");
        Check(catalog.Find("Pending")==null && catalog.Find("unlisted")==null,"no invented data");
        Check(catalog.Find("Britons").Gaps.Contains("Paladin") && !catalog.Find("Britons").Smith.Contains("Bracer")
            && catalog.Find("Franks").Gaps.Contains("Arbalester") && catalog.Find("Franks").Smith.Contains("Bracer"),"British and Frankish gaps");
        Check(catalog.Find("Persians").Caps[6]=="Savar" && !catalog.Find("Persians").Gaps.Contains("Paladin")
            && catalog.Find("Poles").Caps[5]=="Winged Hussar" && catalog.Find("Romans").Caps[0]=="Legionary","regional variants");
        Check(catalog.Find("Turks").Gaps.Contains("Pikeman") && catalog.Find("Turks").Gaps.Contains("Halberdier")
            && catalog.Find("Turks").Gaps.Contains("Elite Skirmisher"),"multi-tier gaps");
        if(args.Length>0) Check(Match.Read(File.ReadAllText(args[0]),"196240",new DateTime(2026,12,17,19,32,0,DateTimeKind.Utc))==null,"public history");
    }
}
