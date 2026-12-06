using System;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LobotomyUIRemake
{
    public class Room3DLinkBehaviour : MonoBehaviour
    {
        public SpriteRenderer FlatRoomSprite;

        private void LateUpdate()
        {
            if (FlatRoomSprite != null && FlatRoomSprite.enabled)
            {
                FlatRoomSprite.enabled = false;
            }
        }
    }

    public class Room3DParallaxBehaviour : MonoBehaviour
    {
        public Vector3 RoomCenter;
        public float MaxYaw = 7.0f;
        public float MaxPitch = 4.0f;
        public float SmoothSpeed = 6.0f;

        private void LateUpdate()
        {
            try
            {
                float camDx = 0f;
                float camDy = 0f;
                Camera cam = Camera.main;
                if (cam != null)
                {
                    Vector3 cp = cam.transform.position;
                    camDx = Mathf.Clamp((cp.x - RoomCenter.x) / 10f, -1f, 1f);
                    camDy = Mathf.Clamp((cp.y - RoomCenter.y) / 7f, -1f, 1f);
                }

                float mouseNx = Screen.width > 0 ? Mathf.Clamp((Input.mousePosition.x / Screen.width - 0.5f) * 2f, -1f, 1f) : 0f;
                float mouseNy = Screen.height > 0 ? Mathf.Clamp((Input.mousePosition.y / Screen.height - 0.5f) * 2f, -1f, 1f) : 0f;

                float nx = Mathf.Clamp(camDx * 0.75f + mouseNx * 0.25f, -1f, 1f);
                float ny = Mathf.Clamp(camDy * 0.75f + mouseNy * 0.25f, -1f, 1f);

                Quaternion targetRot = Quaternion.Euler(ny * MaxPitch, 180f + nx * MaxYaw, 0f);
                float t = Mathf.Clamp01(Time.unscaledDeltaTime * SmoothSpeed);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, t);
            }
            catch
            {
                // 시차 회전 오류 시 게임 동작 보호
            }
        }
    }

    public static class Room3DReplacer
    {
        private const string RoomObjName = "LobotomyUIRemake_Room3D";
        private const string LightObjName = "LobotomyUIRemake_3DLight";

        private static bool _enabled;
        private static AssetBundle _roomBundle;
        private static GameObject _roomPrefab;

        public static void Initialize(string modDir, ModConfig config)
        {
            _enabled = config != null && config.EnableInGameVisual && config.EnableRoom3D;
            if (!_enabled)
            {
                ModLogger.Info("Room3DReplacer 비활성화됨 (EnableRoom3D=false).");
                return;
            }

            try
            {
                string bundlePath = Path.Combine(Path.Combine(Path.Combine(modDir, "CustomWorld"), "Bundles"), "malkuth_room_3d");
                if (!File.Exists(bundlePath))
                {
                    ModLogger.Info("CustomWorld/Bundles/malkuth_room_3d 번들이 없어 3D 방 교체를 건너뜁니다.");
                    return;
                }

                _roomBundle = AssetBundle.LoadFromFile(bundlePath);
                if (_roomBundle == null)
                {
                    ModLogger.Warn("AssetBundle 로드 실패: " + bundlePath);
                    return;
                }

                _roomPrefab = _roomBundle.LoadAsset<GameObject>("MalkuthRoom3D");
                if (_roomPrefab == null)
                {
                    ModLogger.Warn("malkuth_room_3d 번들에서 MalkuthRoom3D 프리팹을 찾지 못했습니다.");
                    return;
                }

                ModLogger.Info("Room3DReplacer 초기화 성공: malkuth_room_3d -> MalkuthRoom3D 로드 완료!");
            }
            catch (Exception ex)
            {
                ModLogger.Error("Room3DReplacer 초기화 중 오류", ex);
            }
        }

        public static void ScanScene(Scene scene)
        {
            if (!_enabled || _roomPrefab == null || !scene.IsValid()) return;
            if (string.Equals(scene.name, "NewTitleScene", StringComparison.Ordinal)) return;

            try
            {
                EnsureSceneLight();

                SpriteRenderer[] renderers = Resources.FindObjectsOfTypeAll<SpriteRenderer>();
                for (int i = 0; i < renderers.Length; i++)
                {
                    SpriteRenderer sr = renderers[i];
                    if (sr == null || !sr.gameObject.scene.IsValid()) continue;
                    if (!string.Equals(sr.gameObject.name, "Sprite", StringComparison.OrdinalIgnoreCase)) continue;

                    string path = GetGameObjectPath(sr.transform);
                    if (path.IndexOf("PassageMalcuteRoom", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    if (sr.GetComponent<Room3DLinkBehaviour>() != null) continue;

                    SpawnRoom3D(sr, path);
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error("Room3DReplacer.ScanScene 오류", ex);
            }
        }

        private static void SpawnRoom3D(SpriteRenderer sr, string path)
        {
            Bounds b = sr.bounds;
            float spriteW = b.size.x > 1f ? b.size.x : 17.20f;
            float spriteH = b.size.y > 1f ? b.size.y : 12.88f;

            // Malkuth_Frame_1 개구부 안쪽에 딱 맞도록 16.10 x 9.90 기준으로 스케일 맞춤
            float targetW = spriteW * 0.96f;
            float targetH = spriteH * 0.80f;
            float scaleX = targetW / 16.10f;
            float scaleY = targetH / 9.90f;
            float scaleZ = (scaleX + scaleY) * 0.5f;

            float roomZ = sr.transform.position.z + 0.15f;

            GameObject room3d = UnityEngine.Object.Instantiate(_roomPrefab);
            room3d.name = RoomObjName;
            room3d.transform.SetParent(sr.transform, true);

            // 직원(z=0)보다 뒤쪽(z=+0.15)에 배치하고 Y 180도 회전해 Maya->Unity 좌우 반전 해소 및 깊이(+Z) 정렬
            room3d.transform.position = new Vector3(b.center.x, b.center.y, roomZ);
            room3d.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            SetWorldScale(room3d.transform, new Vector3(scaleX, scaleY, scaleZ));

            Room3DParallaxBehaviour parallax = room3d.AddComponent<Room3DParallaxBehaviour>();
            parallax.RoomCenter = b.center;

            CreateRoomInteriorLights(room3d.transform, b.center, roomZ);

            sr.enabled = false;
            Room3DLinkBehaviour link = sr.gameObject.AddComponent<Room3DLinkBehaviour>();
            link.FlatRoomSprite = sr;

            ModLogger.Info(string.Format("지휘팀 3D 디오라마 메인실 소환 완료: {0} (size={1:F2}x{2:F2})", path, targetW, targetH));
        }

        private static void CreateRoomInteriorLights(Transform roomTransform, Vector3 center, float roomZ)
        {
            // 1. 천장 채광창 아래 은은한 민트-아이보리 실내등 (과노출 방지를 위해 낮은 강도 유지)
            GameObject overheadObj = new GameObject("RoomLight_Overhead");
            overheadObj.transform.position = new Vector3(center.x - 1.2f, center.y + 2.4f, roomZ + 2.2f);
            overheadObj.transform.SetParent(roomTransform, true);
            Light overhead = overheadObj.AddComponent<Light>();
            overhead.type = LightType.Point;
            overhead.color = new Color(0.88f, 0.96f, 0.90f, 1f);
            overhead.range = 13f;
            overhead.intensity = 0.38f;
            overhead.shadows = LightShadows.None;

            // 2. 우측 구리 배관/탱크 쪽 은은한 구리-앰버 보조광
            GameObject accentObj = new GameObject("RoomLight_Accent");
            accentObj.transform.position = new Vector3(center.x + 4.5f, center.y + 1.6f, roomZ + 1.8f);
            accentObj.transform.SetParent(roomTransform, true);
            Light accent = accentObj.AddComponent<Light>();
            accent.type = LightType.Point;
            accent.color = new Color(1.0f, 0.72f, 0.48f, 1f);
            accent.range = 9f;
            accent.intensity = 0.28f;
            accent.shadows = LightShadows.None;
        }

        private static void SetWorldScale(Transform t, Vector3 targetWorldScale)
        {
            if (t.parent == null)
            {
                t.localScale = targetWorldScale;
                return;
            }

            Vector3 p = t.parent.lossyScale;
            t.localScale = new Vector3(
                Mathf.Abs(p.x) > 0.0001f ? targetWorldScale.x / p.x : targetWorldScale.x,
                Mathf.Abs(p.y) > 0.0001f ? targetWorldScale.y / p.y : targetWorldScale.y,
                Mathf.Abs(p.z) > 0.0001f ? targetWorldScale.z / p.z : targetWorldScale.z);
        }

        private static void EnsureSceneLight()
        {
            if (GameObject.Find(LightObjName) != null) return;

            GameObject lightObj = new GameObject(LightObjName);
            Light light = lightObj.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(0.95f, 0.92f, 0.86f, 1f);
            light.intensity = 0.55f;
            light.shadows = LightShadows.None;
            lightObj.transform.rotation = Quaternion.Euler(28f, -22f, 0f);

            if (RenderSettings.ambientLight.grayscale < 0.12f)
            {
                RenderSettings.ambientLight = new Color(0.14f, 0.15f, 0.14f, 1f);
            }

            ModLogger.Info("인게임 3D 카툰 조명(밸런스 보정) 생성 완료.");
        }

        private static string GetGameObjectPath(Transform t)
        {
            if (t == null) return string.Empty;

            StringBuilder sb = new StringBuilder(t.name);
            Transform current = t.parent;
            while (current != null)
            {
                sb.Insert(0, current.name + "/");
                current = current.parent;
            }
            return sb.ToString();
        }
    }
}
