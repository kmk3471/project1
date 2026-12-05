using Harmony;

namespace LobotomyUIRemake
{
    public static class OptimizeModule
    {
        public static void Initialize(ModConfig config, HarmonyInstance harmony)
        {
            if (config == null || !config.EnableOptimization)
            {
                ModLogger.Info("OptimizeModule 비활성화됨 (EnableOptimization=false).");
                return;
            }

            ModLogger.Info("OptimizeModule 초기화 완료 (향후 최적화 패치 연결 지점).");
        }
    }
}
