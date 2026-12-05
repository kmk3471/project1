using System;
using System.IO;
using System.Reflection;
using Harmony;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LobotomyUIRemake
{
    public class Harmony_Patch
    {
        public Harmony_Patch()
        {
            string modDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            ModLogger.Init(modDir);

            try
            {
                ModLogger.Info("모드 초기화 시작: " + modDir);

                ModConfig config = ModConfig.Load(modDir);
                UIReplacer.Initialize(modDir, config);

                SceneManager.sceneLoaded += OnSceneLoaded;

                HarmonyInstance harmony = HarmonyInstance.Create("com.user.lobotomyuiremake");

                MethodInfo onEnableMethod = typeof(MaskableGraphic).GetMethod(
                    "OnEnable",
                    BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                PatchPostfix(harmony, onEnableMethod, "OnMaskableGraphicEnablePostfix", "MaskableGraphic.OnEnable");

                PropertyInfo spriteProp = typeof(Image).GetProperty(
                    "sprite",
                    BindingFlags.Instance | BindingFlags.Public);
                MethodInfo setSpriteMethod = spriteProp != null ? spriteProp.GetSetMethod() : null;
                PatchPostfix(harmony, setSpriteMethod, "OnImageSetSpritePostfix", "Image.set_sprite");

                // 이미 로드된 현재 씬도 한 번 스캔
                UIReplacer.ProcessScene(SceneManager.GetActiveScene());
                ModLogger.Info("LobotomyUIRemake 초기화 성공!");
            }
            catch (Exception ex)
            {
                ModLogger.Error("Harmony_Patch 초기화 중 치명적 오류 발생", ex);
            }
        }

        private static void PatchPostfix(HarmonyInstance harmony, MethodBase target, string postfixName, string label)
        {
            if (target == null)
            {
                ModLogger.Warn(label + " 메서드를 찾지 못했습니다.");
                return;
            }

            MethodInfo postfix = typeof(Harmony_Patch).GetMethod(
                postfixName,
                BindingFlags.Static | BindingFlags.Public);

            harmony.Patch(target, null, new HarmonyMethod(postfix), null);
            ModLogger.Info("Harmony 패치 등록 완료: " + label);
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            UIReplacer.ProcessScene(scene);
        }

        public static void OnMaskableGraphicEnablePostfix(MaskableGraphic __instance)
        {
            try
            {
                Image img = __instance as Image;
                if (img != null)
                {
                    UIReplacer.ProcessImage(img);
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
                    UIReplacer.ProcessImage(__instance);
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error("OnImageSetSpritePostfix 오류", ex);
            }
        }
    }
}
