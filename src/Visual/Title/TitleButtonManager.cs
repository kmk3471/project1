using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LobotomyUIRemake
{
    public class TitleOptionRetryBehaviour : MonoBehaviour
    {
        private int _framesLeft = 60;

        private void LateUpdate()
        {
            if (_framesLeft <= 0)
            {
                Destroy(this);
                return;
            }
            _framesLeft--;

            try
            {
                if (TitleButtonManager.TryReplaceOptionButton(transform))
                {
                    Destroy(this);
                }
            }
            catch
            {
                Destroy(this);
            }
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

        private static readonly Color ActiveNormalColor = Color.white;                            // #FFFFFF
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

    public static class TitleButtonManager
    {
        public static void Apply(Transform canvasTransform)
        {
            ReplaceMenuButtonsWithPlates(canvasTransform);

            if (!IsOptionButtonReplaced(canvasTransform) &&
                canvasTransform.GetComponent<TitleOptionRetryBehaviour>() == null)
            {
                canvasTransform.gameObject.AddComponent<TitleOptionRetryBehaviour>();
            }

            HideButtonAreaBlackFrames(canvasTransform);
        }

        public static bool TryReplaceOptionButton(Transform canvasTransform)
        {
            if (IsOptionButtonReplaced(canvasTransform)) return true;

            Texture2D plateTex;
            if (!AssetLoader.TryGetTexture("Btn_Option", out plateTex))
            {
                return true;
            }

            NewTitleScript titleScript = UnityEngine.Object.FindObjectOfType<NewTitleScript>();
            Text[] allTexts = canvasTransform.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < allTexts.Length; i++)
            {
                Text txt = allTexts[i];
                if (string.Equals(ResolveMenuPngName(txt), "Btn_Option", StringComparison.Ordinal))
                {
                    ApplyPlateToMenuText(txt, "Btn_Option", plateTex, titleScript);
                    ModLogger.Info("지연 스캔으로 OPTION 버튼 철판 PNG 교체 완료!");
                    return true;
                }
            }
            return false;
        }

        private static bool IsOptionButtonReplaced(Transform canvasTransform)
        {
            return canvasTransform.GetComponentInChildren<TitleButtonPlateBehaviour>(true) != null &&
                   FindDeepChildByName(canvasTransform, "LobotomyUIRemake_Btn_Option") != null;
        }

        private static Transform FindDeepChildByName(Transform parent, string name)
        {
            if (parent == null) return null;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (string.Equals(child.name, name, StringComparison.Ordinal)) return child;
                Transform found = FindDeepChildByName(child, name);
                if (found != null) return found;
            }
            return null;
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
            if (IsUnderObjectName(txt.transform, "ListParent") ||
                IsUnderObjectName(txt.transform, "ResetOption") ||
                IsUnderObjectName(txt.transform, "FontViewerRoot") ||
                IsUnderObjectName(txt.transform, "TutorialPanel") ||
                IsUnderObjectName(txt.transform, "OptionCanvas"))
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
            if (upper.Contains("OPTION") || upper.Contains("SETTING") || upper.Contains("CONFIG") ||
                upper.Contains("옵션") || upper == "설정")
            {
                return "Btn_Option";
            }

            if (IsUnderObjectName(txt.transform, "ButtonArea") &&
                IsUnderObjectName(txt.transform, "LanguageOption") &&
                string.Equals(txt.gameObject.name, "Text", StringComparison.OrdinalIgnoreCase))
            {
                return "Btn_Option";
            }

            EventTrigger trigger = txt.GetComponentInParent<EventTrigger>();
            if (trigger != null && trigger.triggers != null)
            {
                for (int i = 0; i < trigger.triggers.Count; i++)
                {
                    EventTrigger.Entry entry = trigger.triggers[i];
                    if (entry == null || entry.callback == null) continue;
                    int count = entry.callback.GetPersistentEventCount();
                    for (int j = 0; j < count; j++)
                    {
                        string methodName = entry.callback.GetPersistentMethodName(j);
                        if (string.Equals(methodName, "OnClickOption", StringComparison.OrdinalIgnoreCase))
                        {
                            return "Btn_Option";
                        }
                    }
                }
            }

            if (IsUnderObjectName(txt.transform, "Option") ||
                IsUnderObjectName(txt.transform, "OptionButton"))
            {
                return "Btn_Option";
            }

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
                if (!AssetLoader.TryGetTexture(pngName, out plateTex))
                {
                    ModLogger.Warn(string.Format("메뉴 버튼 PNG를 찾지 못했습니다: '{0}' -> {1}.png", txt.text, pngName));
                    continue;
                }

                if (ApplyPlateToMenuText(txt, pngName, plateTex, titleScript))
                {
                    replacedCount++;
                }
            }

            ModLogger.Info(string.Format("타이틀 메뉴 버튼 3D 철판 교체 총 {0}개 완료", replacedCount));
        }

        private static bool ApplyPlateToMenuText(Text txt, string pngName, Texture2D plateTex, NewTitleScript titleScript)
        {
            EventTrigger trigger = txt.GetComponentInParent<EventTrigger>();
            Button btn = txt.GetComponentInParent<Button>();

            GameObject hostObj = txt.gameObject;
            if (btn != null) hostObj = btn.gameObject;
            else if (trigger != null) hostObj = trigger.gameObject;
            else
            {
                EventColorSetting ecs = txt.GetComponentInParent<EventColorSetting>();
                if (ecs != null) hostObj = ecs.gameObject;
            }

            if (hostObj.GetComponent<TitleButtonPlateBehaviour>() != null) return false;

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
            plateImg.sprite = AssetLoader.CreateSimpleSprite(plateTex, pngName + "_Runtime");
            plateImg.preserveAspect = true;
            plateImg.raycastTarget = true;

            TitleButtonPlateBehaviour behaviour = hostObj.AddComponent<TitleButtonPlateBehaviour>();
            behaviour.Initialize(pngName, plateImg, btn, titleScript);

            ModLogger.Info(string.Format("메뉴 버튼 철판 PNG 교체 완료: '{0}' -> {1}.png ({2}x{3})",
                txt.text.Trim(), pngName, plateTex.width, plateTex.height));
            return true;
        }
    }
}
