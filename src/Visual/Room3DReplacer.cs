using System;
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
        public float HalfW = 8.5f;
        public float HalfH = 5.5f;
        public float MaxYaw = 7.0f;
        public float MaxPitch = 4.0f;
        public float SmoothSpeed = 6.0f;
        public bool EnableCulling = true;
        public Light[] InteriorLights;

        private bool _lightsActive = true;

        private void LateUpdate()
        {
            try
            {
                Camera cam = Camera.main;
                bool visible = !EnableCulling || Scene3DHelper.IsAreaInCameraView(cam, RoomCenter, HalfW, HalfH, 0.25f);

                if (visible != _lightsActive)
                {
                    _lightsActive = visible;
                    SetLightsEnabled(visible);
                }

                if (!visible) return;

                float camDx = 0f;
                float camDy = 0f;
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
                // 시차 및 컬링 오류 시 게임 동작 보호
            }
        }

        private void SetLightsEnabled(bool state)
        {
            if (InteriorLights == null) return;
            for (int i = 0; i < InteriorLights.Length; i++)
            {
                if (InteriorLights[i] != null)
                {
                    InteriorLights[i].enabled = state;
                }
            }
        }
    }

    public static class Room3DReplacer
    {
        private struct Room3DDefinition
        {
            public string PathKeyword;
            public string BundleName;
            public string PrefabName;
            public float BaseW;
            public float BaseH;
            public float FitRatioW;
            public float FitRatioH;
        }

        private const string RoomObjName = "LobotomyUIRemake_Room3D";

        private static readonly Room3DDefinition[] _definitions = new Room3DDefinition[]
        {
            new Room3DDefinition
            {
                PathKeyword = "PassageMalcuteRoom",
                BundleName = "malkuth_room_3d",
                PrefabName = "MalkuthRoom3D",
                BaseW = 16.10f,
                BaseH = 9.90f,
                FitRatioW = 0.96f,
                FitRatioH = 0.80f
            }
        };

        private static bool _enabled;
        private static bool _cullOffscreen;

        public static void Initialize(ModConfig config)
        {
            _enabled = config != null && config.EnableInGameVisual && config.EnableRoom3D;
            _cullOffscreen = config != null && config.EnableOptimization && config.OptCullOffscreen3DRooms;

            if (!_enabled)
            {
                ModLogger.Info("Room3DReplacer 비활성화됨 (EnableRoom3D=false).");
                return;
            }

            for (int i = 0; i < _definitions.Length; i++)
            {
                BundleManager.LoadPrefab(_definitions[i].BundleName, _definitions[i].PrefabName);
            }
        }

        public static void ScanScene(Scene scene)
        {
            if (!_enabled || !scene.IsValid()) return;
            if (string.Equals(scene.name, "NewTitleScene", StringComparison.Ordinal)) return;

            try
            {
                Scene3DHelper.EnsureSceneLight();

                SpriteRenderer[] renderers = Resources.FindObjectsOfTypeAll<SpriteRenderer>();
                for (int i = 0; i < renderers.Length; i++)
                {
                    SpriteRenderer sr = renderers[i];
                    if (sr == null || !sr.gameObject.scene.IsValid()) continue;
                    if (!string.Equals(sr.gameObject.name, "Sprite", StringComparison.OrdinalIgnoreCase)) continue;
                    if (sr.GetComponent<Room3DLinkBehaviour>() != null) continue;

                    string path = Scene3DHelper.GetGameObjectPath(sr.transform);
                    for (int d = 0; d < _definitions.Length; d++)
                    {
                        if (path.IndexOf(_definitions[d].PathKeyword, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            GameObject prefab = BundleManager.LoadPrefab(_definitions[d].BundleName, _definitions[d].PrefabName);
                            if (prefab != null)
                            {
                                SpawnRoom3D(sr, path, prefab, _definitions[d]);
                            }
                            break;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error("Room3DReplacer.ScanScene 오류", ex);
            }
        }

        private static void SpawnRoom3D(SpriteRenderer sr, string path, GameObject prefab, Room3DDefinition def)
        {
            Bounds b = sr.bounds;
            float spriteW = b.size.x > 1f ? b.size.x : 17.20f;
            float spriteH = b.size.y > 1f ? b.size.y : 12.88f;

            float targetW = spriteW * def.FitRatioW;
            float targetH = spriteH * def.FitRatioH;
            float scaleX = targetW / def.BaseW;
            float scaleY = targetH / def.BaseH;
            float scaleZ = (scaleX + scaleY) * 0.5f;

            float roomZ = sr.transform.position.z + 0.15f;

            GameObject room3d = UnityEngine.Object.Instantiate(prefab);
            room3d.name = RoomObjName;
            room3d.transform.SetParent(sr.transform, true);

            room3d.transform.position = new Vector3(b.center.x, b.center.y, roomZ);
            room3d.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            Scene3DHelper.SetWorldScale(room3d.transform, new Vector3(scaleX, scaleY, scaleZ));

            Light[] lights = CreateRoomInteriorLights(room3d.transform, b.center, roomZ);

            Room3DParallaxBehaviour parallax = room3d.AddComponent<Room3DParallaxBehaviour>();
            parallax.RoomCenter = b.center;
            parallax.HalfW = targetW * 0.5f;
            parallax.HalfH = targetH * 0.5f;
            parallax.EnableCulling = _cullOffscreen;
            parallax.InteriorLights = lights;

            sr.enabled = false;
            Room3DLinkBehaviour link = sr.gameObject.AddComponent<Room3DLinkBehaviour>();
            link.FlatRoomSprite = sr;

            ModLogger.Info(string.Format("3D 디오라마 메인실 소환 완료: {0} -> {1} (size={2:F2}x{3:F2}, cull={4})",
                path, def.PrefabName, targetW, targetH, _cullOffscreen));
        }

        private static Light[] CreateRoomInteriorLights(Transform roomTransform, Vector3 center, float roomZ)
        {
            GameObject overheadObj = new GameObject("RoomLight_Overhead");
            overheadObj.transform.position = new Vector3(center.x - 1.2f, center.y + 2.4f, roomZ + 2.2f);
            overheadObj.transform.SetParent(roomTransform, true);
            Light overhead = overheadObj.AddComponent<Light>();
            overhead.type = LightType.Point;
            overhead.color = new Color(0.88f, 0.96f, 0.90f, 1f);
            overhead.range = 13f;
            overhead.intensity = 0.38f;
            overhead.shadows = LightShadows.None;

            GameObject accentObj = new GameObject("RoomLight_Accent");
            accentObj.transform.position = new Vector3(center.x + 4.5f, center.y + 1.6f, roomZ + 1.8f);
            accentObj.transform.SetParent(roomTransform, true);
            Light accent = accentObj.AddComponent<Light>();
            accent.type = LightType.Point;
            accent.color = new Color(1.0f, 0.72f, 0.48f, 1f);
            accent.range = 9f;
            accent.intensity = 0.28f;
            accent.shadows = LightShadows.None;

            return new Light[] { overhead, accent };
        }
    }
}
