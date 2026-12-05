using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LobotomyUIRemake
{
    public static class TitleRemake
    {
        private const string BgObjectName = "LobotomyUIRemake_TitleBackground";

        public static void Apply(Scene scene)
        {
            try
            {
                if (!scene.IsValid() || !string.Equals(scene.name, "NewTitleScene", StringComparison.Ordinal))
                {
                    return;
                }

                GameObject titleCanvasObj = GameObject.Find("TitleCanvas");
                if (titleCanvasObj == null)
                {
                    ModLogger.Warn("TitleCanvas를 찾지 못해 타이틀 리메이크를 적용할 수 없습니다.");
                    return;
                }

                Transform innerLayer = titleCanvasObj.transform.Find("InnerLayer");
                Transform bgParent = innerLayer != null ? innerLayer : titleCanvasObj.transform;

                Texture2D bgTex;
                if (bgParent.Find(BgObjectName) == null &&
                    AssetLoader.TryGetTexture("TitleBackground", out bgTex))
                {
                    GameObject bgObj = CreateImageBackgroundLayer(bgParent, bgTex);
                    TitleEffects.CreateAmbientGlowEffects(bgObj.transform);
                    TitleEffects.CreateGradientScrim(bgParent);
                    TitleEffects.CreateAmbientDustLayer(bgParent);
                    HideFlatBackgroundImages(titleCanvasObj.transform);

                    if (Camera.main != null)
                    {
                        Camera.main.backgroundColor = new Color(0.03f, 0.04f, 0.06f, 1f);
                    }
                }

                TitleButtonManager.Apply(titleCanvasObj.transform);
                ReplaceTitleLogoText(titleCanvasObj.transform);
                ApplyGroupOffsets(titleCanvasObj.transform);
                TintGadgetIcons(titleCanvasObj.transform);

                ModLogger.Info("NewTitleScene 3D 시설 리메이크 타이틀 적용 완료!");
            }
            catch (Exception ex)
            {
                ModLogger.Error("TitleRemake 적용 중 오류 발생", ex);
            }
        }

        private static GameObject CreateImageBackgroundLayer(Transform parentTransform, Texture2D bgTex)
        {
            GameObject bgObj = new GameObject(
                BgObjectName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(AspectRatioFitter),
                typeof(TitleParallaxBehaviour));

            bgObj.transform.SetParent(parentTransform, false);
            bgObj.transform.SetAsFirstSibling();

            RectTransform rect = bgObj.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = new Vector3(1.04f, 1.04f, 1f);

            Image img = bgObj.GetComponent<Image>();
            img.sprite = AssetLoader.CreateSimpleSprite(bgTex, "TitleBackground_Runtime");
            img.raycastTarget = false;

            AspectRatioFitter fitter = bgObj.GetComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = bgTex.height > 0 ? (float)bgTex.width / (float)bgTex.height : 16f / 9f;

            TitleParallaxBehaviour parallax = bgObj.GetComponent<TitleParallaxBehaviour>();
            parallax.MaxOffset = 18f;
            parallax.SmoothSpeed = 5f;

            ModLogger.Info(string.Format("커스텀 타이틀 배경 생성 완료: {0}x{1} (scale=1.04, parallax=±18px)",
                bgTex.width, bgTex.height));
            return bgObj;
        }

        private static void HideFlatBackgroundImages(Transform canvasTransform)
        {
            Transform maskArea = canvasTransform.Find("InnerLayer/EffectArea/MaskArea");
            int disabledCount = 0;

            if (maskArea != null)
            {
                Image[] bgImages = maskArea.GetComponentsInChildren<Image>(true);
                for (int i = 0; i < bgImages.Length; i++)
                {
                    Image img = bgImages[i];
                    if (img != null && img.enabled)
                    {
                        img.enabled = false;
                        disabledCount++;
                    }
                }
                ModLogger.Info(string.Format("MaskArea 평면 배경 Image 비활성화 완료: {0}개 (GameObject 활성 유지)", disabledCount));
            }
            else
            {
                ModLogger.Warn("TitleCanvas/InnerLayer/EffectArea/MaskArea를 찾지 못했습니다.");
            }

            string[] containerPaths = new string[] { "", "InnerLayer", "InnerLayer/EffectArea" };
            for (int i = 0; i < containerPaths.Length; i++)
            {
                Transform t = string.IsNullOrEmpty(containerPaths[i])
                    ? canvasTransform
                    : canvasTransform.Find(containerPaths[i]);
                if (t == null) continue;

                Image img = t.GetComponent<Image>();
                if (img != null && img.enabled)
                {
                    img.enabled = false;
                    ModLogger.Info("컨테이너 배경 Image 비활성화: " + t.name);
                }
            }
        }

        private static void ReplaceTitleLogoText(Transform canvasTransform)
        {
            Transform logoAnim = canvasTransform.Find("InnerLayer/LogoAnim");
            if (logoAnim == null)
            {
                ModLogger.Warn("TitleCanvas/InnerLayer/LogoAnim을 찾지 못했습니다.");
                return;
            }

            Texture2D logoTextTex;
            if (!AssetLoader.TryGetTexture("TitleLogoText", out logoTextTex))
            {
                ModLogger.Info("CustomUI/TitleLogoText.png가 없어 타이틀 문구 교체를 건너뜁니다.");
                return;
            }

            Text titleText = null;
            Text lowerText = null;
            Text[] texts = logoAnim.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                Text tx = texts[i];
                if (tx == null) continue;
                string content = tx.text != null ? tx.text.ToUpperInvariant() : string.Empty;
                if (content.Contains("LOBOTOMY CORPORATION") || string.Equals(tx.gameObject.name, "Title", StringComparison.OrdinalIgnoreCase))
                {
                    titleText = tx;
                }
                else if (content.Contains("FACE THE FEAR") || string.Equals(tx.gameObject.name, "LowerText", StringComparison.OrdinalIgnoreCase))
                {
                    lowerText = tx;
                }
            }

            if (titleText == null)
            {
                ModLogger.Warn("LogoAnim 하위에서 LOBOTOMY CORPORATION Text를 찾지 못했습니다.");
                return;
            }

            Transform container = titleText.transform.parent != null ? titleText.transform.parent : logoAnim;
            if (container.Find("LobotomyUIRemake_TitleLogoText") != null)
            {
                return;
            }

            titleText.enabled = false;
            if (lowerText != null)
            {
                lowerText.enabled = false;
            }

            RectTransform titleRect = titleText.GetComponent<RectTransform>();
            RectTransform lowerRect = lowerText != null ? lowerText.GetComponent<RectTransform>() : null;

            GameObject imgObj = new GameObject(
                "LobotomyUIRemake_TitleLogoText",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            imgObj.transform.SetParent(container, false);
            imgObj.transform.SetSiblingIndex(titleText.transform.GetSiblingIndex());

            ModConfig cfg = Harmony_Patch.Config;
            float offsetX = cfg != null ? cfg.TitleTextOffsetX : -50f;
            float offsetY = cfg != null ? cfg.TitleTextOffsetY : 15f;
            float textScale = cfg != null && cfg.TitleTextScale > 0.05f ? cfg.TitleTextScale : 1.0f;

            RectTransform imgRect = imgObj.GetComponent<RectTransform>();
            if (titleRect != null)
            {
                imgRect.anchorMin = titleRect.anchorMin;
                imgRect.anchorMax = titleRect.anchorMax;
                imgRect.pivot = titleRect.pivot;
                imgRect.localRotation = titleRect.localRotation;
                imgRect.localScale = titleRect.localScale * textScale;

                float posY = lowerRect != null
                    ? (titleRect.anchoredPosition.y + lowerRect.anchoredPosition.y) * 0.5f
                    : titleRect.anchoredPosition.y;
                imgRect.anchoredPosition = new Vector2(titleRect.anchoredPosition.x + offsetX, posY + offsetY);

                float refWidth = titleRect.rect.width > 10f ? titleRect.rect.width : titleRect.sizeDelta.x;
                float targetWidth = Mathf.Clamp(refWidth, 460f, 680f);
                float aspect = logoTextTex.width > 0 ? (float)logoTextTex.height / (float)logoTextTex.width : 0.25f;
                imgRect.sizeDelta = new Vector2(targetWidth, targetWidth * aspect);
            }
            else
            {
                imgRect.anchoredPosition = new Vector2(offsetX, offsetY);
                imgRect.localScale = new Vector3(textScale, textScale, 1f);
                imgRect.sizeDelta = new Vector2(540f, 135f);
            }

            Image img = imgObj.GetComponent<Image>();
            img.sprite = AssetLoader.CreateSimpleSprite(logoTextTex, "TitleLogoText_Runtime");
            img.preserveAspect = true;
            img.raycastTarget = false;

            ModLogger.Info(string.Format(
                "타이틀 문구 PNG 교체 완료: TitleLogoText.png ({0}x{1}) -> parent={2}, pos={3}, size={4}",
                logoTextTex.width, logoTextTex.height, container.name, imgRect.anchoredPosition, imgRect.sizeDelta));
        }

        private static void ApplyGroupOffsets(Transform canvasTransform)
        {
            ModConfig cfg = Harmony_Patch.Config;
            float logoOffsetY = cfg != null ? cfg.LogoGroupOffsetY : 65f;
            float menuOffsetY = cfg != null ? cfg.MenuGroupOffsetY : 55f;

            AttachGroupOffset(canvasTransform.Find("InnerLayer/LogoAnim"), logoOffsetY, "LogoAnim");
            AttachGroupOffset(canvasTransform.Find("InnerLayer/MenuFrame/ButtonArea"), menuOffsetY, "ButtonArea");
        }

        private static void AttachGroupOffset(Transform target, float offsetY, string label)
        {
            if (target == null)
            {
                ModLogger.Warn(label + "을(를) 찾지 못해 그룹 Y 오프셋을 적용할 수 없습니다.");
                return;
            }

            TitleGroupOffsetBehaviour comp = target.GetComponent<TitleGroupOffsetBehaviour>();
            if (comp == null)
            {
                comp = target.gameObject.AddComponent<TitleGroupOffsetBehaviour>();
            }
            comp.OffsetY = offsetY;
            ModLogger.Info(string.Format("그룹 세로 위치 오프셋 적용: {0} (OffsetY={1})", label, offsetY));
        }

        private static void TintGadgetIcons(Transform canvasTransform)
        {
            Transform gadgetPanel = canvasTransform.Find("InnerLayer/MenuFrame/GadgetButtonPanel");
            if (gadgetPanel == null)
            {
                ModLogger.Warn("TitleCanvas/InnerLayer/MenuFrame/GadgetButtonPanel을 찾지 못했습니다.");
                return;
            }

            Color mutedIvory = new Color(0.847f, 0.812f, 0.686f, 1f); // #D8CFAF
            Image[] images = gadgetPanel.GetComponentsInChildren<Image>(true);
            int tintedCount = 0;

            for (int i = 0; i < images.Length; i++)
            {
                Image img = images[i];
                if (img == null) continue;

                Color c = img.color;
                img.color = new Color(mutedIvory.r, mutedIvory.g, mutedIvory.b, c.a);
                tintedCount++;
            }

            ModLogger.Info(string.Format("STORY/CODEX 아이콘 톤 보정 완료: {0}개 Image (#D8CFAF)", tintedCount));
        }
    }
}
