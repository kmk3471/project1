using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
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

    public class TitleButtonStyleBehaviour : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private Button _button;
        private EventColorSetting _eventColorSetting;
        private Image _bgImage;
        private Image _accentImage;
        private Text _targetText;
        private Shadow _shadow;
        private Outline _outline;
        private RectTransform _textRect;
        private Vector2 _baseTextPos;
        private bool _isHovered;
        private float _hoverWeight;
        private bool _wasInitiallyDisabled;

        private static readonly Color BgColor = new Color(0.039f, 0.055f, 0.071f, 1f);        // #0A0E12
        private static readonly Color AccentColor = new Color(0.851f, 0.169f, 0.169f, 1f);    // #D92B2B
        private static readonly Color ActiveTextNormal = new Color(0.949f, 0.937f, 0.894f, 1f); // #F2EFE4
        private static readonly Color ActiveTextHover = Color.white;                            // #FFFFFF
        private static readonly Color DisabledTextColor = new Color(0.478f, 0.510f, 0.533f, 1f); // #7A8288
        private static readonly Color ShadowNormal = new Color(0f, 0f, 0f, 0.85f);
        private static readonly Color ShadowHoverRed = new Color(0.851f, 0.169f, 0.169f, 0.75f);
        private static readonly Color OutlineDark = new Color(0f, 0f, 0f, 0.75f);

        public void Initialize(Text targetText, Button button, EventColorSetting ecs, Image bgImage, Image accentImage)
        {
            _targetText = targetText;
            _button = button;
            _eventColorSetting = ecs;
            _bgImage = bgImage;
            _accentImage = accentImage;

            if (_button != null)
            {
                ColorBlock cb = _button.colors;
                cb.normalColor = Color.white;
                cb.highlightedColor = Color.white;
                cb.pressedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
                cb.disabledColor = new Color(0.55f, 0.58f, 0.60f, 1f);
                _button.colors = cb;
            }

            if (_eventColorSetting != null)
            {
                _eventColorSetting.defaultColor = ActiveTextNormal;
                _eventColorSetting.overlayColor = ActiveTextHover;
                _eventColorSetting.clickColor = ActiveTextHover;
                _eventColorSetting.disabledColor = DisabledTextColor;
            }

            if (_targetText != null)
            {
                Color c = _targetText.color;
                // 원래 회색 비활성 상태였는지 초기 판별
                _wasInitiallyDisabled = !IsDarkBlack(c) && IsMidGray(c);

                _textRect = _targetText.GetComponent<RectTransform>();
                if (_textRect != null)
                {
                    _baseTextPos = _textRect.anchoredPosition;
                }

                _outline = _targetText.GetComponent<Outline>();
                if (_outline == null)
                {
                    _outline = _targetText.gameObject.AddComponent<Outline>();
                }
                _outline.effectColor = OutlineDark;
                _outline.effectDistance = new Vector2(1f, -1f);

                _shadow = _targetText.GetComponent<Shadow>();
                if (_shadow == null)
                {
                    _shadow = _targetText.gameObject.AddComponent<Shadow>();
                }
                _shadow.effectColor = ShadowNormal;
                _shadow.effectDistance = new Vector2(1.5f, -1.5f);
            }

            ApplyVisuals(0f);
        }

        private static bool IsDarkBlack(Color c)
        {
            return c.r < 0.2f && c.g < 0.2f && c.b < 0.2f;
        }

        private static bool IsMidGray(Color c)
        {
            return c.r >= 0.2f && c.r < 0.72f &&
                   Mathf.Abs(c.r - c.g) < 0.08f &&
                   Mathf.Abs(c.g - c.b) < 0.08f;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _isHovered = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isHovered = false;
        }

        private void OnDisable()
        {
            _isHovered = false;
            _hoverWeight = 0f;
            ApplyVisuals(0f);
        }

        private void Update()
        {
            float target = _isHovered ? 1f : 0f;
            if (Mathf.Abs(_hoverWeight - target) > 0.001f)
            {
                _hoverWeight = Mathf.MoveTowards(_hoverWeight, target, Time.unscaledDeltaTime * 8f);
            }
        }

        private void LateUpdate()
        {
            ApplyVisuals(_hoverWeight);
        }

        private bool IsInteractable()
        {
            if (_button != null && !_button.interactable) return false;
            if (_eventColorSetting != null && !_eventColorSetting.enabled) return false;
            if (_wasInitiallyDisabled) return false;
            return true;
        }

        private void ApplyVisuals(float w)
        {
            bool interactable = IsInteractable();

            if (_bgImage != null)
            {
                float bgAlpha = interactable ? Mathf.Lerp(0.38f, 0.75f, w) : Mathf.Lerp(0.25f, 0.32f, w);
                _bgImage.color = new Color(BgColor.r, BgColor.g, BgColor.b, bgAlpha);
            }

            if (_accentImage != null)
            {
                float accentAlpha = interactable ? w : 0f;
                _accentImage.color = new Color(AccentColor.r, AccentColor.g, AccentColor.b, accentAlpha);
            }

            if (_targetText == null) return;

            float origAlpha = _targetText.color.a;
            if (origAlpha < 0.05f) return;

            Color targetColor = interactable
                ? Color.Lerp(ActiveTextNormal, ActiveTextHover, w)
                : DisabledTextColor;
            targetColor.a = interactable ? 1f : origAlpha;

            _targetText.color = targetColor;
            if (_targetText.canvasRenderer != null)
            {
                _targetText.canvasRenderer.SetColor(targetColor);
            }

            if (_shadow != null)
            {
                _shadow.effectColor = interactable
                    ? Color.Lerp(ShadowNormal, ShadowHoverRed, w)
                    : ShadowNormal;
            }

            if (_textRect != null)
            {
                float offsetX = interactable ? (w * 9f) : 0f;
                _textRect.anchoredPosition = _baseTextPos + new Vector2(offsetX, 0f);
            }
        }
    }

    public static class TitleRemake
    {
        private const string BgObjectName = "LobotomyUIRemake_TitleBackground";
        private const string ScrimObjectName = "LobotomyUIRemake_TitleScrim";

        private static readonly string[] MenuKeywords = new string[]
        {
            "TUTORIAL", "FIRST DAY", "NEW GAME", "CONTINUE", "CHALLENGE MODE", "OPTION", "EXIT",
            "튜토리얼", "새로 시작", "이어하기", "도전 모드", "옵션", "나가기", "게임 종료"
        };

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

                CreateImageBackgroundLayer(bgParent, bgTex);
                CreateGradientScrim(bgParent);
                HideFlatBackgroundImages(titleCanvasObj.transform);
                StyleMenuItems(titleCanvasObj.transform);
                TintGadgetIcons(titleCanvasObj.transform);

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

        private static void CreateImageBackgroundLayer(Transform parentTransform, Texture2D bgTex)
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

        private static void StyleMenuItems(Transform canvasTransform)
        {
            Transform buttonArea = canvasTransform.Find("InnerLayer/MenuFrame/ButtonArea");
            HashSet<int> styledTextIds = new HashSet<int>();
            int styledCount = 0;

            if (buttonArea != null)
            {
                Text[] areaTexts = buttonArea.GetComponentsInChildren<Text>(true);
                for (int i = 0; i < areaTexts.Length; i++)
                {
                    Text txt = areaTexts[i];
                    if (txt == null || styledTextIds.Contains(txt.GetInstanceID())) continue;
                    // DAY 숫자 표시 등 비버튼 텍스트는 제외하고 EventTrigger/EventColorSetting/Button 또는 메뉴 키워드 대상
                    if (IsMenuTextCandidate(txt, true))
                    {
                        AttachStyleToMenuText(txt);
                        styledTextIds.Add(txt.GetInstanceID());
                        styledCount++;
                    }
                }
            }

            // ButtonArea 바깥에 배치된 메뉴 텍스트가 있을 경우를 대비해 TitleCanvas 전체도 보완 스캔
            Text[] allTexts = canvasTransform.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < allTexts.Length; i++)
            {
                Text txt = allTexts[i];
                if (txt == null || styledTextIds.Contains(txt.GetInstanceID())) continue;
                if (IsMenuTextCandidate(txt, false))
                {
                    AttachStyleToMenuText(txt);
                    styledTextIds.Add(txt.GetInstanceID());
                    styledCount++;
                }
            }

            ModLogger.Info(string.Format("메뉴 버튼 터미널 스타일 및 호버 연출 적용 완료: {0}개 항목", styledCount));
        }

        private static bool IsMenuTextCandidate(Text txt, bool insideButtonArea)
        {
            if (txt == null) return false;
            string label = txt.text != null ? txt.text.Trim() : string.Empty;

            if (IsMatchingKeyword(label)) return true;
            if (!insideButtonArea) return false;

            return txt.GetComponentInParent<EventTrigger>() != null ||
                   txt.GetComponentInParent<EventColorSetting>() != null ||
                   txt.GetComponentInParent<Button>() != null;
        }

        private static bool IsMatchingKeyword(string label)
        {
            if (string.IsNullOrEmpty(label)) return false;
            string upper = label.ToUpperInvariant();
            for (int i = 0; i < MenuKeywords.Length; i++)
            {
                if (upper == MenuKeywords[i] || upper.Contains(MenuKeywords[i]))
                {
                    return true;
                }
            }
            return false;
        }

        private static void AttachStyleToMenuText(Text txt)
        {
            EventTrigger trigger = txt.GetComponentInParent<EventTrigger>();
            EventColorSetting ecs = txt.GetComponentInParent<EventColorSetting>();
            Button btn = txt.GetComponentInParent<Button>();

            GameObject hostObj = txt.gameObject;
            if (btn != null) hostObj = btn.gameObject;
            else if (trigger != null) hostObj = trigger.gameObject;
            else if (ecs != null) hostObj = ecs.gameObject;

            if (hostObj.GetComponent<TitleButtonStyleBehaviour>() != null) return;

            RectTransform refRect = txt.GetComponent<RectTransform>();
            float barWidth = refRect != null ? Mathf.Max(260f, refRect.rect.width + 28f) : 260f;
            float barHeight = refRect != null ? Mathf.Max(38f, refRect.rect.height + 10f) : 38f;

            GameObject bgObj = new GameObject(
                "LobotomyUIRemake_BtnBg",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));

            RectTransform bgRect = bgObj.GetComponent<RectTransform>();
            if (hostObj != txt.gameObject)
            {
                bgObj.transform.SetParent(hostObj.transform, false);
                bgObj.transform.SetAsFirstSibling();
                bgRect.anchorMin = new Vector2(0f, 0.5f);
                bgRect.anchorMax = new Vector2(0f, 0.5f);
                bgRect.pivot = new Vector2(0f, 0.5f);
                bgRect.anchoredPosition = new Vector2(-12f, 0f);
            }
            else if (txt.transform.parent != null)
            {
                // Text 자신이 호스트인 경우 형제 레이어로 Text 바로 뒤에 배치해 글자를 가리지 않도록 함
                bgObj.transform.SetParent(txt.transform.parent, false);
                bgObj.transform.SetSiblingIndex(txt.transform.GetSiblingIndex());
                if (refRect != null)
                {
                    bgRect.anchorMin = refRect.anchorMin;
                    bgRect.anchorMax = refRect.anchorMax;
                    bgRect.pivot = refRect.pivot;
                    bgRect.anchoredPosition = refRect.anchoredPosition + new Vector2(-12f, 0f);
                }
            }
            else
            {
                bgObj.transform.SetParent(hostObj.transform, false);
                bgObj.transform.SetAsFirstSibling();
            }
            bgRect.sizeDelta = new Vector2(barWidth, barHeight);

            Image bgImg = bgObj.GetComponent<Image>();
            bgImg.raycastTarget = false;

            GameObject accentObj = new GameObject(
                "LobotomyUIRemake_BtnAccent",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            accentObj.transform.SetParent(bgObj.transform, false);

            RectTransform accentRect = accentObj.GetComponent<RectTransform>();
            accentRect.anchorMin = new Vector2(0f, 0f);
            accentRect.anchorMax = new Vector2(0f, 1f);
            accentRect.pivot = new Vector2(0f, 0.5f);
            accentRect.anchoredPosition = Vector2.zero;
            accentRect.sizeDelta = new Vector2(4f, 0f);

            Image accentImg = accentObj.GetComponent<Image>();
            accentImg.raycastTarget = false;

            TitleButtonStyleBehaviour style = hostObj.AddComponent<TitleButtonStyleBehaviour>();
            style.Initialize(txt, btn, ecs, bgImg, accentImg);

            ModLogger.Info(string.Format("메뉴 스타일 적용: '{0}' (host={1}, {2}x{3})",
                txt.text, hostObj.name, Mathf.RoundToInt(barWidth), Mathf.RoundToInt(barHeight)));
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
