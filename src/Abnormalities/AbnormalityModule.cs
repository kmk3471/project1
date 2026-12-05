using Harmony;

namespace LobotomyUIRemake
{
    public static class AbnormalityModule
    {
        public static void Initialize(ModConfig config, HarmonyInstance harmony)
        {
            if (config == null || !config.EnableAbnormalities)
            {
                ModLogger.Info("AbnormalityModule 비활성화됨 (EnableAbnormalities=false).");
                return;
            }

            ModLogger.Info("AbnormalityModule 초기화 완료 (향후 신규 환상체/E.G.O 확장 지점).");
        }
    }
}
