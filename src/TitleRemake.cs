using System;
using System.Collections.Generic;
using System.Reflection;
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

    public class TitleButtonAreaGuardBehaviour : MonoBehaviour
    {
        private List<Image> _hiddenImages = new List<Image>();

        public void RegisterImage(Image img)
        {
            if (img != null && !_hiddenImages.Contains(img))
            {
                _hiddenImages.Add(img);
            }
        }

        private void LateUpdate()
        {
            for (int i = 0; i < _hiddenImages.Count; i++)
            {
                Image img = _hiddenImages[i];
                if (img == null) continue;

                if (img.enabled) img.enabled = false;
                if (img.color.a > 0f) img.color = new Color(0f, 0f, 0f, 0f);
            }
        }
    }

    public class TitleButtonPlateBehaviour : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private string _pngName;
        private Button _button;
        private NewTitleScript _titleScript;
        private Image _plateImage;
        private RectTransform _plateRect;
        private Vector2 _basePos;
        private bool _isHovered;
        private float _hoverWeight;

        private static readonly FieldInfo ContMenuField =
            typeof(NewTitleScript).GetField("contMenuActivated", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo ChalMenuField =
            typeof(NewTitleScript).GetField("chalMenuActivated", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly Color ActiveNormalColor = Color.white;                            // #FFFFFF (100% 선명)
        private static readonly Color DisabledColor = new Color(0.600f, 0.600f, 0.600f, 0.45f); // 비활성 톤 (a=0.45)

        public void Initialize(string pngName, Image plateImage, Button button, NewTitleScript titleScript)
        {
            _pngName = pngName;
            _plateImage = plateImage;
            _plateRect = plateImage != null ? plateImage.GetComponent<RectTransform>() : null;
            _button = button;
            _titleScript = titleScript;

            if (_plateRect != null)
            {
                _basePos = _plateRect.anchoredPosition;
            }

            ApplyVisuals(0f);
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
            float target = (_isHovered && IsInteractable()) ? 1f : 0f;
            if (Mathf.Abs(_hoverWeight - target) > 0.001f)
            {
                _hoverWeight = Mathf.MoveTowards(_hoverWeight, target, Time.unscaledDeltaTime * 8f);
            }
        }

        private void LateUpdate()
        {
            if (_titleScript == null)
            {
                _titleScript = UnityEngine.Object.FindObjectOfType<NewTitleScript>();
            }
            ApplyVisuals(_hoverWeight);
        }

        private bool IsInteractable()
        {
            if (_button != null && !_button.interactable) return false;

            if (_titleScript != null)
            {
                if (_pngName == "Btn_Continue" && ContMenuField != null)
                {
                    return (bool)ContMenuField.GetValue(_titleScript);
                }
                if (_pngName == "Btn_Challenge" && ChalMenuField != null)
                {
                    return (bool)ChalMenuField.GetValue(_titleScript);
                }
            }

            return true;
        }

        private void ApplyVisuals(float w)
        {
            if (_plateImage == null) return;

            if (!IsInteractable())
            {
                _plateImage.color = DisabledColor;
                if (_plateRect != null)
                {
                    _plateRect.anchoredPosition = _basePos;
                    _plateRect.localScale = Vector3.one;
                }
                return;
            }

            _plateImage.color = ActiveNormalColor;
            if (_plateRect != null)
            {
                _plateRect.anchoredPosition = _basePos + new Vector2(w * 12f, 0f);
                float s = Mathf.Lerp(1f, 1.06f, w);
                _plateRect.localScale = new Vector3(s, s, 1f);
            }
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
                    UIReplacer.TryGetCustomTexture("TitleBackground", out bgTex) && bgTex != null)
                {
                    CreateImageBackgroundLayer(bgParent, bgTex);
                    CreateGradientScrim(bgParent);
                    HideFlatBackgroundImages(titleCanvasObj.transform);

                    if (Camera.main != null)
                    {
                        Camera.main.backgroundColor = new Color(0.03f, 0.04f, 0.06f, 1f);
                    }
                }

                ReplaceMenuButtonsWithPlates(titleCanvasObj.transform);
                HideButtonAreaBlackFrames(titleCanvasObj.transform);
                TintGadgetIcons(titleCanvasObj.transform);

                ModLogger.Info("NewTitleScene 3D 시설 리메이크 타이틀 적용 완료!");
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

        private static void HideButtonAreaBlackFrames(Transform canvasTransform)
        {
            Transform buttonArea = canvasTransform.Find("InnerLayer/MenuFrame/ButtonArea");
            if (buttonArea == null)
            {
                ModLogger.Warn("TitleCanvas/InnerLayer/MenuFrame/ButtonArea를 찾지 못했습니다.");
                return;
            }

            TitleButtonAreaGuardBehaviour guard = buttonArea.GetComponent<TitleButtonAreaGuardBehaviour>();
            if (guard == null)
            {
                guard = buttonArea.gameObject.AddComponent<TitleButtonAreaGuardBehaviour>();
            }

            Image[] images = buttonArea.GetComponentsInChildren<Image>(true);
            int hiddenCount = 0;
            for (int i = 0; i < images.Length; i++)
            {
                Image img = images[i];
                if (img == null) continue;
                if (img.gameObject.name.StartsWith("LobotomyUIRemake_", StringComparison.Ordinal)) continue;
                if (IsUnderObjectName(img.transform, "LanguageOption")) continue;

                img.enabled = false;
                img.color = new Color(0f, 0f, 0f, 0f);
                guard.RegisterImage(img);
                hiddenCount++;
            }

            Transform titleSelect = buttonArea.Find("TitleSelect");
            int dayTextCount = 0;
            if (titleSelect != null)
            {
                Text[] texts = titleSelect.GetComponentsInChildren<Text>(true);
                for (int i = 0; i < texts.Length; i++)
                {
                    Text txt = texts[i];
                    if (txt == null) continue;

                    Outline outline = txt.GetComponent<Outline>();
                    if (outline == null) outline = txt.gameObject.AddComponent<Outline>();
                    outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
                    outline.effectDistance = new Vector2(1.2f, -1.2f);

                    Shadow shadow = txt.GetComponent<Shadow>();
                    if (shadow == null) shadow = txt.gameObject.AddComponent<Shadow>();
                    shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
                    shadow.effectDistance = new Vector2(1.5f, -1.5f);
                    dayTextCount++;
                }
            }

            ModLogger.Info(string.Format("ButtonArea/TitleSelect 검은 테두리 Image 영구 숨김: {0}개, 일차 Text 보정: {1}개",
                hiddenCount, dayTextCount));
        }

        private static string ResolveMenuPngName(Text txt)
        {
            if (txt == null) return null;
            if (IsUnderObjectName(txt.transform, "LanguageOption") ||
                IsUnderObjectName(txt.transform, "ResetOption") ||
                IsUnderObjectName(txt.transform, "FontViewerRoot") ||
                IsUnderObjectName(txt.transform, "TutorialPanel"))
            {
                return null;
            }

            string label = txt.text != null ? txt.text.Trim() : string.Empty;
            string upper = label.ToUpperInvariant();

            if (upper == "TUTORIAL" || upper == "튜토리얼") return "Btn_Tutorial";
            if (upper == "FIRST DAY" || upper == "NEW GAME" || upper == "새로 시작") return "Btn_FirstDay";
            if (upper == "CONTINUE" || upper == "이어하기") return "Btn_Continue";
            if (upper == "CHALLENGE MODE" || upper == "도전 모드") return "Btn_Challenge";
            if (upper == "EXIT" || upper == "나가기" || upper == "게임 종료") return "Btn_Exit";
            if (upper.Contains("OPTION") || upper.Contains("옵션") || upper == "설정") return "Btn_Option";

            return null;
        }

        private static bool IsUnderObjectName(Transform t, string targetName)
        {
            Transform cur = t;
            while (cur != null)
            {
                if (string.Equals(cur.name, targetName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
                cur = cur.parent;
            }
            return false;
        }

        private static void ReplaceMenuButtonsWithPlates(Transform canvasTransform)
        {
            NewTitleScript titleScript = UnityEngine.Object.FindObjectOfType<NewTitleScript>();
            Text[] allTexts = canvasTransform.GetComponentsInChildren<Text>(true);
            int replacedCount = 0;

            for (int i = 0; i < allTexts.Length; i++)
            {
                Text txt = allTexts[i];
                string pngName = ResolveMenuPngName(txt);
                if (string.IsNullOrEmpty(pngName)) continue;

                Texture2D plateTex;
                if (!UIReplacer.TryGetCustomTexture(pngName, out plateTex) || plateTex == null)
                {
                    ModLogger.Warn(string.Format("메뉴 버튼 PNG를 찾지 못했습니다: '{0}' -> {1}.png", txt.text, pngName));
                    continue;
                }

                EventTrigger trigger = txt.GetComponentInParent<EventTrigger>();
                EventColorSetting ecs = txt.GetComponentInParent<EventColorSetting>();
                Button btn = txt.GetComponentInParent<Button>();

                GameObject hostObj = txt.gameObject;
                if (btn != null) hostObj = btn.gameObject;
                else if (trigger != null) hostObj = trigger.gameObject;
                else if (ecs != null) hostObj = ecs.gameObject;

                if (hostObj.GetComponent<TitleButtonPlateBehaviour>() != null) continue;

                // 클릭/이벤트 기능은 유지하고 기본 Text 표시만 숨김
                txt.enabled = false;

                GameObject plateObj = new GameObject(
                    "LobotomyUIRemake_" + pngName,
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image));
                plateObj.transform.SetParent(hostObj.transform, false);

                RectTransform plateRect = plateObj.GetComponent<RectTransform>();
                plateRect.anchorMin = new Vector2(0f, 0.5f);
                plateRect.anchorMax = new Vector2(0f, 0.5f);
                plateRect.pivot = new Vector2(0f, 0.5f);
                plateRect.anchoredPosition = Vector2.zero;
                plateRect.sizeDelta = new Vector2(250f, 60f);

                Image plateImg = plateObj.GetComponent<Image>();
                Sprite plateSprite = Sprite.Create(
                    plateTex,
                    new Rect(0f, 0f, plateTex.width, plateTex.height),
                    new Vector2(0.5f, 0.5f),
                    100f);
                plateSprite.name = pngName + "_Runtime";
                plateImg.sprite = plateSprite;
                plateImg.preserveAspect = true;
                plateImg.raycastTarget = true;

                TitleButtonPlateBehaviour behaviour = hostObj.AddComponent<TitleButtonPlateBehaviour>();
                behaviour.Initialize(pngName, plateImg, btn, titleScript);

                replacedCount++;
                ModLogger.Info(string.Format("메뉴 버튼 철판 PNG 교체 완료: '{0}' -> {1}.png ({2}x{3})",
                    txt.text.Trim(), pngName, plateTex.width, plateTex.height));
            }

            ModLogger.Info(string.Format("타이틀 메뉴 버튼 3D 철판 교체 총 {0}개 완료", replacedCount));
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
