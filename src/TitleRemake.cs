using System;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

namespace LobotomyUIRemake
{
    public class TitleParallaxBehaviour : MonoBehaviour
    {
        public float MaxOffset = 18f;
        public float SmoothSpeed = 5f;
        public RenderTexture OwnedRenderTexture;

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

        private void OnDestroy()
        {
            if (OwnedRenderTexture != null)
            {
                OwnedRenderTexture.Release();
                UnityEngine.Object.Destroy(OwnedRenderTexture);
                OwnedRenderTexture = null;
            }
        }
    }

    public class TitleButtonStyleBehaviour : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private Button _button;
        private Image _bgImage;
        private Image _accentImage;
        private Text[] _texts;
        private Shadow[] _shadows;
        private RectTransform[] _textRects;
        private Vector2[] _baseTextPositions;
        private bool _isHovered;
        private float _hoverWeight;

        private static readonly Color BgColor = new Color(0.039f, 0.055f, 0.071f, 1f);        // #0A0E12
        private static readonly Color AccentColor = new Color(0.851f, 0.169f, 0.169f, 1f);    // #D92B2B
        private static readonly Color ActiveTextNormal = new Color(0.949f, 0.937f, 0.894f, 1f); // #F2EFE4
        private static readonly Color ActiveTextHover = Color.white;                            // #FFFFFF
        private static readonly Color DisabledTextColor = new Color(0.478f, 0.510f, 0.533f, 1f); // #7A8288
        private static readonly Color ShadowNormal = new Color(0f, 0f, 0f, 0.85f);
        private static readonly Color ShadowHoverRed = new Color(0.851f, 0.169f, 0.169f, 0.75f);

        public void Initialize(Button button, Image bgImage, Image accentImage)
        {
            _button = button;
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

            _texts = GetComponentsInChildren<Text>(true);
            _shadows = new Shadow[_texts.Length];
            _textRects = new RectTransform[_texts.Length];
            _baseTextPositions = new Vector2[_texts.Length];

            for (int i = 0; i < _texts.Length; i++)
            {
                Text txt = _texts[i];
                if (txt == null) continue;

                _textRects[i] = txt.GetComponent<RectTransform>();
                if (_textRects[i] != null)
                {
                    _baseTextPositions[i] = _textRects[i].anchoredPosition;
                }

                Shadow s = txt.GetComponent<Shadow>();
                if (s == null)
                {
                    s = txt.gameObject.AddComponent<Shadow>();
                }
                s.effectColor = ShadowNormal;
                s.effectDistance = new Vector2(1.5f, -1.5f);
                _shadows[i] = s;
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
            float target = _isHovered ? 1f : 0f;
            if (Mathf.Abs(_hoverWeight - target) > 0.001f)
            {
                _hoverWeight = Mathf.MoveTowards(_hoverWeight, target, Time.unscaledDeltaTime * 8f);
            }
        }

        private void LateUpdate()
        {
            // 원래 버튼의 ColorBlock/스크립트가 매 프레임 Text.color를 덮어쓰는 것을 방지
            ApplyVisuals(_hoverWeight);
        }

        private void ApplyVisuals(float w)
        {
            bool interactable = _button == null || _button.interactable;

            if (_bgImage != null)
            {
                float bgAlpha = interactable ? Mathf.Lerp(0.35f, 0.72f, w) : Mathf.Lerp(0.28f, 0.35f, w);
                _bgImage.color = new Color(BgColor.r, BgColor.g, BgColor.b, bgAlpha);
            }

            if (_accentImage != null)
            {
                float accentAlpha = interactable ? w : 0f;
                _accentImage.color = new Color(AccentColor.r, AccentColor.g, AccentColor.b, accentAlpha);
            }

            if (_texts == null) return;

            for (int i = 0; i < _texts.Length; i++)
            {
                Text txt = _texts[i];
                if (txt == null) continue;

                float origAlpha = txt.color.a;
                if (origAlpha < 0.05f) continue;

                Color targetColor = interactable
                    ? Color.Lerp(ActiveTextNormal, ActiveTextHover, w)
                    : DisabledTextColor;
                targetColor.a = interactable ? 1f : origAlpha;
                txt.color = targetColor;

                if (_shadows[i] != null)
                {
                    _shadows[i].effectColor = interactable
                        ? Color.Lerp(ShadowNormal, ShadowHoverRed, w)
                        : ShadowNormal;
                }

                if (_textRects[i] != null)
                {
                    float offsetX = interactable ? (w * 9f) : 0f;
                    _textRects[i].anchoredPosition = _baseTextPositions[i] + new Vector2(offsetX, 0f);
                }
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

                string mp4Path = !string.IsNullOrEmpty(UIReplacer.ModDir)
                    ? Path.Combine(Path.Combine(UIReplacer.ModDir, "CustomUI"), "TitleBackground.mp4")
                    : null;
                bool hasVideo = !string.IsNullOrEmpty(mp4Path) && File.Exists(mp4Path);

                Texture2D bgTex = null;
                bool hasPng = UIReplacer.TryGetCustomTexture("TitleBackground", out bgTex) && bgTex != null;

                if (!hasVideo && !hasPng)
                {
                    ModLogger.Info("CustomUI/TitleBackground.mp4 또는 TitleBackground.png가 없어 타이틀 배경 리메이크를 건너뜁니다.");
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

                if (hasVideo)
                {
                    CreateVideoBackgroundLayer(bgParent, mp4Path);
                }
                else
                {
                    CreateImageBackgroundLayer(bgParent, bgTex);
                }

                CreateGradientScrim(bgParent);
                HideFlatBackgroundImages(titleCanvasObj.transform);
                StyleMenuButtons(titleCanvasObj.transform);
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

        private static RectTransform SetupBackgroundObject(GameObject bgObj, Transform parentTransform)
        {
            bgObj.transform.SetParent(parentTransform, false);
            bgObj.transform.SetAsFirstSibling();

            RectTransform rect = bgObj.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = new Vector3(1.04f, 1.04f, 1f);

            TitleParallaxBehaviour parallax = bgObj.GetComponent<TitleParallaxBehaviour>();
            parallax.MaxOffset = 18f;
            parallax.SmoothSpeed = 5f;

            return rect;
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

            SetupBackgroundObject(bgObj, parentTransform);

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

            ModLogger.Info(string.Format("커스텀 타이틀 이미지 배경 생성 완료: {0}x{1} (scale=1.04, parallax=±18px)",
                bgTex.width, bgTex.height));
        }

        private static void CreateVideoBackgroundLayer(Transform parentTransform, string mp4Path)
        {
            GameObject bgObj = new GameObject(
                BgObjectName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(RawImage),
                typeof(AspectRatioFitter),
                typeof(VideoPlayer),
                typeof(TitleParallaxBehaviour));

            SetupBackgroundObject(bgObj, parentTransform);

            RenderTexture rt = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
            rt.Create();

            TitleParallaxBehaviour parallax = bgObj.GetComponent<TitleParallaxBehaviour>();
            parallax.OwnedRenderTexture = rt;

            RawImage rawImage = bgObj.GetComponent<RawImage>();
            rawImage.texture = rt;
            rawImage.raycastTarget = false;

            AspectRatioFitter fitter = bgObj.GetComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = 16f / 9f;

            VideoPlayer vp = bgObj.GetComponent<VideoPlayer>();
            vp.source = VideoSource.Url;
            vp.url = new Uri(mp4Path).AbsoluteUri;
            vp.renderMode = VideoRenderMode.RenderTexture;
            vp.targetTexture = rt;
            vp.isLooping = true;
            vp.playOnAwake = true;
            vp.waitForFirstFrame = true;
            vp.audioOutputMode = VideoAudioOutputMode.None;

            vp.prepareCompleted += delegate(VideoPlayer source)
            {
                try
                {
                    if (source.texture != null && source.texture.width > 0 && source.texture.height > 0)
                    {
                        fitter.aspectRatio = (float)source.texture.width / (float)source.texture.height;
                    }
                    source.Play();
                    ModLogger.Info("라이브 동영상 배경 재생 시작: " + Path.GetFileName(mp4Path));
                }
                catch (Exception ex)
                {
                    ModLogger.Error("동영상 배경 재생 시작 중 오류", ex);
                }
            };

            vp.errorReceived += delegate(VideoPlayer source, string message)
            {
                ModLogger.Warn("VideoPlayer 오류: " + message);
            };

            vp.Prepare();
            ModLogger.Info("라이브 동영상 배경 준비 중: " + mp4Path);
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

        private static void StyleMenuButtons(Transform canvasTransform)
        {
            Transform buttonArea = canvasTransform.Find("InnerLayer/MenuFrame/ButtonArea");
            if (buttonArea == null)
            {
                ModLogger.Warn("TitleCanvas/InnerLayer/MenuFrame/ButtonArea를 찾지 못했습니다.");
                return;
            }

            Button[] buttons = buttonArea.GetComponentsInChildren<Button>(true);
            int styledCount = 0;

            for (int i = 0; i < buttons.Length; i++)
            {
                Button btn = buttons[i];
                if (btn == null || btn.GetComponent<TitleButtonStyleBehaviour>() != null) continue;

                RectTransform btnRect = btn.GetComponent<RectTransform>();
                float barWidth = btnRect != null ? Mathf.Max(260f, btnRect.rect.width) : 260f;
                float barHeight = btnRect != null ? Mathf.Max(38f, btnRect.rect.height) : 38f;

                GameObject bgObj = new GameObject(
                    "LobotomyUIRemake_BtnBg",
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image));
                bgObj.transform.SetParent(btn.transform, false);
                bgObj.transform.SetAsFirstSibling();

                RectTransform bgRect = bgObj.GetComponent<RectTransform>();
                bgRect.anchorMin = new Vector2(0f, 0.5f);
                bgRect.anchorMax = new Vector2(0f, 0.5f);
                bgRect.pivot = new Vector2(0f, 0.5f);
                bgRect.anchoredPosition = Vector2.zero;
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

                TitleButtonStyleBehaviour style = btn.gameObject.AddComponent<TitleButtonStyleBehaviour>();
                style.Initialize(btn, bgImg, accentImg);
                styledCount++;
            }

            ModLogger.Info(string.Format("메뉴 버튼 터미널 스타일 및 호버 연출 적용 완료: {0}개 Button", styledCount));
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
