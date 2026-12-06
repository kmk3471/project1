using System;
using System.IO;
using System.Reflection;
using Harmony;
using UnityEngine.SceneManagement;

namespace LobotomyUIRemake
{
    public class Harmony_Patch
    {
        public static ModConfig Config { get; private set; }
        public static string ModDir { get; private set; }

        public Harmony_Patch()
        {
            ModDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            ModLogger.Init(ModDir);

            try
            {
                ModLogger.Info("모드 초기화 시작: " + ModDir);

                Config = ModConfig.Load(ModDir);
                AssetLoader.Initialize(ModDir);

                HarmonyInstance harmony = HarmonyInstance.Create("com.user.lobotomyuiremake");

                UIReplacer.Initialize(ModDir, Config, harmony);
                WorldSpriteReplacer.Initialize(ModDir, Config, harmony);
                Room3DReplacer.Initialize(ModDir, Config);
                Door3DReplacer.Initialize(ModDir, Config, harmony);
                OptimizeModule.Initialize(Config, harmony);
                AbnormalityModule.Initialize(Config, harmony);

                SceneManager.sceneLoaded += OnSceneLoaded;

                ProcessSceneModules(SceneManager.GetActiveScene());
                ModLogger.Info("LobotomyUIRemake 초기화 성공!");
            }
            catch (Exception ex)
            {
                ModLogger.Error("Harmony_Patch 초기화 중 치명적 오류 발생", ex);
            }
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ProcessSceneModules(scene);
        }

        private static void ProcessSceneModules(Scene scene)
        {
            if (!scene.IsValid()) return;

            if (Config != null && Config.EnableTitleRemake &&
                string.Equals(scene.name, "NewTitleScene", StringComparison.Ordinal))
            {
                TitleRemake.Apply(scene);
            }

            UIReplacer.ProcessScene(scene);
            WorldSpriteReplacer.ProcessScene(scene);
        }
    }
}
