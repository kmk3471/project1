using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace LobotomyUIRemake
{
    public class ModConfig
    {
        public bool DumpSpriteNames { get; set; }
        public bool ExportReferenceSprites { get; set; }
        public HashSet<string> ExportSpriteNames { get; private set; }

        public ModConfig()
        {
            DumpSpriteNames = false;
            ExportReferenceSprites = false;
            ExportSpriteNames = new HashSet<string>(StringComparer.Ordinal);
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
                    else if (string.Equals(key, "ExportReferenceSprites", StringComparison.OrdinalIgnoreCase))
                    {
                        bool parsed;
                        if (bool.TryParse(val, out parsed))
                        {
                            config.ExportReferenceSprites = parsed;
                        }
                    }
                    else if (string.Equals(key, "ExportSpriteNames", StringComparison.OrdinalIgnoreCase))
                    {
                        config.ExportSpriteNames.Clear();
                        if (!string.IsNullOrEmpty(val))
                        {
                            string[] items = val.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                            for (int j = 0; j < items.Length; j++)
                            {
                                string item = items[j].Trim();
                                if (!string.IsNullOrEmpty(item))
                                {
                                    config.ExportSpriteNames.Add(item);
                                }
                            }
                        }
                    }
                }

                ModLogger.Info(string.Format(
                    "설정 로드 완료: DumpSpriteNames={0}, ExportReferenceSprites={1}, ExportSpriteNames={2}개",
                    config.DumpSpriteNames, config.ExportReferenceSprites, config.ExportSpriteNames.Count));
            }
            catch (Exception ex)
            {
                ModLogger.Error("config.txt 로드 중 오류 발생", ex);
            }

            return config;
        }
    }
}
