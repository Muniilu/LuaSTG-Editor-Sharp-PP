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
    /// The <see cref="CompileProcess"/> of single luastg file (.lstges) with no parent project.
    /// </summary>
    internal class SingleFileProcess : CompileProcess
    {
        /// <summary>
        /// Execute the <see cref="CompileProcess"/>.
        /// </summary>
        /// <param name="SCDebug">Whether SCDebug is switched on.</param>
        /// <param name="StageDebug">Whether Stage Debug is switched on.</param>
        /// <param name="appSettings">App that contains settings</param>
        public override void ExecuteProcess(bool SCDebug, bool StageDebug, IAppSettings appSettings)
        {
            GenerateCode(SCDebug, StageDebug);
            WriteRoot();

            // Gather the resources we need to pack
            Dictionary<string, string> resNeedToPack = [];

            if (appSettings.SaveResMeta)
                GatherResAndSaveMeta(resNeedToPack);
            else
                DeleteProjMeta();

            PackFileUsingInfo(appSettings, resNeedToPack, true);
        }

    }
}
