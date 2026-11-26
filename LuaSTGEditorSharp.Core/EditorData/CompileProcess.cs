using LuaSTGEditorSharp.EditorData.Compile;
using LuaSTGEditorSharp.EditorData.Exception;
using LuaSTGEditorSharp.Zip;
using Serilog;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.AccessControl;
using System.Text;
using System.Windows;

namespace LuaSTGEditorSharp.EditorData
{
    /// <summary>
    /// Base class for all type of compile process.
    /// </summary>
    public abstract class CompileProcess
    {
        public static ILogger Logger = EditorLogging.ForContext("CompileProcess");

        /// <summary>
        /// The source <see cref="DocumentData"/> of the process.
        /// </summary>
        public DocumentData source;

        /// <summary>
        /// The dictionary of archive path to resources path.
        /// </summary>
        public Dictionary<string, string> resourceFilePath = new Dictionary<string, string>();

        /// <summary>
        /// The macro definitions.
        /// </summary>
        public List<DefineMarcoSettings> marcoDefinition = new List<DefineMarcoSettings>();

        /// <summary>
        /// The namespace for given objects.
        /// </summary>
        public string NameSpace = "editor";

        /// <summary>
        /// The base directory of archive.
        /// </summary>
        public string archiveSpace = "";

        /// <summary>
        /// Current temporary path for script coding cache.
        /// </summary>
        public string currentTempPath;
        /// <summary>
        /// Current temporary path for _editor_output.lua.
        /// </summary>
        public string projLuaPath;
        /// <summary>
        /// Current temporary path for root.lua.
        /// </summary>
        public string rootLuaPath;
        /// <summary>
        /// Current temporary path for pack batch.
        /// </summary>
        public string rootZipPackPath;

        /// <summary>
        /// Current path of luastg file.
        /// </summary>
        public string projPath;
        /// <summary>
        /// Current path of meta of resource of luastg file.
        /// </summary>
        public string projMetaPath;

        /// <summary>
        /// Code for root.lua.
        /// </summary>
        public string rootCode;

        /// <summary>
        /// Path for 7z executable.
        /// </summary>
        public string zipExePath;
        /// <summary>
        /// Path for LuaSTG executable.
        /// </summary>
        public string luaSTGExePath;

        /// <summary>
        /// Name of the target mod.
        /// </summary>
        public string projName;

        /// <summary>
        /// Path for LuaSTG root.
        /// </summary>
        public string luaSTGFolder;
        /// <summary>
        /// Path for target mod folder.
        /// </summary>
        public string targetZipPath;
        /// <summary>
        /// Store the method when progress changed.
        /// </summary>
        public ProgressChangedEventHandler ProgressChangedEventHandler { get; private set; }
        /// <summary>
        /// Event on progress changed.
        /// </summary>
        private event ProgressChangedEventHandler ProgressChanged_Private;
        /// <summary>
        /// Public setter of both event and method on progress changed.
        /// </summary>
        public event ProgressChangedEventHandler ProgressChanged
        {
            add
            {
                ProgressChanged_Private += value;
                ProgressChangedEventHandler = new ProgressChangedEventHandler(value);
            }
            remove
            {
                ProgressChanged_Private -= value;
                ProgressChangedEventHandler = null;
            }
        }

        /// <summary>
        /// This method get the MD5 Hash from a given file.
        /// </summary>
        /// <param name="filePath">The target path.</param>
        /// <returns>MD5 Hash.</returns>
        public static string GetMD5HashFromFile(string filePath)
        {
            FileStream file = null;
            try
            {
                file = new FileStream(filePath, FileMode.Open, FileAccess.Read);
                var md5 = new System.Security.Cryptography.MD5CryptoServiceProvider();
                var bytes = md5.ComputeHash(file);
                file.Close();
                var sb = new StringBuilder();
                for (int i = 0; i < bytes.Length; i++)
                {
                    sb.Append(bytes[i].ToString("x2"));
                }
                return sb.ToString();
            }
            catch (System.Exception e)
            {
                Logger.Error($"Couldn't get MD5 hash. Reason:\n{e}");
                MessageBox.Show(e.ToString());
                return "";
            }
            finally
            {
                file?.Close();
            }
        }

        /// <summary>
        /// Whether the process is meant to write root.lua.
        /// </summary>
        protected abstract bool writesRoot { get; }

        /// <summary>
        /// Execute the <see cref="CompileProcess"/>.
        /// </summary>
        /// <param name="SCDebug">Whether SCDebug is switched on.</param>
        /// <param name="StageDebug">Whether Stage Debug is switched on.</param>
        /// <param name="appSettings">App that contains settings</param>
        public virtual void ExecuteProcess(bool SCDebug, bool StageDebug, IAppSettings appSettings) {
            // Gather the resources we need to pack
            Dictionary<string, string> resNeedToPack = [];

            if (appSettings.SaveResMeta)
                GatherResAndSaveMeta(resNeedToPack);
            else if (File.Exists(projMetaPath))
                File.Delete(projMetaPath);

            // Generate Lua file if new or doc changed
            if (!appSettings.SaveResMeta || resNeedToPack.ContainsKey("doc_marker")) {
                ReportToDebugLog($"Generating code for {source.DocName}...");
                GenerateCode(SCDebug, StageDebug);

            } else {
                ReportToDebugLog($"{source.DocName} was not changed; skipping.");
            }

            if (writesRoot) {
                WriteRoot();
                PackFileUsingInfo(appSettings, resNeedToPack, true);
            } else {
                PackFileUsingInfo(appSettings, resNeedToPack, false, true);
            }
        }

        private void ReportToDebugLog(string s) {
            ProgressChanged_Private.Invoke(this, new ProgressChangedEventArgs(0, "-> " + s));
            Logger.Information(s);
        }

        /// <summary>
        /// Save code based on debug mode.
        /// </summary>
        /// <param name="SCDebug">Whether SCDebug is switched on.</param>
        /// <param name="StageDebug">Whether Stage Debug is switched on.</param>
        protected void GenerateCode(bool SCDebug, bool StageDebug)
        {
            if (SCDebug)
            {
                Logger.Information("Saving SCDebug Code.");
                source.SaveSCDebugCode(projLuaPath);
            }
            else if (StageDebug)
            {
                Logger.Information("Saving Stage Debug Code.");
                source.SaveStageDebugCode(projLuaPath);
            }
            else
            {
                Logger.Information("Saving normal lua Code.");
                source.SaveCode(projLuaPath);
            }
        }

        /// <summary>
        /// Write root code.
        /// </summary>
        protected void WriteRoot()
        {
            try
            {
                if (File.Exists(rootLuaPath) && File.ReadAllText(rootLuaPath, Encoding.UTF8) == rootCode)
                    return;

                ReportToDebugLog("Writing root.lua...");
                using FileStream s = new(rootLuaPath, FileMode.Create, FileAccess.Write);
                using StreamWriter sw = new(s, Encoding.UTF8);
                sw.Write(rootCode);
            }
            catch (System.Exception ex)
            {
                Logger.Error($"Failed to write root file. Reason:\n{ex}");
                MessageBox.Show(ex.ToString());
            }
        }

        /// <summary>
        /// Get resources needed to pack and save the meta (MD5) file.
        /// </summary>
        /// <param name="resNeedToPack">The output list of resources needed to pack.</param>
        protected void GatherResAndSaveMeta(Dictionary<string, string> resNeedToPack) {
            try {
                Dictionary<string, string> resPathToMD5 = [];

                // gather MD5s from meta file
                if (File.Exists(projMetaPath)) {
                    using StreamReader srMeta = new(projMetaPath);

                    while (!srMeta.EndOfStream) {
                        string[] parts = srMeta.ReadLine().Split('|');
                        string sArchive = string.Join("", parts.Skip(2));

                        if (!resPathToMD5.ContainsKey(sArchive))
                            resPathToMD5.Add(sArchive, parts[0]);
                    }
                }

                // update meta file from resourceFilePath & add new/changed files to resNeedToPack
                using StreamWriter swMeta = new(projMetaPath, false);

                void ProcessResource(string key, string fullPath) {
                    string md5 = GetMD5HashFromFile(fullPath);
                    swMeta.WriteLine($"{md5}|{fullPath}|{key}");

                    if (!resPathToMD5.TryGetValue(key, out string storedMD5) || storedMD5 != md5)
                        resNeedToPack.Add(key, fullPath);
                }

                ProcessResource("doc_marker", source.DocPath);
                foreach (KeyValuePair<string, string> resPath in resourceFilePath)
                    if (ToFullPath(resPath.Value) is string resFullPath)
                        ProcessResource(resPath.Key, resFullPath);

            } catch (System.Exception e) {
                Logger.Error($"Failed to gather RES META. Reason:\n{e}");
                MessageBox.Show(e.ToString());
            }
        }

        private string ToFullPath(string resourcePath) {
            if (string.IsNullOrEmpty(resourcePath)) return null;

            if (RelativePathConverter.IsRelativePath(resourcePath).Value) {
                if (string.IsNullOrEmpty(projPath))
                    throw new InvalidRelativeResPathException(resourcePath);

                return Path.GetFullPath(Path.Combine(projPath, resourcePath));
            }

            return resourcePath;
        }

        /// <summary>
        /// Generate pack batch and execute it by given information.
        /// </summary>
        /// <param name="currentApp">The current <see cref="App"/>.</param>
        /// <param name="resNeedToPack">The output list of resources need to pack.</param>
        /// <param name="resPathToMD5">The dictionary of resource archivePath -> (directoryPath, MD5 Hash)
        /// of the resource.</param>
        /// <param name="includeRoot">Whether regenerates root.lua.</param>
        /// <param name="preserveZip">Whether zip file must be preserved.</param>
        protected void PackFileUsingInfo(IAppSettings currentApp, Dictionary<string, string> resNeedToPack,
          bool includeRoot, bool preserveZip = false) {
            Dictionary<string, string> entry2File = [];

            try {
                if (includeRoot)
                    entry2File.Add(Path.GetFileName(rootLuaPath), rootLuaPath);

                if (!currentApp.SaveResMeta || resNeedToPack.Remove("doc_marker"))
                    entry2File.Add(Path.GetFileName(projLuaPath), projLuaPath);

                if (currentApp.PackProj && !string.IsNullOrEmpty(source.DocPath))
                    entry2File.Add(source.RawDocName, source.DocPath);

                if (currentApp.SaveResMeta)
                    foreach (KeyValuePair<string, string> resPath in resNeedToPack)
                        entry2File.Add(resPath.Key, resPath.Value);
                else
                    foreach (KeyValuePair<string, string> resPath in resourceFilePath)
                        if (ToFullPath(resPath.Value) is string resFullPath)
                            entry2File.Add(resPath.Key, resFullPath);

                int entryCount = entry2File.Count;
                float currentCount = 0;

                ZipCompressor compressor;
                if (currentApp.UseFolderPacking) compressor = new PlainCopy(targetZipPath);
                else if (currentApp.BatchPacking) compressor = new ZipCompressorBatch(targetZipPath, zipExePath, rootZipPackPath);
                else compressor = new ZipCompressorInternal(targetZipPath);

                foreach (string s in compressor.PackByDictReporting(entry2File, !currentApp.SaveResMeta && !preserveZip)) {
                    ProgressChanged_Private?.Invoke(this, new ProgressChangedEventArgs(Convert.ToInt32(currentCount), s));
                    currentCount += 1.0f / entryCount;
                }

            } catch (System.Exception e) {
                Logger.Error($"Pack process failed. Reason:\n{e}");
                MessageBox.Show("Pack process failed.\n" + e.ToString());

            } finally {
                if (File.Exists(projLuaPath))
                    File.Delete(projLuaPath);
            }
        }

        /// <summary>
        /// Generate pack batch and execute it by given information.
        /// </summary>
        /// <param name="currentApp">The current <see cref="App"/>.</param>
        /// <param name="resNeedToPack">The output list of resources need to pack.</param>
        /// <param name="resPathToMD5">The dictionary of resource archivePath -> (directoryPath, MD5 Hash) 
        /// of the resource.</param>
        /// <param name="includeRoot">Whether regenerates root.lua.</param>
        protected void PackFileUsingInfo_old(IAppSettings currentApp, List<string> resNeedToPack
            , Dictionary<string, Tuple<string, string>> resPathToMD5, bool includeRoot)
        {
            //Pack File using info
            FileStream packBatS = null;
            StreamWriter packBat = null;
            try
            {
                packBatS = new FileStream(rootZipPackPath, FileMode.Create);
                packBat = new StreamWriter(packBatS, Encoding.Default);
                if (includeRoot)
                {
                    packBat.WriteLine(zipExePath + " u -tzip -mcu=on \"" + targetZipPath
                      + "\" \"" + rootLuaPath + "\" \"" + projLuaPath + "\"");
                }
                else
                {
                    packBat.WriteLine(zipExePath + " u -tzip -mcu=on \"" + targetZipPath
                      + "\" \"" + projLuaPath + "\"");
                }
                if (currentApp.SaveResMeta)
                {
                    foreach (string resPath in resNeedToPack)
                    {
                        packBat.WriteLine(zipExePath + " u -tzip -mcu=on \"" + targetZipPath + "\" \""
                            + resPath + "\"");
                    }
                    foreach (KeyValuePair<string, Tuple<string, string>> kvp in resPathToMD5)
                    {
                        packBat.WriteLine(zipExePath + " d -tzip -mcu=on \"" + targetZipPath + "\" \""
                            + kvp.Key + "\"");
                    }
                }
                else
                {
                    if (File.Exists(targetZipPath))
                        File.Delete(targetZipPath);

                    foreach (KeyValuePair<string, string> resPath in resourceFilePath)
                        if (ToFullPath(resPath.Value) is string resFullPath)
                            packBat.WriteLine($"{zipExePath} u -tzip -mcu=on \"{targetZipPath}\" \"{resFullPath}\"");
                }

                if (currentApp.PackProj)
                {
                    if (!string.IsNullOrEmpty(source.DocPath))
                    {
                        packBat.WriteLine(zipExePath + " u -tzip -mcu=on \"" + targetZipPath + "\" \""
                            + source.DocPath + "\"");
                    }
                }
                packBat.Close();
                Process pack = new()
                {
                    StartInfo = new ProcessStartInfo(rootZipPackPath)
                    {
                        UseShellExecute = true,
                        CreateNoWindow = false
                    }
                };
                pack.Start();
                pack.WaitForExit();
                //catch { }
            }
            catch (System.Exception e)
            {
                MessageBox.Show(e.ToString());
            }
            finally
            {
                packBat?.Close();
                packBatS?.Close();
                if (File.Exists(projLuaPath))
                    File.Delete(projLuaPath);
            }
        }

        protected void PackFileUsingInfo_old2(IAppSettings currentApp, List<string> resNeedToPack, Dictionary<string, string> resPathToMD5)
        {
            //Pack File using info
            FileStream packBatS = null;
            StreamWriter packBat = null;
            try
            {
                packBatS = new FileStream(rootZipPackPath, FileMode.Create);
                packBat = new StreamWriter(packBatS, Encoding.Default);
                bool isRenew = false;
                if (resPathToMD5.Count != 0 || !currentApp.SaveResMeta)
                {
                    isRenew = true;
                    if (File.Exists(targetZipPath)) File.Delete(targetZipPath);
                }
                packBat.WriteLine(zipExePath + " u -tzip -mcu=on \"" + targetZipPath
                    + "\" \"" + rootLuaPath + "\" \"" + projLuaPath + "\"");

                if (!isRenew)
                {
                    foreach (string resPath in resNeedToPack)
                    {
                        packBat.WriteLine(zipExePath + " u -tzip -mcu=on \"" + targetZipPath + "\" \""
                            + resPath + "\"");
                    }
                }
                else
                {
                    foreach (KeyValuePair<string, string> resPath in resourceFilePath)
                        if (ToFullPath(resPath.Value) is string resFullPath)
                            packBat.WriteLine($"{zipExePath} u -tzip -mcu=on \"{targetZipPath}\" \"{resFullPath}\"");
                }

                if (currentApp.PackProj)
                {
                    if (!string.IsNullOrEmpty(source.DocPath))
                    {
                        packBat.WriteLine(zipExePath + " u -tzip -mcu=on \"" + targetZipPath + "\" \""
                            + source.DocPath + "\"");
                    }
                }
                packBat.Close();
                Process pack = new Process
                {
                    StartInfo = new ProcessStartInfo(rootZipPackPath)
                    {
                        UseShellExecute = true,
                        CreateNoWindow = false
                    }
                };
                pack.Start();
                pack.WaitForExit();
                //catch { }
            }
            catch (System.Exception e)
            {
                MessageBox.Show(e.ToString());
            }
            finally
            {
                if (packBat != null) packBat.Close();
                if (packBatS != null) packBatS.Close();
                if (File.Exists(projLuaPath)) File.Delete(projLuaPath);
            }
        }

        /// <summary>
        /// Check the permission of operation at given folder.
        /// </summary>
        /// <param name="folder">The given path.</param>
        /// <returns>Whether it have operation permission</returns>
        public static bool HasOperationPermission(string folder)
        {
            var currentUserIdentity = Path.Combine(Environment.UserDomainName, Environment.UserName);

            DirectorySecurity fileAcl = Directory.GetAccessControl(folder);
            var userAccessRules = fileAcl.GetAccessRules(true, true, typeof(System.Security.Principal.NTAccount)).OfType<FileSystemAccessRule>().Where(i => i.IdentityReference.Value == currentUserIdentity).ToList();

            return userAccessRules.Any(i => i.AccessControlType == AccessControlType.Deny);
        }

        /// <summary>
        /// Check whether program can operate directly at given folder.
        /// </summary>
        /// <param name="folder">The given path.</param>
        /// <returns>Whether program can operate directly.</returns>
        public static bool CanOperate(string folder)
        {
            try
            {
                return HasOperationPermission(folder);
            }
            catch
            {
                return false;
            }
        }
    }
}
