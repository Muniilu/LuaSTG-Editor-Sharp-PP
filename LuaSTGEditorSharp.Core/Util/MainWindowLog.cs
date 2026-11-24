using System;
using System.Windows.Threading;

namespace LuaSTGEditorSharp.Util {
    public static class MainWindowLog {
        private static Dispatcher dispatcher;
        private static IMainWindow mainWindow;

        public static void Initialize(IMainWindow window, Dispatcher dispatch) {
            dispatcher = dispatch;
            mainWindow = window;
        }

        public static void Log(string message) {
            dispatcher.BeginInvoke(new Action(() => {
                mainWindow.Log(message);
            }));
        }
    }
}
