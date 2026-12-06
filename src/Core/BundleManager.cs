using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace LobotomyUIRemake
{
    public static class BundleManager
    {
        private static readonly Dictionary<string, AssetBundle> _bundles =
            new Dictionary<string, AssetBundle>(StringComparer.OrdinalIgnoreCase);

        private static readonly Dictionary<string, GameObject> _prefabs =
            new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);

        private static readonly HashSet<string> _loggedMissing =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private static string _bundlesDir;

        public static void Initialize(string modDir)
        {
            _bundles.Clear();
            _prefabs.Clear();
            _loggedMissing.Clear();

            if (!string.IsNullOrEmpty(modDir))
            {
                _bundlesDir = Path.Combine(Path.Combine(modDir, "CustomWorld"), "Bundles");
            }
            else
            {
                _bundlesDir = null;
            }
        }

        public static GameObject LoadPrefab(string bundleName, string prefabName)
        {
            if (string.IsNullOrEmpty(bundleName) || string.IsNullOrEmpty(prefabName)) return null;

            string cacheKey = string.Format("{0}::{1}", bundleName, prefabName);
            GameObject cached;
            if (_prefabs.TryGetValue(cacheKey, out cached) && cached != null)
            {
                return cached;
            }

            if (string.IsNullOrEmpty(_bundlesDir)) return null;

            try
            {
                AssetBundle bundle;
                if (!_bundles.TryGetValue(bundleName, out bundle) || bundle == null)
                {
                    string bundlePath = Path.Combine(_bundlesDir, bundleName);
                    if (!File.Exists(bundlePath))
                    {
                        if (_loggedMissing.Add(bundleName))
                        {
                            ModLogger.Info(string.Format("AssetBundle 없음 (생략): {0}", bundlePath));
                        }
                        return null;
                    }

                    bundle = AssetBundle.LoadFromFile(bundlePath);
                    if (bundle == null)
                    {
                        ModLogger.Warn("AssetBundle 로드 실패: " + bundlePath);
                        return null;
                    }
                    _bundles[bundleName] = bundle;
                }

                GameObject prefab = bundle.LoadAsset<GameObject>(prefabName);
                if (prefab == null)
                {
                    ModLogger.Warn(string.Format("번들 '{0}'에서 프리팹 '{1}'을(를) 찾지 못했습니다.", bundleName, prefabName));
                    return null;
                }

                _prefabs[cacheKey] = prefab;
                ModLogger.Info(string.Format("3D 프리팹 로드 완료: {0}/{1}", bundleName, prefabName));
                return prefab;
            }
            catch (Exception ex)
            {
                ModLogger.Error(string.Format("BundleManager.LoadPrefab 오류 ({0}/{1})", bundleName, prefabName), ex);
                return null;
            }
        }
    }
}
