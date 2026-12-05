using System;
using System.IO;
using System.Text;

namespace LobotomyUIRemake
{
    public class ModConfig
    {
        public bool DumpSpriteNames { get; set; }

        public ModConfig()
        {
            DumpSpriteNames = false;
        }

        public static ModConfig Load(string modDir)
        {
            ModConfig config = new ModConfig();
            string configPath = Path.Combine(modDir, "config.txt");

            try
            {
                if (!File.Exists(configPath))
                {
                    ModLogger.Warn("config.txt를 찾을 수 없어 기본 설정을 사용합니다: " + configPath);
                    return config;
                }

                string[] lines = File.ReadAllLines(configPath, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string raw = lines[i].Trim();
                    if (string.IsNullOrEmpty(raw) || raw.StartsWith("#") || raw.StartsWith("//"))
                    {
                        continue;
                    }

                    int eqIndex = raw.IndexOf('=');
                    if (eqIndex <= 0) continue;

                    string key = raw.Substring(0, eqIndex).Trim();
                    string val = raw.Substring(eqIndex + 1).Trim();

                    if (string.Equals(key, "DumpSpriteNames", StringComparison.OrdinalIgnoreCase))
                    {
                        bool parsed;
                        if (bool.TryParse(val, out parsed))
                        {
                            config.DumpSpriteNames = parsed;
                        }
                    }
                }

                ModLogger.Info(string.Format("설정 로드 완료: DumpSpriteNames={0}", config.DumpSpriteNames));
            }
            catch (Exception ex)
            {
                ModLogger.Error("config.txt 로드 중 오류 발생", ex);
            }

            return config;
        }
    }
}
