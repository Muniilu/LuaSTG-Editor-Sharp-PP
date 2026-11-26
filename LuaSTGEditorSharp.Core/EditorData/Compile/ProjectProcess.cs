using System.Collections.Generic;

namespace LuaSTGEditorSharp.EditorData.Compile
{
    /// <summary>
    /// The <see cref="CompileProcess"/> of luastg project file (.lstgproj).
    /// </summary>
    internal class ProjectProcess : CompileProcess
    {
        /// <summary>
        /// The child <see cref="PartialProjectProcess"/> of the process need to do.
        /// </summary>
        internal readonly List<PartialProjectProcess> fileProcess = [];
        protected override bool writesRoot => true;

        /// <summary>
        /// Execute the <see cref="CompileProcess"/>.
        /// </summary>
        /// <param name="SCDebug">Whether SCDebug is switched on.</param>
        /// <param name="StageDebug">Whether Stage Debug is switched on.</param>
        public override void ExecuteProcess(bool SCDebug, bool StageDebug, IAppSettings appSettings) {
            base.ExecuteProcess(SCDebug, StageDebug, appSettings);

            foreach (PartialProjectProcess process in fileProcess) {
                process.ProgressChanged += ProgressChangedEventHandler;
                process.ExecuteProcess(SCDebug, StageDebug, appSettings);
            }
        }
    }
}
