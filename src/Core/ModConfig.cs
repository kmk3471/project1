using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace LobotomyUIRemake
{
    public class ModConfig
    {
        public bool EnableTitleRemake { get; set; }
        public bool EnableInGameVisual { get; set; }
        public bool EnableRoom3D { get; set; }
        public bool EnableDoor3D { get; set; }
        public bool EnableOptimization { get; set; }
        public bool EnableAbnormalities { get; set; }

        public bool OptSkipDuplicateText { get; set; }
        public bool OptUnloadUnusedOnScene { get; set; }
        public bool OptCullOffscreen3DRooms { get; set; }

        public bool DumpSpriteNames { get; set; }
        public bool DumpWorldSprites { get; set; }
        public List<string> HideWorldSpritePrefixes { get; private set; }
        public bool ExportReferenceSprites { get; set; }
        public HashSet<string> ExportSpriteNames { get; private set; }

        public float TitleTextOffsetX { get; set; }
        public float TitleTextOffsetY { get; set; }
        public float TitleTextScale { get; set; }
        public float LogoGroupOffsetY { get; set; }
        public float MenuGroupOffsetY { get; set; }

        public ModConfig()
        {
            EnableTitleRemake = true;
            EnableInGameVisual = true;
            EnableRoom3D = true;
            EnableDoor3D = false;
            EnableOptimization = true;
            EnableAbnormalities = false;

            OptSkipDuplicateText = true;
            OptUnloadUnusedOnScene = true;
            OptCullOffscreen3DRooms = true;

            DumpSpriteNames = false;
            DumpWorldSprites = false;
            HideWorldSpritePrefixes = new List<string>();
            ExportReferenceSprites = false;
            ExportSpriteNames = new HashSet<string>(StringComparer.Ordinal);

            TitleTextOffsetX = -50f;
            TitleTextOffsetY = 15f;
            TitleTextScale = 1.0f;
            LogoGroupOffsetY = 65f;
            MenuGroupOffsetY = 55f;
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
                    ApplyEntry(config, key, val);
                }

                ModLogger.Info(string.Format(
                    "설정 로드 완료: Title={0}, InGame={1}, Room3D={2}, Door3D={3}, Opt={4}(Text={5},Unload={6},Cull={7}), Abno={8}, DumpUI={9}, DumpWorld={10}",
                    config.EnableTitleRemake, config.EnableInGameVisual, config.EnableRoom3D, config.EnableDoor3D,
                    config.EnableOptimization, config.OptSkipDuplicateText, config.OptUnloadUnusedOnScene, config.OptCullOffscreen3DRooms,
                    config.EnableAbnormalities, config.DumpSpriteNames, config.DumpWorldSprites));
            }
            catch (Exception ex)
            {
                ModLogger.Error("config.txt 로드 중 오류 발생", ex);
            }

            return config;
        }

        private static void ApplyEntry(ModConfig config, string key, string val)
        {
            if (IsKey(key, "EnableTitleRemake")) config.EnableTitleRemake = ParseBool(val, config.EnableTitleRemake);
            else if (IsKey(key, "EnableInGameVisual")) config.EnableInGameVisual = ParseBool(val, config.EnableInGameVisual);
            else if (IsKey(key, "EnableRoom3D")) config.EnableRoom3D = ParseBool(val, config.EnableRoom3D);
            else if (IsKey(key, "EnableDoor3D")) config.EnableDoor3D = ParseBool(val, config.EnableDoor3D);
            else if (IsKey(key, "EnableOptimization")) config.EnableOptimization = ParseBool(val, config.EnableOptimization);
            else if (IsKey(key, "EnableAbnormalities")) config.EnableAbnormalities = ParseBool(val, config.EnableAbnormalities);
            else if (IsKey(key, "OptSkipDuplicateText")) config.OptSkipDuplicateText = ParseBool(val, config.OptSkipDuplicateText);
            else if (IsKey(key, "OptUnloadUnusedOnScene")) config.OptUnloadUnusedOnScene = ParseBool(val, config.OptUnloadUnusedOnScene);
            else if (IsKey(key, "OptCullOffscreen3DRooms")) config.OptCullOffscreen3DRooms = ParseBool(val, config.OptCullOffscreen3DRooms);
            else if (IsKey(key, "DumpSpriteNames")) config.DumpSpriteNames = ParseBool(val, config.DumpSpriteNames);
            else if (IsKey(key, "DumpWorldSprites")) config.DumpWorldSprites = ParseBool(val, config.DumpWorldSprites);
            else if (IsKey(key, "ExportReferenceSprites")) config.ExportReferenceSprites = ParseBool(val, config.ExportReferenceSprites);
            else if (IsKey(key, "HideWorldSpritePrefixes")) ParseCsvInto(val, config.HideWorldSpritePrefixes);
            else if (IsKey(key, "ExportSpriteNames")) ParseCsvInto(val, config.ExportSpriteNames);
            else if (IsKey(key, "TitleTextOffsetX")) config.TitleTextOffsetX = ParseFloat(val, config.TitleTextOffsetX);
            else if (IsKey(key, "TitleTextOffsetY")) config.TitleTextOffsetY = ParseFloat(val, config.TitleTextOffsetY);
            else if (IsKey(key, "TitleTextScale"))
            {
                float parsed = ParseFloat(val, config.TitleTextScale);
                if (parsed > 0.05f) config.TitleTextScale = parsed;
            }
            else if (IsKey(key, "LogoGroupOffsetY")) config.LogoGroupOffsetY = ParseFloat(val, config.LogoGroupOffsetY);
            else if (IsKey(key, "MenuGroupOffsetY")) config.MenuGroupOffsetY = ParseFloat(val, config.MenuGroupOffsetY);
        }

        private static bool IsKey(string key, string expected)
        {
            return string.Equals(key, expected, StringComparison.OrdinalIgnoreCase);
        }

        private static bool ParseBool(string val, bool fallback)
        {
            bool parsed;
            return bool.TryParse(val, out parsed) ? parsed : fallback;
        }

        private static float ParseFloat(string val, float fallback)
        {
            float parsed;
            return float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed) ? parsed : fallback;
        }

        private static void ParseCsvInto(string val, ICollection<string> target)
        {
            target.Clear();
            if (string.IsNullOrEmpty(val)) return;

            string[] items = val.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < items.Length; i++)
            {
                string item = items[i].Trim();
                if (!string.IsNullOrEmpty(item))
                {
                    target.Add(item);
                }
            }
        }
    }
}
