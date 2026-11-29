using Serilog;
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;

namespace LuaSTGEditorSharp.Execution
{
    public delegate void Logger(string s);

    public abstract class LSTGExecution
    {

        private static ILogger Logger = EditorLogging.ForContext("LSTGExecution");
        protected Process LSTGInstance { get; set; }

        protected string Parameter { get; set; }

        protected bool UseShellExecute { get; set; }

        protected bool CreateNoWindow { get; set; }

        protected bool RedirectStandardError { get; set; }

        protected bool RedirectStandardOutput { get; set; }

        protected virtual string WorkingDirectory { get => Path.GetDirectoryName((Application.Current as IAppSettings)?.LuaSTGExecutablePath); }

        protected virtual string LuaSTGPath { get => (Application.Current as IAppSettings)?.LuaSTGExecutablePath; }

        protected abstract string LogFileName { get; }

        public abstract void BeforeRun(ExecutionConfig config);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);
        private bool RestartExit = false;

        public virtual void Run(Logger logger, Action scrollToEnd)
        {
            if (LSTGInstance == null || LSTGInstance.HasExited)
            {
                LSTGInstance = new Process {
                    StartInfo = new ProcessStartInfo(LuaSTGPath, Parameter) {
                        UseShellExecute = UseShellExecute,
                        CreateNoWindow = CreateNoWindow,
                        WorkingDirectory = WorkingDirectory,
                        RedirectStandardError = RedirectStandardError,
                        RedirectStandardOutput = RedirectStandardOutput
                    },
                    EnableRaisingEvents = true
                };
                LSTGInstance.Start();
                DebugView debugView = new(logger, LSTGInstance.Id);
#if !DEBUG
                if((Application.Current as IAppDebugSettings).DynamicDebugReporting) debugView.Start();
#endif

                Logger.Information($"Launching LuaSTG...");
                logger("\nLaunching LuaSTG...\n\n");
                scrollToEnd();

                LSTGInstance.Exited += (s, e) => {
                    StringBuilder sb = new();
                    try
                    {
                        if (RestartExit) {
                            RestartExit = false;
                            Run(logger, scrollToEnd);
                            return;
                        }

                        using FileStream fs = new(Path.GetFullPath(Path.Combine(
                            Path.GetDirectoryName(LuaSTGPath), LogFileName)), FileMode.Open);
                        using StreamReader sr = new(fs);
                        int i = 0;
                        while (!sr.EndOfStream && i < 8192)
                        {
                            sb.Append(sr.ReadLine());
                            sb.Append("\n");
                            i++;
                        }
                    }
                    catch (Exception exc)
                    {
                        Logger.Error($"LuaSTG instance had an error. Reason:\n{exc}");
                        MessageBox.Show(exc.ToString());
                    }
                    finally
                    {
#if !DEBUG
                        if ((Application.Current as IAppDebugSettings).DynamicDebugReporting) debugView.Dispose();
#endif
                    }

                    sb.Append("\nExited with code " + LSTGInstance.ExitCode + ".\n\n");
                    logger(sb.ToString());
                    scrollToEnd();
                };
            }
            else
            {
                DoubleRunBehavior dbr = (Application.Current as IAppSettings).DoubleRunBehavior;

                switch (dbr) {
                    case DoubleRunBehavior.FocusGame:
                        logger("\nLuaSTG already running; window put in focus.\n");
                        SetForegroundWindow(LSTGInstance.MainWindowHandle);
                        break;

                    case DoubleRunBehavior.RestartGame:
                        logger("\nLuaSTG already running; restarting game.");
                        RestartExit = true;

                        if (!LSTGInstance.CloseMainWindow())
                            LSTGInstance.Kill();
                        break;

                    default:
                    case DoubleRunBehavior.ShowWarning:
                        logger("\nLuaSTG already running; no action taken.\n\n"
                            + "Note: You may want to set Settings -> Compiler -> \"Run behavior if LuaSTG already running\".\n"
                            + " - If your project supports hot-reloading & MD5 checking is enabled, \"Focus game\" is recommended.\n"
                            + " - Otherwise, \"Restart game\" is recommended.\n");

                        Logger.Warning("LuaSTG is already running, aborting LuaSTGExecution process.");
                        MessageBox.Show("LuaSTG is already running, please exit first.", "LuaSTG Editor Sharp X", MessageBoxButton.OK, MessageBoxImage.Error);
                        break;
                }

                scrollToEnd();
            }
        }
    }
}
