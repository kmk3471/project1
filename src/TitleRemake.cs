using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LobotomyUIRemake
{
    public class TitleParallaxBehaviour : MonoBehaviour
    {
        public float MaxOffset = 18f;
        public float SmoothSpeed = 5f;

        private RectTransform _rect;

        private void Awake()
        {
            _rect = GetComponent<RectTransform>();
        }

        private void Update()
        {
            if (_rect == null) return;

            float nx = Screen.width > 0 ? Mathf.Clamp((Input.mousePosition.x / Screen.width - 0.5f) * 2f, -1f, 1f) : 0f;
            float ny = Screen.height > 0 ? Mathf.Clamp((Input.mousePosition.y / Screen.height - 0.5f) * 2f, -1f, 1f) : 0f;

            Vector2 target = new Vector2(-nx * MaxOffset, -ny * MaxOffset);
            float t = Mathf.Clamp01(Time.unscaledDeltaTime * SmoothSpeed);
            _rect.anchoredPosition = Vector2.Lerp(_rect.anchoredPosition, target, t);
        }
    }

    public static class TitleRemake
    {
        private const string BgObjectName = "LobotomyUIRemake_TitleBackground";
        private const string ScrimObjectName = "LobotomyUIRemake_TitleScrim";

        public static void Apply(Scene scene)
        {
            try
            {
                if (!scene.IsValid() || !string.Equals(scene.name, "NewTitleScene", StringComparison.Ordinal))
                {
                    return;
                }

                Texture2D bgTex;
                if (!UIReplacer.TryGetCustomTexture("TitleBackground", out bgTex) || bgTex == null)
                {
                    ModLogger.Info("CustomUI/TitleBackground.png가 없어 타이틀 배경 리메이크를 건너뜁니다.");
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

                if (bgParent.Find(BgObjectName) != null)
                {
                    return;
                }

                CreateBackgroundLayer(bgParent, bgTex);
                CreateGradientScrim(bgParent);
                HideFlatBackgroundImages(titleCanvasObj.transform);
                AdjustMenuTextColors(titleCanvasObj.transform);

                if (Camera.main != null)
                {
                    Camera.main.backgroundColor = new Color(0.03f, 0.04f, 0.06f, 1f);
                }

                ModLogger.Info("NewTitleScene 3D 시설 리메이크 타이틀 적용 완료! (parent=" + bgParent.name + ")");
            }
            catch (Exception ex)
            {
                ModLogger.Error("TitleRemake 적용 중 오류 발생", ex);
            }
        }

        private static void CreateBackgroundLayer(Transform parentTransform, Texture2D bgTex)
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
            Sprite bgSprite = Sprite.Create(
                bgTex,
                new Rect(0f, 0f, bgTex.width, bgTex.height),
                new Vector2(0.5f, 0.5f),
                100f);
            bgSprite.name = "TitleBackground_Runtime";
            img.sprite = bgSprite;
            img.raycastTarget = false;

            AspectRatioFitter fitter = bgObj.GetComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = bgTex.height > 0 ? (float)bgTex.width / (float)bgTex.height : 16f / 9f;

            TitleParallaxBehaviour parallax = bgObj.GetComponent<TitleParallaxBehaviour>();
            parallax.MaxOffset = 18f;
            parallax.SmoothSpeed = 5f;

            ModLogger.Info(string.Format("커스텀 타이틀 배경 생성 완료: {0}x{1} (scale=1.04, parallax=±18px)",
                bgTex.width, bgTex.height));
        }

        private static void CreateGradientScrim(Transform parentTransform)
        {
            const int size = 64;
            Texture2D scrimTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            scrimTex.wrapMode = TextureWrapMode.Clamp;
            scrimTex.filterMode = FilterMode.Bilinear;

            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / (size - 1);
                for (int x = 0; x < size; x++)
                {
                    float nx = (float)x / (size - 1);
                    // 좌하단(x=0, y=0)만 은은하게 어둡게(최대 alpha 0.42), 오른쪽/상단은 완전 투명(0)
                    float rx = Mathf.Clamp01(1f - (nx / 0.65f));
                    float ry = Mathf.Clamp01(1f - (ny / 0.75f));
                    float alpha = rx * ry * 0.42f;
                    pixels[y * size + x] = new Color(0.02f, 0.03f, 0.05f, alpha);
                }
            }
            scrimTex.SetPixels(pixels);
            scrimTex.Apply();

            GameObject scrimObj = new GameObject(
                ScrimObjectName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));

            scrimObj.transform.SetParent(parentTransform, false);
            scrimObj.transform.SetSiblingIndex(1);

            RectTransform rect = scrimObj.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image img = scrimObj.GetComponent<Image>();
            img.sprite = Sprite.Create(scrimTex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            img.raycastTarget = false;
        }

        private static void HideFlatBackgroundImages(Transform canvasTransform)
        {
            // GameObject.SetActive(false)는 애니메이터/스크립트를 멈출 수 있으므로 절대 호출하지 않고,
            // MaskArea 내부의 평면 배경 Image 컴포넌트만 골라 enabled = false 처리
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

        private static void AdjustMenuTextColors(Transform canvasTransform)
        {
            Transform buttonArea = canvasTransform.Find("InnerLayer/MenuFrame/ButtonArea");
            if (buttonArea == null)
            {
                ModLogger.Warn("TitleCanvas/InnerLayer/MenuFrame/ButtonArea를 찾지 못했습니다.");
                return;
            }

            Color ivoryWhite = new Color(0.949f, 0.937f, 0.894f, 1f); // #F2EFE4
            Color coolGray = new Color(0.478f, 0.510f, 0.533f, 1f);   // #7A8288

            Text[] texts = buttonArea.GetComponentsInChildren<Text>(true);
            int adjustedCount = 0;

            for (int i = 0; i < texts.Length; i++)
            {
                Text txt = texts[i];
                if (txt == null) continue;

                Color c = txt.color;
                if (c.a < 0.05f) continue;

                Button parentBtn = txt.GetComponentInParent<Button>();
                bool isDisabledBtn = parentBtn != null && !parentBtn.interactable;
                bool isDark = c.r < 0.35f && c.g < 0.35f && c.b < 0.35f;
                bool isMidGray = !isDark && c.r < 0.72f && c.g < 0.72f && c.b < 0.72f &&
                                 Mathf.Abs(c.r - c.g) < 0.08f && Mathf.Abs(c.g - c.b) < 0.08f;

                if (!isDark && !isMidGray && !isDisabledBtn) continue;

                Color targetColor = (isDisabledBtn || isMidGray) ? coolGray : ivoryWhite;
                targetColor.a = c.a;
                txt.color = targetColor;

                Shadow shadow = txt.GetComponent<Shadow>();
                if (shadow == null)
                {
                    shadow = txt.gameObject.AddComponent<Shadow>();
                }
                shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
                shadow.effectDistance = new Vector2(1.5f, -1.5f);

                adjustedCount++;
            }

            ModLogger.Info(string.Format("메뉴 버튼 텍스트 가독성 보정 완료: {0}개 Text 수정", adjustedCount));
        }
    }
}
