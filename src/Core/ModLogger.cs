using System;
using System.IO;
using System.Text;

namespace LobotomyUIRemake
{
    public static class ModLogger
    {
        private static readonly object _lock = new object();
        private static string _logPath;

        public static void Init(string modDir)
        {
            try
            {
                _logPath = Path.Combine(modDir, "mod_log.txt");
                string header = string.Format("[{0}] === LobotomyUIRemake 로그 시작 ===",
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                File.WriteAllText(_logPath, header + Environment.NewLine, new UTF8Encoding(false));
            }
            catch
            {
                // 로그 초기화 실패 시에도 게임 실행에 영향이 없도록 무시
            }
        }

        public static void Info(string message)
        {
            WriteLine("INFO", message);
        }

        public static void Warn(string message)
        {
            WriteLine("WARN", message);
        }

        public static void Error(string message, Exception ex)
        {
            if (ex != null)
            {
                WriteLine("ERROR", string.Format("{0} | {1}: {2}\n{3}",
                    message, ex.GetType().Name, ex.Message, ex.StackTrace));
            }
            else
            {
                WriteLine("ERROR", message);
            }
        }

        private static void WriteLine(string level, string message)
        {
            if (string.IsNullOrEmpty(_logPath)) return;
            try
            {
                lock (_lock)
                {
                    string line = string.Format("[{0}] [{1}] {2}{3}",
                        DateTime.Now.ToString("HH:mm:ss"), level, message, Environment.NewLine);
                    File.AppendAllText(_logPath, line, new UTF8Encoding(false));
                }
            }
            catch
            {
                // 파일 쓰기 실패 시 게임 크래시 방지
            }
        }
    }
}
