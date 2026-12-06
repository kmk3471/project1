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
            EnableOptimization = false;
            EnableAbnormalities = false;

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

                    if (string.Equals(key, "EnableTitleRemake", StringComparison.OrdinalIgnoreCase))
                    {
                        bool parsed;
                        if (bool.TryParse(val, out parsed)) config.EnableTitleRemake = parsed;
                    }
                    else if (string.Equals(key, "EnableInGameVisual", StringComparison.OrdinalIgnoreCase))
                    {
                        bool parsed;
                        if (bool.TryParse(val, out parsed)) config.EnableInGameVisual = parsed;
                    }
                    else if (string.Equals(key, "EnableRoom3D", StringComparison.OrdinalIgnoreCase))
                    {
                        bool parsed;
                        if (bool.TryParse(val, out parsed)) config.EnableRoom3D = parsed;
                    }
                    else if (string.Equals(key, "EnableDoor3D", StringComparison.OrdinalIgnoreCase))
                    {
                        bool parsed;
                        if (bool.TryParse(val, out parsed)) config.EnableDoor3D = parsed;
                    }
                    else if (string.Equals(key, "EnableOptimization", StringComparison.OrdinalIgnoreCase))
                    {
                        bool parsed;
                        if (bool.TryParse(val, out parsed)) config.EnableOptimization = parsed;
                    }
                    else if (string.Equals(key, "EnableAbnormalities", StringComparison.OrdinalIgnoreCase))
                    {
                        bool parsed;
                        if (bool.TryParse(val, out parsed)) config.EnableAbnormalities = parsed;
                    }
                    else if (string.Equals(key, "DumpSpriteNames", StringComparison.OrdinalIgnoreCase))
                    {
                        bool parsed;
                        if (bool.TryParse(val, out parsed)) config.DumpSpriteNames = parsed;
                    }
                    else if (string.Equals(key, "DumpWorldSprites", StringComparison.OrdinalIgnoreCase))
                    {
                        bool parsed;
                        if (bool.TryParse(val, out parsed)) config.DumpWorldSprites = parsed;
                    }
                    else if (string.Equals(key, "HideWorldSpritePrefixes", StringComparison.OrdinalIgnoreCase))
                    {
                        config.HideWorldSpritePrefixes.Clear();
                        if (!string.IsNullOrEmpty(val))
                        {
                            string[] items = val.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                            for (int j = 0; j < items.Length; j++)
                            {
                                string item = items[j].Trim();
                                if (!string.IsNullOrEmpty(item)) config.HideWorldSpritePrefixes.Add(item);
                            }
                        }
                    }
                    else if (string.Equals(key, "ExportReferenceSprites", StringComparison.OrdinalIgnoreCase))
                    {
                        bool parsed;
                        if (bool.TryParse(val, out parsed)) config.ExportReferenceSprites = parsed;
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
                                if (!string.IsNullOrEmpty(item)) config.ExportSpriteNames.Add(item);
                            }
                        }
                    }
                    else if (string.Equals(key, "TitleTextOffsetX", StringComparison.OrdinalIgnoreCase))
                    {
                        float parsed;
                        if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed))
                            config.TitleTextOffsetX = parsed;
                    }
                    else if (string.Equals(key, "TitleTextOffsetY", StringComparison.OrdinalIgnoreCase))
                    {
                        float parsed;
                        if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed))
                            config.TitleTextOffsetY = parsed;
                    }
                    else if (string.Equals(key, "TitleTextScale", StringComparison.OrdinalIgnoreCase))
                    {
                        float parsed;
                        if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed) && parsed > 0.05f)
                            config.TitleTextScale = parsed;
                    }
                    else if (string.Equals(key, "LogoGroupOffsetY", StringComparison.OrdinalIgnoreCase))
                    {
                        float parsed;
                        if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed))
                            config.LogoGroupOffsetY = parsed;
                    }
                    else if (string.Equals(key, "MenuGroupOffsetY", StringComparison.OrdinalIgnoreCase))
                    {
                        float parsed;
                        if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed))
                            config.MenuGroupOffsetY = parsed;
                    }
                }

                ModLogger.Info(string.Format(
                    "설정 로드 완료: Title={0}, InGame={1}, Opt={2}, Abno={3}, DumpUI={4}, DumpWorld={5}, Export={6}({7}개), TitleOffset=({8},{9},{10}), GroupY=({11},{12})",
                    config.EnableTitleRemake, config.EnableInGameVisual, config.EnableOptimization, config.EnableAbnormalities,
                    config.DumpSpriteNames, config.DumpWorldSprites, config.ExportReferenceSprites, config.ExportSpriteNames.Count,
                    config.TitleTextOffsetX, config.TitleTextOffsetY, config.TitleTextScale,
                    config.LogoGroupOffsetY, config.MenuGroupOffsetY));
            }
            catch (Exception ex)
            {
                ModLogger.Error("config.txt 로드 중 오류 발생", ex);
            }

            return config;
        }
    }
}
