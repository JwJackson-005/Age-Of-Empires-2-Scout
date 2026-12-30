using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

public class Card {
    public string Role, Bonuses, Units, Unique, Team, Smith, Other, Gaps, Absent, Regional;
    public string[] Armor, Caps;
}

public class Catalog {
    public string Revision;
    public string[] Lines;
    public Dictionary<string, Card> Cards;
    static readonly Lazy<Catalog> embeddedCatalog=new Lazy<Catalog>(ReadEmbedded);
    public static Catalog Load() {return embeddedCatalog.Value;}
    static Catalog ReadEmbedded() {
        using(var input=typeof(Catalog).Assembly.GetManifestResourceStream("catalog.json"))
        using(var catalogReader=new StreamReader(input)) {
            return new JavaScriptSerializer().Deserialize<Catalog>(catalogReader.ReadToEnd());
        }
    }
    public string Name(string input) {
        if (String.IsNullOrWhiteSpace(input)) {
            return null;
        }

        string key = input.Trim().Replace("_", "").Replace(" ", "").ToLowerInvariant();
        if (key.StartsWith("civ")) {
            key = key.Substring(3);
        }

        // Match the catalog's canonical spelling for known provider aliases.
        if (key == "maya") {
            key = "mayans";
        } else if (key == "inca") {
            key = "incas";
        } else if (key == "tupí" || key == "tupis") {
            key = "tupi";
        }

        return Cards.Keys.FirstOrDefault(name => name.ToLowerInvariant() == key);
    }
    public Card Find(string input) {
        string name=Name(input);
        return name==null?null:Cards[name];
    }
}
