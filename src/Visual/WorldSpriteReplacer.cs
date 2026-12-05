using Harmony;
using UnityEngine.SceneManagement;

namespace LobotomyUIRemake
{
    public static class WorldSpriteReplacer
    {
        private static bool _enabled;

        public static void Initialize(ModConfig config, HarmonyInstance harmony)
        {
            _enabled = config != null && config.EnableInGameVisual;
            if (!_enabled)
            {
                ModLogger.Info("WorldSpriteReplacer 비활성화됨 (EnableInGameVisual=false).");
                return;
            }

            ModLogger.Info("WorldSpriteReplacer 준비 완료 (인게임 SpriteRenderer 확장 대기).");
        }

        public static void ProcessScene(Scene scene)
        {
            if (!_enabled || !scene.IsValid()) return;
            // 향후 인게임 SpriteRenderer 자동 교체 로직 연결 지점
        }
    }
}
