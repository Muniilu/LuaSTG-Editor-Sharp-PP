using LuaSTGEditorSharp.EditorData.Document;

namespace LuaSTGEditorSharp.EditorData.Compile
{
    /// <summary>
    /// The <see cref="CompileProcess"/> of part of a luastg project.
    /// </summary>
    internal class PartialProjectProcess :  CompileProcess
    {
        /// <summary>
        /// The reference of parent <see cref="ProjectProcess"/> of parent <see cref="ProjectData"/>.
        /// </summary>
        internal ProjectProcess parentProcess;
        protected override bool writesRoot => false;
    }
}
