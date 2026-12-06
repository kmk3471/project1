using System;
using System.Reflection;
using Harmony;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LobotomyUIRemake
{
    public static class OptimizeModule
    {
        private static ModConfig _config;
        private static bool _enabled;
        private static bool _bootSceneSkipped;

        public static void Initialize(ModConfig config, HarmonyInstance harmony)
        {
            _config = config ?? new ModConfig();
            _enabled = _config.EnableOptimization;
            _bootSceneSkipped = false;

            if (!_enabled)
            {
                ModLogger.Info("OptimizeModule 비활성화됨 (EnableOptimization=false).");
                return;
            }

            try
            {
                if (_config.OptSkipDuplicateText && harmony != null)
                {
                    PatchTextSetText(harmony);
                }

                ModLogger.Info(string.Format(
                    "OptimizeModule 초기화 완료 (SkipDuplicateText={0}, UnloadUnusedOnScene={1}, CullOffscreen3D={2})",
                    _config.OptSkipDuplicateText, _config.OptUnloadUnusedOnScene, _config.OptCullOffscreen3DRooms));
            }
            catch (Exception ex)
            {
                ModLogger.Error("OptimizeModule 초기화 중 오류", ex);
            }
        }

        private static void PatchTextSetText(HarmonyInstance harmony)
        {
            PropertyInfo textProp = typeof(Text).GetProperty("text", BindingFlags.Instance | BindingFlags.Public);
            MethodInfo setTextMethod = textProp != null ? textProp.GetSetMethod() : null;
            if (setTextMethod == null)
            {
                ModLogger.Warn("UnityEngine.UI.Text.set_text 메서드를 찾지 못했습니다.");
                return;
            }

            MethodInfo prefix = typeof(OptimizeModule).GetMethod(
                "OnTextSetPrefix",
                BindingFlags.Static | BindingFlags.Public);

            harmony.Patch(setTextMethod, new HarmonyMethod(prefix), null, null);
            ModLogger.Info("최적화 패치 등록 완료: UI.Text.set_text (중복 리빌드 차단)");
        }

        public static bool OnTextSetPrefix(Text __instance, string value)
        {
            if (__instance == null) return true;
            if (string.Equals(__instance.text, value, StringComparison.Ordinal))
            {
                return false;
            }
            return true;
        }

        public static void OnSceneLoaded(Scene scene)
        {
            if (!_enabled || !_config.OptUnloadUnusedOnScene || !scene.IsValid()) return;

            try
            {
                if (!_bootSceneSkipped)
                {
                    _bootSceneSkipped = true;
                    return;
                }

                Resources.UnloadUnusedAssets();
                ModLogger.Info(string.Format("씬 전환 메모리 정리 실행: UnloadUnusedAssets (scene={0})", scene.name));
            }
            catch (Exception ex)
            {
                ModLogger.Error("OptimizeModule.OnSceneLoaded 오류", ex);
            }
        }
    }
}
