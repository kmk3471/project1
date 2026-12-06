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
            float targetW = b.size.x > 1f ? b.size.x : 17.20f;
            float targetH = b.size.y > 1f ? b.size.y : 12.88f;

            float scaleX = targetW / 17.20f;
            float scaleY = targetH / 12.88f;
            float scaleZ = (scaleX + scaleY) * 0.5f;

            GameObject room3d = UnityEngine.Object.Instantiate(_roomPrefab);
            room3d.name = RoomObjName;
            room3d.transform.SetParent(sr.transform, true);

            // 직원(z=0)보다 뒤쪽(z=+0.15)에 배치하고 Y 180도 회전해 Maya->Unity 좌우 반전 해소 및 깊이(+Z) 정렬
            room3d.transform.position = new Vector3(b.center.x, b.center.y, sr.transform.position.z + 0.15f);
            room3d.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            SetWorldScale(room3d.transform, new Vector3(scaleX, scaleY, scaleZ));

            sr.enabled = false;
            Room3DLinkBehaviour link = sr.gameObject.AddComponent<Room3DLinkBehaviour>();
            link.FlatRoomSprite = sr;

            ModLogger.Info(string.Format("지휘팀 3D 메인실 소환 완료: {0} (size={1:F2}x{2:F2})", path, targetW, targetH));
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
            light.color = new Color(0.95f, 0.96f, 1.0f, 1f);
            light.intensity = 1.05f;
            light.shadows = LightShadows.None;
            lightObj.transform.rotation = Quaternion.Euler(18f, -15f, 0f);

            ModLogger.Info("인게임 3D 카툰 조명(Directional Light) 생성 완료.");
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
