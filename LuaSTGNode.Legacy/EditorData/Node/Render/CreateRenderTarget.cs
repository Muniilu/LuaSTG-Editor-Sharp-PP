using LuaSTGEditorSharp.EditorData.Node.NodeAttributes;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;

namespace LuaSTGEditorSharp.EditorData.Node.Render
{
    [Serializable, NodeIcon("CreateRenderTarget.png")]
    [CreateInvoke(0), RCInvoke(0)]
    [IgnoreMismatchCheck]
    public class CreateRenderTarget : TreeNode
    {
        [JsonConstructor]
        public CreateRenderTarget() : base() { }

        public CreateRenderTarget(DocumentData workSpaceData) : this(workSpaceData, "\"\"") { }

        public CreateRenderTarget(DocumentData workSpaceData, string name, string withOutSprite = "false") : base(workSpaceData)
        {
            Name = name;
            WithOutSprite = withOutSprite;
        }

        [JsonIgnore, NodeAttribute("\"\"")]
        public string Name
        {
            get => DoubleCheckAttr(0).attrInput;
            set => DoubleCheckAttr(0).attrInput = value;
        }

        [JsonIgnore, NodeAttribute("true")]
        public string WithOutSprite {
            get => DoubleCheckAttr(1, "bool", "Output sprite").attrInput;
            set => DoubleCheckAttr(1, "bool", "Output sprite").attrInput = value;
        }

        public override string ToString()
        {
            return $"Create render target {NonMacrolize(0)}{(NonMacrolize(1) == "true" ? " with output sprite" : "")}";
        }

        public override IEnumerable<string> ToLua(int spacing)
        {
            string sp = Indent(spacing);
            string rtName = Macrolize(0);

            yield return sp + $"CreateRenderTarget({rtName})\n";

            if (Macrolize(1) == "true")
                yield return sp + $"LoadImage({rtName}..\"_OUT\", {rtName}, 0, 0, GetTextureSize({rtName}))\n";
        }

        public override object Clone()
        {
            var n = new CreateRenderTarget(parentWorkSpace);
            n.DeepCopyFrom(this);
            return n;
        }

        public override IEnumerable<Tuple<int, TreeNode>> GetLines()
        {
            yield return new Tuple<int, TreeNode>(1, this);
        }
    }
}
