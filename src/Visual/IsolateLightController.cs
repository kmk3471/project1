using System;
using System.Reflection;
using UnityEngine;

namespace LobotomyUIRemake
{
    /// <summary>
    /// 격리실 작업 유형(본능/통찰/애착/억압) 및 클리포트 폭주/탈출 상태에 따라
    /// 3D 격리실 내부 포인트 라이트 색상·강도 및 천장 형광등 발광을 부드럽게 제어한다.
    /// </summary>
    public class IsolateLightController : MonoBehaviour
    {
        public IsolateRoom TargetRoom;
        public Light MainLight;
        public Light BounceLight;
        public Renderer CeilingLampRenderer;
        public Room3DParallaxBehaviour ParallaxRef;

        private static readonly Color ColorIdle = new Color(0.722f, 0.910f, 0.863f, 1f);       // #B8E8DC
        private static readonly Color ColorInstinct = new Color(0.941f, 0.188f, 0.188f, 1f);   // rich crimson
        private static readonly Color ColorInsight = new Color(0.961f, 0.784f, 0.239f, 1f);    // rich warm amber
        private static readonly Color ColorAttachment = new Color(0.643f, 0.294f, 0.949f, 1f); // rich deep violet
        private static readonly Color ColorRepression = new Color(0.125f, 0.878f, 0.816f, 1f); // rich cold cyan
        private static readonly Color ColorAlarm = new Color(1.000f, 0.118f, 0.118f, 1f);      // vivid alarm red

        private const float PollInterval = 0.15f;
        private const float AlarmPeriodSec = 1.4f;

        private static readonly FieldInfo _fieldIsWorking;
        private static readonly FieldInfo _fieldCurrentWorkType;
        private static readonly FieldInfo _fieldIsEscaped;

        private MaterialPropertyBlock _lampMpb;
        private float _pollTimer;
        private Color _targetColor = ColorIdle;
        private float _targetIntensity = 0.70f;
        private bool _isAlarm;

        static IsolateLightController()
        {
            try
            {
                BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
                Type irType = typeof(IsolateRoom);
                _fieldIsWorking = irType.GetField("_isWorking", flags);
                _fieldCurrentWorkType = irType.GetField("_currentWorkType", flags);
                _fieldIsEscaped = irType.GetField("_isEscaped", flags);
            }
            catch
            {
                // 리플렉션 초기화 실패 시 공개 API만으로 동작
            }
        }

        private void Awake()
        {
            _lampMpb = new MaterialPropertyBlock();
            ApplyCeilingLamp(ColorIdle, 0.55f);
        }

        private void Update()
        {
            try
            {
                if (MainLight == null) return;
                if (ParallaxRef != null && !ParallaxRef.IsVisible) return;

                _pollTimer -= Time.unscaledDeltaTime;
                if (_pollTimer <= 0f)
                {
                    _pollTimer = PollInterval;
                    EvaluateRoomState();
                }

                float desiredIntensity = _targetIntensity;
                if (_isAlarm)
                {
                    float phase = Time.unscaledTime * (2f * Mathf.PI / AlarmPeriodSec);
                    float pulse = 0.5f + 0.5f * Mathf.Sin(phase);
                    desiredIntensity = Mathf.Lerp(0.45f, 1.25f, pulse);
                }

                Color curCol = MainLight.color;
                float curInt = MainLight.intensity;
                float diff = Mathf.Abs(curCol.r - _targetColor.r)
                           + Mathf.Abs(curCol.g - _targetColor.g)
                           + Mathf.Abs(curCol.b - _targetColor.b)
                           + Mathf.Abs(curInt - desiredIntensity);

                if (!_isAlarm && diff < 0.002f)
                {
                    return;
                }

                float dt = Time.unscaledDeltaTime;
                Color nextCol = Color.Lerp(curCol, _targetColor, Mathf.Clamp01(dt * 5.0f));
                float nextInt = Mathf.Lerp(curInt, desiredIntensity, Mathf.Clamp01(dt * 6.0f));

                MainLight.color = nextCol;
                MainLight.intensity = nextInt;

                if (BounceLight != null)
                {
                    BounceLight.color = nextCol;
                    BounceLight.intensity = nextInt * 0.38f;
                }

                float emitMul = _isAlarm ? Mathf.Lerp(0.45f, 1.30f, (nextInt - 0.45f) / 0.80f) : (nextInt > 0.75f ? 1.05f : 0.55f);
                ApplyCeilingLamp(nextCol, emitMul);
            }
            catch
            {
                // 상태 조회 실패 시 게임 진행 보호
            }
        }

        private void ApplyCeilingLamp(Color col, float emissionMul)
        {
            if (CeilingLampRenderer == null || _lampMpb == null) return;
            CeilingLampRenderer.GetPropertyBlock(_lampMpb);
            _lampMpb.SetColor("_Color", col);
            _lampMpb.SetColor("_EmissionColor", col * emissionMul);
            CeilingLampRenderer.SetPropertyBlock(_lampMpb);
        }

        private void EvaluateRoomState()
        {
            _isAlarm = false;
            _targetColor = ColorIdle;
            _targetIntensity = 0.70f;

            if (TargetRoom == null) return;

            CreatureUnit unit = TargetRoom.TargetUnit;
            CreatureModel model = unit != null ? unit.model : null;

            bool isOverload = (TargetRoom.overloadUI != null && TargetRoom.overloadUI.isActivated)
                           || (model != null && (model.isOverloaded || model.state == CreatureState.ESCAPE))
                           || GetPrivateBool(_fieldIsEscaped, TargetRoom);

            if (isOverload)
            {
                _isAlarm = true;
                _targetColor = ColorAlarm;
                _targetIntensity = 1.25f;
                return;
            }

            UseSkill skill = model != null ? model.currentSkill : null;
            bool working = (model != null && (model.state == CreatureState.WORKING
                                           || model.state == CreatureState.WORKING_SCENE
                                           || model.state == CreatureState.WORKING_AUTO))
                        || (skill != null && skill.IsWorkPlaying)
                        || GetPrivateBool(_fieldIsWorking, TargetRoom);

            if (!working) return;

            if (skill != null && skill.skillTypeInfo != null)
            {
                ApplySkillTypeInfo(skill.skillTypeInfo);
                return;
            }

            RwbpType workType = GetPrivateRwbp(_fieldCurrentWorkType, TargetRoom);
            ApplyRwbpType(workType);
        }

        private void ApplySkillTypeInfo(SkillTypeInfo info)
        {
            long id = info.id;
            if (id == 1)
            {
                _targetColor = ColorInstinct;
                _targetIntensity = 1.10f;
                return;
            }
            if (id == 2)
            {
                _targetColor = ColorInsight;
                _targetIntensity = 1.05f;
                return;
            }
            if (id == 3)
            {
                _targetColor = ColorAttachment;
                _targetIntensity = 1.15f;
                return;
            }
            if (id == 4)
            {
                _targetColor = ColorRepression;
                _targetIntensity = 1.08f;
                return;
            }

            ApplyRwbpType(info.rwbpType);
        }

        private void ApplyRwbpType(RwbpType rwbp)
        {
            switch (rwbp)
            {
                case RwbpType.R:
                    _targetColor = ColorInstinct;
                    _targetIntensity = 1.10f;
                    break;
                case RwbpType.W:
                    _targetColor = ColorInsight;
                    _targetIntensity = 1.05f;
                    break;
                case RwbpType.B:
                    _targetColor = ColorAttachment;
                    _targetIntensity = 1.15f;
                    break;
                case RwbpType.P:
                    _targetColor = ColorRepression;
                    _targetIntensity = 1.08f;
                    break;
                default:
                    _targetColor = ColorIdle;
                    _targetIntensity = 0.70f;
                    break;
            }
        }

        private static bool GetPrivateBool(FieldInfo fi, object instance)
        {
            if (fi == null || instance == null) return false;
            try
            {
                object val = fi.GetValue(instance);
                return val is bool ? (bool)val : false;
            }
            catch
            {
                return false;
            }
        }

        private static RwbpType GetPrivateRwbp(FieldInfo fi, object instance)
        {
            if (fi == null || instance == null) return RwbpType.N;
            try
            {
                object val = fi.GetValue(instance);
                return val is RwbpType ? (RwbpType)val : RwbpType.N;
            }
            catch
            {
                return RwbpType.N;
            }
        }
    }
}
