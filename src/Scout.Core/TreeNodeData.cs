using System.Collections.Generic;

public class TreeNodeData {
    public string Name,Kind;
    public bool Missing;
    public int X,Y,Parent;
}
public class Branch {
    public string Title {get;set;}
    public string Requires;
    public int Age;
    public bool Missing;
    public TreeNodeData[] Nodes;
    public static Dictionary<string,Branch[]> Load() {
        return EmbeddedJson.Load<Dictionary<string,Branch[]>>("trees.json");
    }
}
