using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Harmony;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LobotomyUIRemake
{
    public class WorldScanDelayBehaviour : MonoBehaviour
    {
        private Scene _targetScene;
        private float _elapsed;
        private bool _scanned1s;
        private bool _scanned3s;

        public void Begin(Scene scene)
        {
            _targetScene = scene;
            _elapsed = 0f;
            _scanned1s = false;
            _scanned3s = false;
        }

        private void Update()
        {
            if (!_targetScene.IsValid())
            {
                Destroy(gameObject);
                return;
            }

            _elapsed += Time.unscaledDeltaTime;

            if (!_scanned1s && _elapsed >= 1.0f)
            {
                _scanned1s = true;
                WorldSpriteReplacer.ScanScene(_targetScene, "1s");
            }

            if (!_scanned3s && _elapsed >= 3.0f)
            {
                _scanned3s = true;
                WorldSpriteReplacer.ScanScene(_targetScene, "3s");
                Destroy(gameObject);
            }
        }
    }

    public static class WorldSpriteReplacer
    {
        private class WorldDumpEntry
        {
            public string Path;
            public string SpriteName;
            public int OrigW;
            public int OrigH;
            public float Ppu;
            public string SortingLayer;
            public int SortingOrder;
            public float WorldW;
            public float WorldH;
            public float Area;
        }

        private static readonly Dictionary<string, WorldDumpEntry> _dumpEntries =
            new Dictionary<string, WorldDumpEntry>(StringComparer.Ordinal);
        private static readonly HashSet<string> _loggedReplacements =
            new HashSet<string>(StringComparer.Ordinal);
        private static readonly HashSet<string> _loggedHiddenOverlays =
            new HashSet<string>(StringComparer.Ordinal);

        private static bool _enabled;
        private static ModConfig _config;
        private static string _dumpPath;
        private static int _totalReplacedCount;

        public static void Initialize(string modDir, ModConfig config, HarmonyInstance harmony)
        {
            _config = config ?? new ModConfig();
            _enabled = _config.EnableInGameVisual;
            _dumpEntries.Clear();
            _loggedReplacements.Clear();
            _loggedHiddenOverlays.Clear();
            _totalReplacedCount = 0;

            if (!_enabled)
            {
                ModLogger.Info("WorldSpriteReplacer 비활성화됨 (EnableInGameVisual=false).");
                return;
            }

            if (_config.DumpWorldSprites && !string.IsNullOrEmpty(modDir))
            {
                _dumpPath = Path.Combine(modDir, "dumped_world_sprites.txt");
            }
            else
            {
                _dumpPath = null;
            }

            ModLogger.Info(string.Format("WorldSpriteReplacer 초기화 완료 (DumpWorldSprites={0}).", _config.DumpWorldSprites));
        }

        public static void ProcessScene(Scene scene)
        {
            if (!_enabled || !scene.IsValid()) return;
            if (string.Equals(scene.name, "NewTitleScene", StringComparison.Ordinal)) return;

            try
            {
                ScanScene(scene, "0s");

                GameObject scannerObj = new GameObject("LobotomyUIRemake_WorldScanner");
                WorldScanDelayBehaviour delay = scannerObj.AddComponent<WorldScanDelayBehaviour>();
                delay.Begin(scene);
            }
            catch (Exception ex)
            {
                ModLogger.Error("WorldSpriteReplacer.ProcessScene 오류", ex);
            }
        }

        public static void ScanScene(Scene scene, string stageLabel)
        {
            try
            {
                if (!_enabled || !scene.IsValid()) return;

                int beforeReplaced = _totalReplacedCount;
                int beforeDumpCount = _dumpEntries.Count;

                SpriteRenderer[] renderers = Resources.FindObjectsOfTypeAll<SpriteRenderer>();
                for (int i = 0; i < renderers.Length; i++)
                {
                    SpriteRenderer sr = renderers[i];
                    if (sr == null || sr.gameObject == null) continue;
                    if (!sr.gameObject.scene.IsValid()) continue;

                    ProcessSpriteRenderer(sr);
                }

                int stageReplaced = _totalReplacedCount - beforeReplaced;
                if (stageReplaced > 0)
                {
                    ModLogger.Info(string.Format("인게임 씬 '{0}' ({1}) 스캔: {2}개 SpriteRenderer 교체 (누적 {3}개)",
                        scene.name, stageLabel, stageReplaced, _totalReplacedCount));
                }

                if (_config.DumpWorldSprites && !string.IsNullOrEmpty(_dumpPath) && _dumpEntries.Count > beforeDumpCount)
                {
                    WriteSortedDumpFile(scene.name);
                }

                Room3DReplacer.ScanScene(scene);
                Door3DReplacer.ScanScene(scene);
            }
            catch (Exception ex)
            {
                ModLogger.Error("WorldSpriteReplacer.ScanScene 오류", ex);
            }
        }

        private static void ProcessSpriteRenderer(SpriteRenderer sr)
        {
            try
            {
                Sprite orig = sr.sprite;
                if (orig == null) return;
                if (AssetLoader.IsCreatedSprite(orig)) return;

                if (_config != null && _config.DumpWorldSprites)
                {
                    RecordDumpEntry(sr, orig);
                }

                Texture2D customTex;
                if (!AssetLoader.TryGetWorldTexture(orig.name, out customTex))
                {
                    TryHideVanillaOverlay(sr, orig.name);
                    return;
                }

                float scale;
                Sprite replacement = AssetLoader.GetOrCreateScaledSprite(orig, customTex, out scale);
                if (replacement == null) return;

                sr.sprite = replacement;
                _totalReplacedCount++;

                if (_loggedReplacements.Add(orig.name))
                {
                    ModLogger.Info(string.Format(
                        "월드 스프라이트 교체됨: '{0}' -> {1}x{2} (scale={3:F2}x, PPU={4:F1}->{5:F1}, 누적 {6}건)",
                        orig.name, customTex.width, customTex.height, scale,
                        orig.pixelsPerUnit, replacement.pixelsPerUnit, _totalReplacedCount));
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error("SpriteRenderer 처리 중 오류", ex);
            }
        }

        private static void TryHideVanillaOverlay(SpriteRenderer sr, string spriteName)
        {
            if (_config == null || _config.HideWorldSpritePrefixes == null || _config.HideWorldSpritePrefixes.Count == 0)
            {
                return;
            }
            if (string.IsNullOrEmpty(spriteName)) return;

            string path = GetGameObjectPath(sr.transform);
            // 직원, 환상체, 방 외곽 테두리(Frame) 등은 절대 숨기지 않음
            if (path.IndexOf("CreatureLayer", StringComparison.OrdinalIgnoreCase) >= 0 ||
                path.IndexOf("Agent", StringComparison.OrdinalIgnoreCase) >= 0 ||
                path.IndexOf("Worker", StringComparison.OrdinalIgnoreCase) >= 0 ||
                path.IndexOf("/Frame", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return;
            }

            if (path.IndexOf("SefiraMapLayer", StringComparison.OrdinalIgnoreCase) < 0)
            {
                return;
            }

            for (int i = 0; i < _config.HideWorldSpritePrefixes.Count; i++)
            {
                string prefix = _config.HideWorldSpritePrefixes[i];
                if (string.IsNullOrEmpty(prefix)) continue;

                if (spriteName.IndexOf(prefix, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                // 말쿠트 메인실 전용 오버레이(영상/간판/문짝)는 Malkuth_Main.png가 실제로 로드된 경우에만 지휘팀 메인실에서 숨김
                if (prefix.IndexOf("말쿠트", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    prefix.IndexOf("Pre-comp 9", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    Texture2D malkuthTex;
                    if (!AssetLoader.TryGetWorldTexture("Malkuth_Main", out malkuthTex))
                    {
                        return;
                    }
                    if (path.IndexOf("Sefira_Malcute", StringComparison.OrdinalIgnoreCase) < 0 &&
                        path.IndexOf("PassageMalcuteRoom", StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        return;
                    }
                }

                if (sr.enabled)
                {
                    sr.enabled = false;
                    if (_loggedHiddenOverlays.Add(path))
                    {
                        ModLogger.Info(string.Format("바닐라 오버레이 숨김: '{0}' ({1})", spriteName, path));
                    }
                }
                return;
            }
        }

        private static void RecordDumpEntry(SpriteRenderer sr, Sprite orig)
        {
            string path = GetGameObjectPath(sr.transform);
            string key = string.Format("{0}|{1}", path, orig.name);
            if (_dumpEntries.ContainsKey(key)) return;

            float ppu = orig.pixelsPerUnit > 0f ? orig.pixelsPerUnit : 100f;
            int origW = Mathf.RoundToInt(orig.rect.width);
            int origH = Mathf.RoundToInt(orig.rect.height);

            Vector3 lossy = sr.transform.lossyScale;
            float worldW = (orig.rect.width / ppu) * Mathf.Abs(lossy.x);
            float worldH = (orig.rect.height / ppu) * Mathf.Abs(lossy.y);

            WorldDumpEntry entry = new WorldDumpEntry
            {
                Path = path,
                SpriteName = orig.name,
                OrigW = origW,
                OrigH = origH,
                Ppu = ppu,
                SortingLayer = sr.sortingLayerName,
                SortingOrder = sr.sortingOrder,
                WorldW = worldW,
                WorldH = worldH,
                Area = worldW * worldH
            };

            _dumpEntries[key] = entry;
        }

        private static void WriteSortedDumpFile(string sceneName)
        {
            try
            {
                List<WorldDumpEntry> list = new List<WorldDumpEntry>(_dumpEntries.Values);
                list.Sort(delegate(WorldDumpEntry a, WorldDumpEntry b)
                {
                    return b.Area.CompareTo(a.Area);
                });

                StringBuilder sb = new StringBuilder();
                sb.AppendFormat("# LobotomyUIRemake 인게임 SpriteRenderer 덤프 ({0}, 최근 씬={1}, 총 {2}개){3}",
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), sceneName, list.Count, Environment.NewLine);
                sb.AppendFormat("# 형식: [GameObject 경로] | sprite.name | 원본해상도 | PPU | SortingLayer(Order) | WorldSize (면적 내림차순){0}",
                    Environment.NewLine);

                for (int i = 0; i < list.Count; i++)
                {
                    WorldDumpEntry e = list[i];
                    sb.AppendFormat(
                        "[{0}] | {1} | {2}x{3} | PPU={4:F1} | {5}({6}) | WorldSize={7:F2}x{8:F2}{9}",
                        e.Path, e.SpriteName, e.OrigW, e.OrigH, e.Ppu, e.SortingLayer, e.SortingOrder,
                        e.WorldW, e.WorldH, Environment.NewLine);
                }

                File.WriteAllText(_dumpPath, sb.ToString(), new UTF8Encoding(false));
            }
            catch (Exception ex)
            {
                ModLogger.Error("dumped_world_sprites.txt 기록 중 오류", ex);
            }
        }

        private static string GetGameObjectPath(Transform t)
        {
            if (t == null) return string.Empty;

            StringBuilder sb = new StringBuilder(t.name);
            Transform current = t.parent;
            while (current != null)
            {
                sb.Insert(0, current.name + "/");
                current = current.parent;
            }
            return sb.ToString();
        }
    }
}
