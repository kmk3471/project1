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

        public bool IsVisible
        {
            get { return _lightsActive; }
        }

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
            public string TargetObjectName;
            public string SpriteNameFilter;
            public string BundleName;
            public string PrefabName;
            public float BaseW;
            public float BaseH;
            public float DefaultW;
            public float DefaultH;
            public float FitRatioW;
            public float FitRatioH;
            public float MaxYaw;
            public float MaxPitch;
            public bool IsIsolateRoom;
        }

        private const string RoomObjName = "LobotomyUIRemake_Room3D";

        private static readonly Room3DDefinition[] _definitions = new Room3DDefinition[]
        {
            new Room3DDefinition
            {
                PathKeyword = "PassageMalcuteRoom",
                TargetObjectName = "Sprite",
                SpriteNameFilter = null,
                BundleName = "malkuth_room_3d",
                PrefabName = "MalkuthRoom3D",
                BaseW = 16.10f,
                BaseH = 9.90f,
                DefaultW = 17.20f,
                DefaultH = 12.88f,
                FitRatioW = 0.96f,
                FitRatioH = 0.80f,
                MaxYaw = 7.0f,
                MaxPitch = 4.0f,
                IsIsolateRoom = false
            },
            new Room3DDefinition
            {
                PathKeyword = "IsolateRoom",
                TargetObjectName = "RoomSprite",
                SpriteNameFilter = "isolate_1",
                BundleName = "isolate_room_3d",
                PrefabName = "IsolateRoom3D",
                BaseW = 7.40f,
                BaseH = 4.60f,
                DefaultW = 7.68f,
                DefaultH = 5.75f,
                FitRatioW = 0.96f,
                FitRatioH = 0.80f,
                MaxYaw = 5.0f,
                MaxPitch = 3.0f,
                IsIsolateRoom = true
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
                    if (sr.GetComponent<Room3DLinkBehaviour>() != null) continue;

                    string path = null;
                    for (int d = 0; d < _definitions.Length; d++)
                    {
                        Room3DDefinition def = _definitions[d];
                        if (!string.Equals(sr.gameObject.name, def.TargetObjectName, StringComparison.OrdinalIgnoreCase)) continue;
                        if (def.SpriteNameFilter != null && (sr.sprite == null || !string.Equals(sr.sprite.name, def.SpriteNameFilter, StringComparison.OrdinalIgnoreCase))) continue;

                        if (path == null)
                        {
                            path = Scene3DHelper.GetGameObjectPath(sr.transform);
                        }

                        if (path.IndexOf(def.PathKeyword, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            GameObject prefab = BundleManager.LoadPrefab(def.BundleName, def.PrefabName);
                            if (prefab != null)
                            {
                                SpawnRoom3D(sr, path, prefab, def);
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
            float spriteW = b.size.x > 1f ? b.size.x : def.DefaultW;
            float spriteH = b.size.y > 1f ? b.size.y : def.DefaultH;

            Vector3 spawnCenter = b.center;
            float targetW = spriteW * def.FitRatioW;
            float targetH = spriteH * def.FitRatioH;

            if (def.IsIsolateRoom && sr.transform.parent != null)
            {
                Transform stencilTf = sr.transform.parent.Find("StencilWriter");
                if (stencilTf != null)
                {
                    SpriteRenderer stencilSr = stencilTf.GetComponent<SpriteRenderer>();
                    if (stencilSr != null && stencilSr.bounds.size.x > 1f && stencilSr.bounds.size.y > 1f)
                    {
                        Bounds sb = stencilSr.bounds;
                        spawnCenter = sb.center;
                        targetW = sb.size.x * 1.01f;
                        targetH = sb.size.y * 1.01f;
                    }
                }
            }

            float scaleX = targetW / def.BaseW;
            float scaleY = targetH / def.BaseH;
            float scaleZ = (scaleX + scaleY) * 0.5f;

            float roomZ = sr.transform.position.z + 0.15f;

            GameObject room3d = UnityEngine.Object.Instantiate(prefab);
            room3d.name = RoomObjName;
            room3d.transform.SetParent(sr.transform, true);

            room3d.transform.position = new Vector3(spawnCenter.x, spawnCenter.y, roomZ);
            room3d.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            Scene3DHelper.SetWorldScale(room3d.transform, new Vector3(scaleX, scaleY, scaleZ));

            Light[] lights = def.IsIsolateRoom
                ? CreateIsolateInteriorLights(room3d.transform, spawnCenter, roomZ)
                : CreateRoomInteriorLights(room3d.transform, spawnCenter, roomZ);

            Room3DParallaxBehaviour parallax = room3d.AddComponent<Room3DParallaxBehaviour>();
            parallax.RoomCenter = spawnCenter;
            parallax.HalfW = targetW * 0.5f;
            parallax.HalfH = targetH * 0.5f;
            parallax.MaxYaw = def.MaxYaw;
            parallax.MaxPitch = def.MaxPitch;
            parallax.EnableCulling = _cullOffscreen;
            parallax.InteriorLights = lights;

            if (def.IsIsolateRoom && lights != null && lights.Length >= 1)
            {
                IsolateLightController lightCtrl = room3d.AddComponent<IsolateLightController>();
                lightCtrl.TargetRoom = sr.GetComponentInParent<IsolateRoom>();
                lightCtrl.MainLight = lights[0];
                lightCtrl.BounceLight = lights.Length > 1 ? lights[1] : null;
                lightCtrl.ParallaxRef = parallax;
                Transform lampTf = FindChildByName(room3d.transform, "IsoCeil_LightPanel");
                if (lampTf != null)
                {
                    lightCtrl.CeilingLampRenderer = lampTf.GetComponent<Renderer>();
                }
            }

            sr.enabled = false;
            Room3DLinkBehaviour link = sr.gameObject.AddComponent<Room3DLinkBehaviour>();
            link.FlatRoomSprite = sr;

            ModLogger.Info(string.Format("3D 디오라마 방 소환 완료: {0} -> {1} (size={2:F2}x{3:F2}, cull={4})",
                path, def.PrefabName, targetW, targetH, _cullOffscreen));
        }

        private static Transform FindChildByName(Transform parent, string targetName)
        {
            if (parent == null) return null;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (string.Equals(child.name, targetName, StringComparison.Ordinal))
                {
                    return child;
                }
                Transform nested = FindChildByName(child, targetName);
                if (nested != null) return nested;
            }
            return null;
        }

        private static Light[] CreateIsolateInteriorLights(Transform roomTransform, Vector3 center, float roomZ)
        {
            Color idleColor = new Color(0.722f, 0.910f, 0.863f, 1f);

            GameObject mainObj = new GameObject("IsoLight_Overhead");
            mainObj.transform.position = new Vector3(center.x, center.y + 1.05f, roomZ + 1.15f);
            mainObj.transform.SetParent(roomTransform, true);
            Light mainLight = mainObj.AddComponent<Light>();
            mainLight.type = LightType.Point;
            mainLight.color = idleColor;
            mainLight.range = 11.5f;
            mainLight.intensity = 0.72f;
            mainLight.renderMode = LightRenderMode.ForcePixel;
            mainLight.shadows = LightShadows.None;

            GameObject bounceObj = new GameObject("IsoLight_Fill");
            bounceObj.transform.position = new Vector3(center.x, center.y - 0.85f, roomZ + 1.10f);
            bounceObj.transform.SetParent(roomTransform, true);
            Light bounceLight = bounceObj.AddComponent<Light>();
            bounceLight.type = LightType.Point;
            bounceLight.color = idleColor;
            bounceLight.range = 7.5f;
            bounceLight.intensity = 0.22f;
            bounceLight.renderMode = LightRenderMode.Auto;
            bounceLight.shadows = LightShadows.None;

            return new Light[] { mainLight, bounceLight };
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
