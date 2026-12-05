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

    public class EmergencyGlowBehaviour : MonoBehaviour
    {
        private Image _image;
        private static readonly Color GlowColor = new Color(1f, 0.149f, 0.149f, 1f); // #FF2626

        public void Initialize(Image image)
        {
            _image = image;
        }

        private void Update()
        {
            if (_image == null) return;
            try
            {
                float wave = (Mathf.Sin(Time.unscaledTime * (2f * Mathf.PI / 3.2f)) + 1f) * 0.5f;
                float alpha = Mathf.Lerp(0.08f, 0.32f, wave);
                _image.color = new Color(GlowColor.r, GlowColor.g, GlowColor.b, alpha);
            }
            catch
            {
                // 이펙트 오류 시 게임 동작 보호
            }
        }
    }

    public class FluorescentFlickerBehaviour : MonoBehaviour
    {
        private Image _image;
        private float _timer;
        private int _flickerStepsLeft;
        private bool _flickerOn;
        private static readonly Color FlickerColor = new Color(0.533f, 1f, 0.894f, 1f); // #88FFE4

        public void Initialize(Image image)
        {
            _image = image;
            _timer = UnityEngine.Random.Range(4f, 9f);
            _flickerStepsLeft = 0;
            SetAlpha(0.09f);
        }

        private void SetAlpha(float alpha)
        {
            if (_image != null)
            {
                _image.color = new Color(FlickerColor.r, FlickerColor.g, FlickerColor.b, alpha);
            }
        }

        private void Update()
        {
            if (_image == null) return;
            try
            {
                _timer -= Time.unscaledDeltaTime;
                if (_timer > 0f) return;

                if (_flickerStepsLeft <= 0)
                {
                    // 2~3회 깜빡임 (꺼짐+켜짐 쌍 = 4~6 스텝) 시작
                    _flickerStepsLeft = UnityEngine.Random.Range(2, 4) * 2;
                    _flickerOn = false;
                }

                if (_flickerStepsLeft > 0)
                {
                    SetAlpha(_flickerOn ? 0.26f : 0.0f);
                    _flickerOn = !_flickerOn;
                    _flickerStepsLeft--;

                    if (_flickerStepsLeft > 0)
                    {
                        _timer = UnityEngine.Random.Range(0.05f, 0.12f);
                    }
                    else
                    {
                        SetAlpha(0.09f);
                        _timer = UnityEngine.Random.Range(4f, 9f);
                    }
                }
            }
            catch
            {
                // 이펙트 오류 시 게임 동작 보호
            }
        }
    }

    public class AmbientDustBehaviour : MonoBehaviour
    {
        private struct DustParticle
        {
            public RectTransform Rect;
            public Vector2 NormPos;
            public float Vx;
            public float Vy;
            public float SwayAmp;
            public float SwayFreq;
            public float SwayPhase;
        }

        private DustParticle[] _particles;

        public void Initialize(Sprite dotSprite, int count)
        {
            _particles = new DustParticle[count];

            Color ivoryTone = new Color(0.957f, 0.941f, 0.878f, 1f);
            Color mintTone = new Color(0.722f, 1f, 0.941f, 1f);

            for (int i = 0; i < count; i++)
            {
                GameObject pObj = new GameObject(
                    "LobotomyUIRemake_Dust_" + i,
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image));
                pObj.transform.SetParent(transform, false);

                float size = UnityEngine.Random.Range(3f, 7f);
                Vector2 pos = new Vector2(UnityEngine.Random.value, UnityEngine.Random.value);

                RectTransform rect = pObj.GetComponent<RectTransform>();
                rect.anchorMin = pos;
                rect.anchorMax = pos;
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = new Vector2(size, size);

                Image img = pObj.GetComponent<Image>();
                img.sprite = dotSprite;
                img.raycastTarget = false;
                Color baseColor = (i % 2 == 0) ? ivoryTone : mintTone;
                baseColor.a = UnityEngine.Random.Range(0.12f, 0.35f);
                img.color = baseColor;

                _particles[i] = new DustParticle
                {
                    Rect = rect,
                    NormPos = pos,
                    Vx = UnityEngine.Random.Range(0.006f, 0.018f),
                    Vy = UnityEngine.Random.Range(0.014f, 0.036f),
                    SwayAmp = UnityEngine.Random.Range(0.003f, 0.009f),
                    SwayFreq = UnityEngine.Random.Range(0.7f, 1.8f),
                    SwayPhase = UnityEngine.Random.Range(0f, Mathf.PI * 2f)
                };
            }
        }

        private void Update()
        {
            if (_particles == null) return;
            try
            {
                float dt = Time.unscaledDeltaTime;
                float t = Time.unscaledTime;

                for (int i = 0; i < _particles.Length; i++)
                {
                    DustParticle p = _particles[i];
                    if (p.Rect == null) continue;

                    p.NormPos.x += (p.Vx + Mathf.Sin(t * p.SwayFreq + p.SwayPhase) * p.SwayAmp) * dt;
                    p.NormPos.y += p.Vy * dt;

                    if (p.NormPos.x > 1.03f) p.NormPos.x = -0.03f;
                    else if (p.NormPos.x < -0.03f) p.NormPos.x = 1.03f;

                    if (p.NormPos.y > 1.03f) p.NormPos.y = -0.03f;

                    p.Rect.anchorMin = p.NormPos;
                    p.Rect.anchorMax = p.NormPos;
                    _particles[i] = p;
                }
            }
            catch
            {
                // 이펙트 오류 시 게임 동작 보호
            }
        }
    }

    public class TitleGroupOffsetBehaviour : MonoBehaviour
    {
        public float OffsetY;
        private RectTransform _rect;
        private float _lastSetY = float.NaN;

        private void Awake()
        {
            _rect = GetComponent<RectTransform>();
        }

        private void LateUpdate()
        {
            if (_rect == null) return;
            try
            {
                float currentY = _rect.anchoredPosition.y;
                if (float.IsNaN(_lastSetY) || Mathf.Abs(currentY - _lastSetY) > 0.01f)
                {
                    float targetY = currentY + OffsetY;
                    _rect.anchoredPosition = new Vector2(_rect.anchoredPosition.x, targetY);
                    _lastSetY = targetY;
                }
            }
            catch
            {
                // 위치 보정 오류 시 게임 동작 보호
            }
        }
    }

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
                if (TitleRemake.TryReplaceOptionButton(transform))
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

    public static class TitleRemake
    {
        private const string BgObjectName = "LobotomyUIRemake_TitleBackground";
        private const string ScrimObjectName = "LobotomyUIRemake_TitleScrim";
        private const string DustLayerName = "LobotomyUIRemake_AmbientDustLayer";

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
                    GameObject bgObj = CreateImageBackgroundLayer(bgParent, bgTex);
                    CreateAmbientGlowEffects(bgObj.transform);
                    CreateGradientScrim(bgParent);
                    CreateAmbientDustLayer(bgParent);
                    HideFlatBackgroundImages(titleCanvasObj.transform);

                    if (Camera.main != null)
                    {
                        Camera.main.backgroundColor = new Color(0.03f, 0.04f, 0.06f, 1f);
                    }
                }

                ReplaceMenuButtonsWithPlates(titleCanvasObj.transform);
                if (!IsOptionButtonReplaced(titleCanvasObj.transform) &&
                    titleCanvasObj.GetComponent<TitleOptionRetryBehaviour>() == null)
                {
                    titleCanvasObj.AddComponent<TitleOptionRetryBehaviour>();
                }
                HideButtonAreaBlackFrames(titleCanvasObj.transform);
                ReplaceTitleLogoText(titleCanvasObj.transform);
                ApplyGroupOffsets(titleCanvasObj.transform);
                TintGadgetIcons(titleCanvasObj.transform);
                LogTitleLogoDiagnostics(titleCanvasObj.transform);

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
            return bgObj;
        }

        private static Sprite CreateRadialGlowSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            Color[] pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                float dy = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float falloff = Mathf.Clamp01(1f - dist);
                    float alpha = falloff * falloff;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();

            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static void CreateAmbientGlowEffects(Transform bgTransform)
        {
            try
            {
                Sprite glowSprite = CreateRadialGlowSprite(128);

                // 1. 복도 안쪽 붉은 비상등 호흡 이펙트
                GameObject redObj = new GameObject(
                    "RedEmergencyGlow",
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image),
                    typeof(EmergencyGlowBehaviour));
                redObj.transform.SetParent(bgTransform, false);

                RectTransform redRect = redObj.GetComponent<RectTransform>();
                redRect.anchorMin = new Vector2(0.76f, 0.56f);
                redRect.anchorMax = new Vector2(0.76f, 0.56f);
                redRect.pivot = new Vector2(0.5f, 0.5f);
                redRect.anchoredPosition = Vector2.zero;
                redRect.sizeDelta = new Vector2(580f, 440f);

                Image redImg = redObj.GetComponent<Image>();
                redImg.sprite = glowSprite;
                redImg.raycastTarget = false;
                redObj.GetComponent<EmergencyGlowBehaviour>().Initialize(redImg);

                // 2. 천장 형광등 미세 깜빡임 이펙트
                GameObject fluorObj = new GameObject(
                    "FluorescentFlicker",
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image),
                    typeof(FluorescentFlickerBehaviour));
                fluorObj.transform.SetParent(bgTransform, false);

                RectTransform fluorRect = fluorObj.GetComponent<RectTransform>();
                fluorRect.anchorMin = new Vector2(0.67f, 0.83f);
                fluorRect.anchorMax = new Vector2(0.67f, 0.83f);
                fluorRect.pivot = new Vector2(0.5f, 0.5f);
                fluorRect.anchoredPosition = Vector2.zero;
                fluorRect.sizeDelta = new Vector2(620f, 320f);

                Image fluorImg = fluorObj.GetComponent<Image>();
                fluorImg.sprite = glowSprite;
                fluorImg.raycastTarget = false;
                fluorObj.GetComponent<FluorescentFlickerBehaviour>().Initialize(fluorImg);

                ModLogger.Info("실시간 분위기 글로우 이펙트 생성 완료: RedEmergencyGlow + FluorescentFlicker");
            }
            catch (Exception ex)
            {
                ModLogger.Error("분위기 글로우 이펙트 생성 중 오류", ex);
            }
        }

        private static void CreateAmbientDustLayer(Transform parentTransform)
        {
            try
            {
                if (parentTransform.Find(DustLayerName) != null) return;

                Sprite dotSprite = CreateRadialGlowSprite(32);

                GameObject dustObj = new GameObject(
                    DustLayerName,
                    typeof(RectTransform),
                    typeof(AmbientDustBehaviour));
                dustObj.transform.SetParent(parentTransform, false);
                dustObj.transform.SetSiblingIndex(2);

                RectTransform rect = dustObj.GetComponent<RectTransform>();
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;

                dustObj.GetComponent<AmbientDustBehaviour>().Initialize(dotSprite, 20);
                ModLogger.Info("미세 먼지 입자 레이어(AmbientDustLayer) 생성 완료: 20개 입자");
            }
            catch (Exception ex)
            {
                ModLogger.Error("AmbientDustLayer 생성 중 오류", ex);
            }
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

            // ButtonArea/LanguageOption은 실제 OPTION 버튼이므로 내부의 'LANGUAGE' 또는 'OPTION' 텍스트를 Btn_Option으로 매핑
            if (IsUnderObjectName(txt.transform, "ButtonArea") &&
                IsUnderObjectName(txt.transform, "LanguageOption") &&
                string.Equals(txt.gameObject.name, "Text", StringComparison.OrdinalIgnoreCase))
            {
                return "Btn_Option";
            }

            // EventTrigger에 OnClickOption이 연결된 경우 텍스트와 무관하게 Option 버튼으로 판별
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

            // 로컬라이즈 전이거나 텍스트가 비어 있더라도 Option 오브젝트 하위면 매핑
            if (IsUnderObjectName(txt.transform, "Option") ||
                IsUnderObjectName(txt.transform, "OptionButton"))
            {
                return "Btn_Option";
            }

            return null;
        }

        private static void LogTitleLogoDiagnostics(Transform canvasTransform)
        {
            string[] roots = new string[] { "InnerLayer/LogoAnim", "InnerLayer/TitleName" };
            for (int r = 0; r < roots.Length; r++)
            {
                Transform root = canvasTransform.Find(roots[r]);
                if (root == null) continue;

                Image[] imgs = root.GetComponentsInChildren<Image>(true);
                for (int i = 0; i < imgs.Length; i++)
                {
                    Image im = imgs[i];
                    if (im == null) continue;
                    string spName = im.sprite != null ? im.sprite.name : "null";
                    string spSize = im.sprite != null
                        ? string.Format("{0}x{1}", Mathf.RoundToInt(im.sprite.rect.width), Mathf.RoundToInt(im.sprite.rect.height))
                        : "0x0";
                    ModLogger.Info(string.Format("[타이틀로고진단] Image: {0}/{1} | active={2} | sprite='{3}' ({4})",
                        roots[r], im.gameObject.name, im.gameObject.activeInHierarchy, spName, spSize));
                }

                Text[] txts = root.GetComponentsInChildren<Text>(true);
                for (int i = 0; i < txts.Length; i++)
                {
                    Text tx = txts[i];
                    if (tx == null) continue;
                    ModLogger.Info(string.Format("[타이틀로고진단] Text: {0}/{1} | active={2} | text='{3}'",
                        roots[r], tx.gameObject.name, tx.gameObject.activeInHierarchy, tx.text));
                }
            }
        }

        public static bool TryReplaceOptionButton(Transform canvasTransform)
        {
            if (IsOptionButtonReplaced(canvasTransform)) return true;

            Texture2D plateTex;
            if (!UIReplacer.TryGetCustomTexture("Btn_Option", out plateTex) || plateTex == null)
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
            Transform buttonArea = canvasTransform.Find("InnerLayer/MenuFrame/ButtonArea");
            if (buttonArea != null)
            {
                Text[] areaTexts = buttonArea.GetComponentsInChildren<Text>(true);
                for (int i = 0; i < areaTexts.Length; i++)
                {
                    if (areaTexts[i] == null) continue;
                    ModLogger.Info(string.Format("ButtonArea Text 확인: obj='{0}', text='{1}'",
                        areaTexts[i].gameObject.name, areaTexts[i].text));
                }
            }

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
            EventColorSetting ecs = txt.GetComponentInParent<EventColorSetting>();
            Button btn = txt.GetComponentInParent<Button>();

            GameObject hostObj = txt.gameObject;
            if (btn != null) hostObj = btn.gameObject;
            else if (trigger != null) hostObj = trigger.gameObject;
            else if (ecs != null) hostObj = ecs.gameObject;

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

            ModLogger.Info(string.Format("메뉴 버튼 철판 PNG 교체 완료: '{0}' -> {1}.png ({2}x{3})",
                txt.text.Trim(), pngName, plateTex.width, plateTex.height));
            return true;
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
            if (!UIReplacer.TryGetCustomTexture("TitleLogoText", out logoTextTex) || logoTextTex == null)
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

            ModConfig cfg = UIReplacer.Config;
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
            Sprite sp = Sprite.Create(
                logoTextTex,
                new Rect(0f, 0f, logoTextTex.width, logoTextTex.height),
                new Vector2(0.5f, 0.5f),
                100f);
            sp.name = "TitleLogoText_Runtime";
            img.sprite = sp;
            img.preserveAspect = true;
            img.raycastTarget = false;

            ModLogger.Info(string.Format(
                "타이틀 문구 PNG 교체 완료: TitleLogoText.png ({0}x{1}) -> parent={2}, pos={3}, size={4}",
                logoTextTex.width, logoTextTex.height, container.name, imgRect.anchoredPosition, imgRect.sizeDelta));
        }

        private static void ApplyGroupOffsets(Transform canvasTransform)
        {
            ModConfig cfg = UIReplacer.Config;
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
