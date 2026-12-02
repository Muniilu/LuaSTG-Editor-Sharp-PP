using LuaSTGEditorSharp.EditorData.Message;
using LuaSTGEditorSharp.EditorData.Node.NodeAttributes;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;

namespace LuaSTGEditorSharp.EditorData.Node.General;

[IgnoreAttributesParityCheck]
[Serializable, NodeIcon("iterate.png")]
public class IterateNode : TreeNode
{
    [JsonConstructor]
    public IterateNode() : base() { }
    public IterateNode(DocumentData workspace) : base(workspace) {
        attributes.Add(new AttrItem("Table"));
        attributes.Add(new DependencyAttrItem("Is Array?", "true", this, "bool"));
        attributes.Add(new AttrItem("Index Name (optional)"));
        attributes.Add(new AttrItem("Value Name (optional)"));
    }

    public override void ReflectAttr(DependencyAttrItem relatedAttrItem, DependencyAttributeChangedEventArgs args) {
        string isArray = relatedAttrItem.AttrInput;
        string keyType = null;

        if (isArray == "true") keyType = "Index";
        else if (isArray == "false") keyType = "Key";

        if (keyType is not null)
            attributes[2] = new AttrItem($"{keyType} Name (optional)", attributes[2].attrInput);
    }

    public override IEnumerable<string> ToLua(int spacing) {
        string sp = Indent(spacing);

        string iterator = attributes[1].AttrInput == "true" ? "ipairs" : "pairs";
        string keyName = attributes[2].AttrInput;
        string valName = attributes[3].AttrInput;
        if (!IsNameSet(keyName)) keyName = "_";
        if (!IsNameSet(valName)) valName = "_";

        yield return sp + $"for {keyName}, {valName} in {iterator}({attributes[0].AttrInput}) do\n";

        foreach (var childLua in base.ToLua(spacing + 1))
            yield return childLua;

        yield return sp + "end\n";
    }

    public override IEnumerable<Tuple<int,TreeNode>> GetLines() {
        yield return new Tuple<int, TreeNode>(1, this);

        foreach(Tuple<int,TreeNode> t in GetChildLines())
            yield return t;

        yield return new Tuple<int, TreeNode>(1, this);
    }

    public override string ToString() {
        bool isArray = (attributes[2].AttrCap == "Index Name (optional)");
        string str = "iterate " + (isArray ? "array " : "") + attributes[0].AttrInput;
        string keyName = attributes[2].AttrInput;
        string valName = attributes[3].AttrInput;

        var parts = new List<string>(2);
        if (IsNameSet(keyName)) parts.Add($"{(isArray ? "index" : "key")} {keyName}");
        if (IsNameSet(valName)) parts.Add($"value {valName}");

        if (parts.Count > 0) return $"{str} with {string.Join(" & ", parts)}";
        else return str;
    }

    private bool IsNameSet(string name) {
        return name != "" && name != "_";
    }

    public override List<MessageBase> GetMessage() {
        string isArray = attributes[1].AttrInput;
        List<MessageBase> errors = [];

        if (isArray != "true" && isArray != "false")
            errors.Add(new CustomMessage("\"Is Array?\" must be \"true\" or \"false\".", 0, this));

        return errors;
    }

    public override object Clone() {
        var n = new IterateNode(parentWorkSpace);
        n.DeepCopyFrom(this);
        return n;
    }
}
