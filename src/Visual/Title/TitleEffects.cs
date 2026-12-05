using System;
using UnityEngine;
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

    public static class TitleEffects
    {
        private const string ScrimObjectName = "LobotomyUIRemake_TitleScrim";
        private const string DustLayerName = "LobotomyUIRemake_AmbientDustLayer";

        public static void CreateAmbientGlowEffects(Transform bgTransform)
        {
            try
            {
                Sprite glowSprite = CreateRadialGlowSprite(128, "TitleGlow_Runtime");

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

        public static void CreateAmbientDustLayer(Transform parentTransform)
        {
            try
            {
                if (parentTransform.Find(DustLayerName) != null) return;

                Sprite dotSprite = CreateRadialGlowSprite(32, "TitleDust_Runtime");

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

        public static void CreateGradientScrim(Transform parentTransform)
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
            img.sprite = AssetLoader.CreateSimpleSprite(scrimTex, "TitleScrim_Runtime");
            img.raycastTarget = false;
        }

        private static Sprite CreateRadialGlowSprite(int size, string spriteName)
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

            return AssetLoader.CreateSimpleSprite(tex, spriteName);
        }
    }
}
