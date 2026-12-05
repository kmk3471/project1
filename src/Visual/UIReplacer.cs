using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using Harmony;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LobotomyUIRemake
{
    public static class UIReplacer
    {
        private static readonly HashSet<string> _dumpedKeys = new HashSet<string>(StringComparer.Ordinal);
        private static readonly HashSet<string> _loggedReplacements = new HashSet<string>(StringComparer.Ordinal);
        private static readonly HashSet<string> _exportedNames = new HashSet<string>(StringComparer.Ordinal);

        private static ModConfig _config;
        private static string _dumpPath;
        private static string _exportDir;
        private static bool _isSettingSprite;
        private static int _totalReplacedCount;

        public static void Initialize(string modDir, ModConfig config, HarmonyInstance harmony)
        {
            _config = config ?? new ModConfig();
            _dumpedKeys.Clear();
            _loggedReplacements.Clear();
            _exportedNames.Clear();
            _totalReplacedCount = 0;

            if (_config.DumpSpriteNames)
            {
                InitDumpFile(modDir);
            }

            if (_config.ExportReferenceSprites && _config.ExportSpriteNames.Count > 0)
            {
                InitExportDir(modDir);
            }

            RegisterHarmonyPatches(harmony);
        }

        private static void RegisterHarmonyPatches(HarmonyInstance harmony)
        {
            if (harmony == null) return;

            MethodInfo onEnableMethod = typeof(MaskableGraphic).GetMethod(
                "OnEnable",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            PatchPostfix(harmony, onEnableMethod, "OnMaskableGraphicEnablePostfix", "MaskableGraphic.OnEnable");

            PropertyInfo spriteProp = typeof(Image).GetProperty(
                "sprite",
                BindingFlags.Instance | BindingFlags.Public);
            MethodInfo setSpriteMethod = spriteProp != null ? spriteProp.GetSetMethod() : null;
            PatchPostfix(harmony, setSpriteMethod, "OnImageSetSpritePostfix", "Image.set_sprite");
        }

        private static void PatchPostfix(HarmonyInstance harmony, MethodBase target, string postfixName, string label)
        {
            if (target == null)
            {
                ModLogger.Warn(label + " 메서드를 찾지 못했습니다.");
                return;
            }

            MethodInfo postfix = typeof(UIReplacer).GetMethod(
                postfixName,
                BindingFlags.Static | BindingFlags.Public);

            harmony.Patch(target, null, new HarmonyMethod(postfix), null);
            ModLogger.Info("Harmony 패치 등록 완료: " + label);
        }

        public static void OnMaskableGraphicEnablePostfix(MaskableGraphic __instance)
        {
            try
            {
                Image img = __instance as Image;
                if (img != null)
                {
                    ProcessImage(img);
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error("OnMaskableGraphicEnablePostfix 오류", ex);
            }
        }

        public static void OnImageSetSpritePostfix(Image __instance)
        {
            try
            {
                if (__instance != null)
                {
                    ProcessImage(__instance);
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error("OnImageSetSpritePostfix 오류", ex);
            }
        }

        private static void InitDumpFile(string modDir)
        {
            try
            {
                _dumpPath = Path.Combine(modDir, "dumped_sprites.txt");
                string header = string.Format(
                    "# LobotomyUIRemake 스프라이트 덤프 ({0}){1}" +
                    "# 형식: [씬 이름] GameObject 경로 | sprite.name = \"이름\" | size = 가로x세로 | border = (L, B, R, T){1}" +
                    "# CustomUI 폴더에 \"이름.png\" 파일을 넣으면 자동으로 교체됩니다.{1}",
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    Environment.NewLine);
                File.WriteAllText(_dumpPath, header, new UTF8Encoding(false));
                ModLogger.Info("스프라이트 덤프 파일 초기화 완료: " + _dumpPath);
            }
            catch (Exception ex)
            {
                ModLogger.Error("dumped_sprites.txt 초기화 실패", ex);
                _dumpPath = null;
            }
        }

        private static void InitExportDir(string modDir)
        {
            try
            {
                _exportDir = Path.Combine(modDir, "_ReferenceOriginals");
                if (!Directory.Exists(_exportDir))
                {
                    Directory.CreateDirectory(_exportDir);
                }
                ModLogger.Info("원본 밑그림 추출 폴더 준비 완료: " + _exportDir);
            }
            catch (Exception ex)
            {
                ModLogger.Error("_ReferenceOriginals 폴더 생성 실패", ex);
                _exportDir = null;
            }
        }

        public static void ProcessScene(Scene scene)
        {
            try
            {
                if (!scene.IsValid()) return;

                int beforeCount = _totalReplacedCount;
                Image[] images = Resources.FindObjectsOfTypeAll<Image>();
                for (int i = 0; i < images.Length; i++)
                {
                    Image img = images[i];
                    if (img == null || img.gameObject == null) continue;
                    if (!img.gameObject.scene.IsValid()) continue;

                    ProcessImage(img);
                }

                int sceneReplaced = _totalReplacedCount - beforeCount;
                if (sceneReplaced > 0)
                {
                    ModLogger.Info(string.Format("씬 '{0}' 스캔 완료: {1}개 UI 이미지 교체 (누적 {2}개)",
                        scene.name, sceneReplaced, _totalReplacedCount));
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error("씬 UI 스캔 중 오류 발생", ex);
            }
        }

        public static void ProcessImage(Image img)
        {
            if (_isSettingSprite || img == null) return;

            try
            {
                Sprite orig = img.sprite;
                if (orig == null) return;
                if (AssetLoader.IsCreatedSprite(orig)) return;

                if (_config != null && _config.DumpSpriteNames && !string.IsNullOrEmpty(_dumpPath))
                {
                    DumpSpriteInfo(img, orig);
                }

                if (_config != null &&
                    _config.ExportReferenceSprites &&
                    !string.IsNullOrEmpty(_exportDir) &&
                    _config.ExportSpriteNames.Contains(orig.name))
                {
                    TryExportReferenceSprite(orig);
                }

                Texture2D customTex;
                if (!AssetLoader.TryGetTexture(orig.name, out customTex))
                {
                    return;
                }

                float scale;
                Sprite replacement = AssetLoader.GetOrCreateScaledSprite(orig, customTex, out scale);
                if (replacement == null) return;

                _isSettingSprite = true;
                try
                {
                    img.sprite = replacement;
                    if (img.overrideSprite != null && !AssetLoader.IsCreatedSprite(img.overrideSprite))
                    {
                        img.overrideSprite = replacement;
                    }
                    img.SetAllDirty();
                    _totalReplacedCount++;

                    if (_loggedReplacements.Add(orig.name))
                    {
                        ModLogger.Info(string.Format(
                            "UI 이미지 교체됨: '{0}' -> {1}x{2} (scale={3:F2}x, active={4}, 누적 {5}건)",
                            orig.name, customTex.width, customTex.height, scale, img.gameObject.activeInHierarchy, _totalReplacedCount));
                    }
                }
                finally
                {
                    _isSettingSprite = false;
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error("UI Image 처리 중 오류", ex);
            }
        }

        private static void TryExportReferenceSprite(Sprite orig)
        {
            if (orig == null || string.IsNullOrEmpty(orig.name)) return;
            if (_exportedNames.Contains(orig.name)) return;

            string outPath = Path.Combine(_exportDir, orig.name + ".png");
            if (File.Exists(outPath))
            {
                _exportedNames.Add(orig.name);
                return;
            }

            Texture2D srcTex = orig.texture;
            if (srcTex == null)
            {
                _exportedNames.Add(orig.name);
                ModLogger.Warn("원본 텍스처가 null이어서 추출할 수 없습니다: " + orig.name);
                return;
            }

            Rect texRect = orig.textureRect;
            int rx = Mathf.Clamp(Mathf.RoundToInt(texRect.x), 0, srcTex.width);
            int ry = Mathf.Clamp(Mathf.RoundToInt(texRect.y), 0, srcTex.height);
            int rw = Mathf.Clamp(Mathf.RoundToInt(texRect.width), 0, srcTex.width - rx);
            int rh = Mathf.Clamp(Mathf.RoundToInt(texRect.height), 0, srcTex.height - ry);

            if (rw <= 0 || rh <= 0)
            {
                _exportedNames.Add(orig.name);
                ModLogger.Warn(string.Format("원본 sprite.textureRect 크기가 0입니다: {0}", orig.name));
                return;
            }

            RenderTexture rt = null;
            RenderTexture prevActive = RenderTexture.active;
            Texture2D outTex = null;

            try
            {
                rt = RenderTexture.GetTemporary(srcTex.width, srcTex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
                Graphics.Blit(srcTex, rt);
                RenderTexture.active = rt;

                int readY = Mathf.Clamp(srcTex.height - ry - rh, 0, srcTex.height - rh);

                outTex = new Texture2D(rw, rh, TextureFormat.RGBA32, false);
                outTex.ReadPixels(new Rect(rx, readY, rw, rh), 0, 0);
                outTex.Apply();

                byte[] pngBytes = ImageConversion.EncodeToPNG(outTex);
                if (pngBytes == null || pngBytes.Length == 0)
                {
                    ModLogger.Warn("PNG 인코딩 실패: " + orig.name);
                    return;
                }

                File.WriteAllBytes(outPath, pngBytes);
                _exportedNames.Add(orig.name);
                ModLogger.Info(string.Format("원본 밑그림 추출 완료: {0}.png ({1}x{2})", orig.name, rw, rh));
            }
            catch (Exception ex)
            {
                _exportedNames.Add(orig.name);
                ModLogger.Error("원본 밑그림 추출 실패: " + orig.name, ex);
            }
            finally
            {
                RenderTexture.active = prevActive;
                if (rt != null) RenderTexture.ReleaseTemporary(rt);
                if (outTex != null) UnityEngine.Object.Destroy(outTex);
            }
        }

        private static void DumpSpriteInfo(Image img, Sprite orig)
        {
            try
            {
                string sceneName = img.gameObject.scene.IsValid() ? img.gameObject.scene.name : "DontDestroyOnLoad";
                string path = GetGameObjectPath(img.transform);
                string key = string.Format("{0}|{1}|{2}", sceneName, path, orig.name);

                if (!_dumpedKeys.Add(key)) return;

                int w = Mathf.RoundToInt(orig.rect.width);
                int h = Mathf.RoundToInt(orig.rect.height);
                Vector4 b = orig.border;

                string line = string.Format(
                    "[{0}] {1} | sprite.name = \"{2}\" | size = {3}x{4} | border = ({5}, {6}, {7}, {8}){9}",
                    sceneName, path, orig.name, w, h, b.x, b.y, b.z, b.w, Environment.NewLine);

                File.AppendAllText(_dumpPath, line, new UTF8Encoding(false));
            }
            catch
            {
                // 덤프 기록 실패 시 게임 동작 보호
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
