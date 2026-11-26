namespace LuaSTGEditorSharp.EditorData.Compile
{
    /// <summary>
    /// The <see cref="CompileProcess"/> of single luastg file (.lstges) with no parent project.
    /// </summary>
    internal class SingleFileProcess : CompileProcess {
        protected override bool writesRoot => true;
    }
}
