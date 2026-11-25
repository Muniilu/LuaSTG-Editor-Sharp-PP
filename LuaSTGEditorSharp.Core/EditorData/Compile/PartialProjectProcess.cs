using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Windows;
using LuaSTGEditorSharp.EditorData.Document;
using LuaSTGEditorSharp.EditorData.Compile;
using LuaSTGEditorSharp.EditorData.Exception;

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

        /// <summary>
        /// Execute the <see cref="CompileProcess"/>.
        /// </summary>
        /// <param name="SCDebug">Whether SCDebug is switched on.</param>
        /// <param name="StageDebug">Whether Stage Debug is switched on.</param>
        /// <param name="appSettings">App that contains settings</param>
        public override void ExecuteProcess(bool SCDebug, bool StageDebug, IAppSettings appSettings)
        {
            GenerateCode(SCDebug, StageDebug);

            // Gather the resources we need to pack
            Dictionary<string, string> resNeedToPack = [];

            if (appSettings.SaveResMeta)
                GatherResAndSaveMeta(resNeedToPack);
            else
                DeleteProjMeta();

            PackFileUsingInfo(appSettings, resNeedToPack, false, true);
        }
    }
}
