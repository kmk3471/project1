using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace LobotomyUIRemake
{
    public static class AssetLoader
    {
        private static readonly Dictionary<string, Texture2D> _customUiTextures =
            new Dictionary<string, Texture2D>(StringComparer.Ordinal);

        private static readonly Dictionary<string, Texture2D> _customWorldTextures =
            new Dictionary<string, Texture2D>(StringComparer.Ordinal);

        private static readonly Dictionary<string, Sprite> _spriteCache =
            new Dictionary<string, Sprite>(StringComparer.Ordinal);

        private static readonly HashSet<int> _createdSpriteIds = new HashSet<int>();

        public static void Initialize(string modDir)
        {
            _customUiTextures.Clear();
            _customWorldTextures.Clear();
            _spriteCache.Clear();
            _createdSpriteIds.Clear();

            LoadFolderPngs(Path.Combine(modDir, "CustomUI"), _customUiTextures, "CustomUI");
            LoadFolderPngs(Path.Combine(modDir, "CustomWorld"), _customWorldTextures, "CustomWorld");
        }

        private static void LoadFolderPngs(string folderPath, Dictionary<string, Texture2D> targetDict, string label)
        {
            try
            {
                if (!Directory.Exists(folderPath))
                {
                    Directory.CreateDirectory(folderPath);
                    ModLogger.Info(string.Format("{0} 폴더가 없어 새로 생성했습니다: {1}", label, folderPath));
                    return;
                }

                string[] files = Directory.GetFiles(folderPath, "*.png", SearchOption.AllDirectories);
                ModLogger.Info(string.Format("{0} 폴더에서 PNG 파일 {1}개 발견.", label, files.Length));

                for (int i = 0; i < files.Length; i++)
                {
                    LoadSinglePng(files[i], targetDict);
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error(label + " 폴더 스캔 중 오류", ex);
            }
        }

        private static void LoadSinglePng(string filePath, Dictionary<string, Texture2D> targetDict)
        {
            try
            {
                string spriteName = Path.GetFileNameWithoutExtension(filePath);
                if (string.IsNullOrEmpty(spriteName)) return;

                if (targetDict.ContainsKey(spriteName))
                {
                    ModLogger.Warn(string.Format("중복된 PNG 이름 무시됨: {0} ({1})", spriteName, filePath));
                    return;
                }

                byte[] bytes = File.ReadAllBytes(filePath);
                if (bytes == null || bytes.Length == 0)
                {
                    ModLogger.Warn("빈 PNG 파일입니다: " + filePath);
                    return;
                }

                Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                bool loaded = ImageConversion.LoadImage(tex, bytes, false);
                if (!loaded || tex.width <= 0 || tex.height <= 0)
                {
                    UnityEngine.Object.Destroy(tex);
                    ModLogger.Warn(string.Format("PNG 디코딩 실패 (loaded={0}, size={1}x{2}): {3}",
                        loaded, tex.width, tex.height, filePath));
                    return;
                }

                tex.name = spriteName;
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                UnityEngine.Object.DontDestroyOnLoad(tex);

                targetDict[spriteName] = tex;
                ModLogger.Info(string.Format("PNG 로드 성공: {0}.png ({1}x{2}, format={3})",
                    spriteName, tex.width, tex.height, tex.format));
            }
            catch (Exception ex)
            {
                ModLogger.Error("PNG 파일 로드 중 오류: " + filePath, ex);
            }
        }

        public static bool TryGetTexture(string spriteName, out Texture2D tex)
        {
            if (string.IsNullOrEmpty(spriteName))
            {
                tex = null;
                return false;
            }
            return _customUiTextures.TryGetValue(spriteName, out tex) && tex != null;
        }

        public static bool TryGetWorldTexture(string spriteName, out Texture2D tex)
        {
            if (string.IsNullOrEmpty(spriteName))
            {
                tex = null;
                return false;
            }
            return _customWorldTextures.TryGetValue(spriteName, out tex) && tex != null;
        }

        public static bool IsCreatedSprite(Sprite sprite)
        {
            return sprite != null && _createdSpriteIds.Contains(sprite.GetInstanceID());
        }

        public static Sprite CreateSimpleSprite(Texture2D tex, string spriteName)
        {
            if (tex == null) return null;

            Sprite sp = Sprite.Create(
                tex,
                new Rect(0f, 0f, tex.width, tex.height),
                new Vector2(0.5f, 0.5f),
                100f);

            if (sp != null)
            {
                sp.name = spriteName;
                _createdSpriteIds.Add(sp.GetInstanceID());
            }
            return sp;
        }

        public static Sprite GetOrCreateScaledSprite(Sprite orig, Texture2D customTex, out float avgScale)
        {
            Rect origRect = orig.rect;
            float scaleX = origRect.width > 0f ? (float)customTex.width / origRect.width : 1f;
            float scaleY = origRect.height > 0f ? (float)customTex.height / origRect.height : 1f;
            avgScale = (scaleX + scaleY) * 0.5f;

            float basePpu = orig.pixelsPerUnit > 0f ? orig.pixelsPerUnit : 100f;
            Vector2 normPivot = new Vector2(0.5f, 0.5f);
            if (origRect.width > 0f && origRect.height > 0f)
            {
                normPivot = new Vector2(orig.pivot.x / origRect.width, orig.pivot.y / origRect.height);
            }

            string cacheKey = string.Format("{0}_{1:F2}_{2:F3}_{3:F3}_{4}",
                orig.name, basePpu, normPivot.x, normPivot.y, customTex.name);
            Sprite cached;
            if (_spriteCache.TryGetValue(cacheKey, out cached) && cached != null)
            {
                return cached;
            }

            Vector4 origBorder = orig.border;
            Vector4 scaledBorder = new Vector4(
                origBorder.x * scaleX,
                origBorder.y * scaleY,
                origBorder.z * scaleX,
                origBorder.w * scaleY);
            Vector4 border = ClampBorder(scaledBorder, customTex.width, customTex.height);
            float scaledPpu = basePpu * avgScale;

            Sprite created = Sprite.Create(
                customTex,
                new Rect(0f, 0f, customTex.width, customTex.height),
                normPivot,
                scaledPpu,
                0,
                SpriteMeshType.FullRect,
                border);

            if (created == null || created.rect.width <= 0f || created.rect.height <= 0f)
            {
                ModLogger.Warn(string.Format("Sprite.Create 실패 또는 크기 이상: {0}", customTex.name));
                return null;
            }

            created.name = orig.name;
            UnityEngine.Object.DontDestroyOnLoad(created);

            _createdSpriteIds.Add(created.GetInstanceID());
            _spriteCache[cacheKey] = created;
            return created;
        }

        private static Vector4 ClampBorder(Vector4 border, int texWidth, int texHeight)
        {
            float left = Mathf.Clamp(border.x, 0f, texWidth);
            float bottom = Mathf.Clamp(border.y, 0f, texHeight);
            float right = Mathf.Clamp(border.z, 0f, Mathf.Max(0f, texWidth - left));
            float top = Mathf.Clamp(border.w, 0f, Mathf.Max(0f, texHeight - bottom));
            return new Vector4(left, bottom, right, top);
        }
    }
}
