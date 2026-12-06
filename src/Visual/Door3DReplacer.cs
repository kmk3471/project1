using System;
using System.Reflection;
using Harmony;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LobotomyUIRemake
{
    public class Door3DLinkBehaviour : MonoBehaviour
    {
        public Animator DoorAnimator;
        public SpriteRenderer OriginalDoorSprite;

        public void SetOpen(bool isOpen)
        {
            try
            {
                if (DoorAnimator != null)
                {
                    DoorAnimator.SetBool("IsOpen", isOpen);
                }
            }
            catch
            {
                // 애니메이션 갱신 오류 시 게임 동작 보호
            }
        }

        private void LateUpdate()
        {
            if (OriginalDoorSprite != null && OriginalDoorSprite.enabled)
            {
                OriginalDoorSprite.enabled = false;
            }
        }
    }

    public static class Door3DReplacer
    {
        private const string DoorObjName = "LobotomyUIRemake_Door3D";

        private static bool _enabled;
        private static GameObject _doorPrefab;
        private static int _spawnedCount;

        public static void Initialize(ModConfig config, HarmonyInstance harmony)
        {
            _enabled = config != null && config.EnableInGameVisual && config.EnableDoor3D;
            _spawnedCount = 0;
            _doorPrefab = null;

            if (!_enabled)
            {
                ModLogger.Info("Door3DReplacer 비활성화됨 (EnableDoor3D=false).");
                return;
            }

            try
            {
                _doorPrefab = BundleManager.LoadPrefab("malkuth_3d", "MalkuthDoor3D");
                if (_doorPrefab == null) return;

                RegisterDoorPatches(harmony);
                ModLogger.Info("Door3DReplacer 초기화 성공: malkuth_3d -> MalkuthDoor3D");
            }
            catch (Exception ex)
            {
                ModLogger.Error("Door3DReplacer 초기화 중 오류", ex);
            }
        }

        private static void RegisterDoorPatches(HarmonyInstance harmony)
        {
            if (harmony == null) return;

            MethodInfo openMethod = typeof(PassageDoor).GetMethod("OpenDoor", BindingFlags.Instance | BindingFlags.Public);
            MethodInfo closeMethod = typeof(PassageDoor).GetMethod("CloseDoor", BindingFlags.Instance | BindingFlags.Public);

            if (openMethod != null)
            {
                MethodInfo postfix = typeof(Door3DReplacer).GetMethod("OnDoorOpenPostfix", BindingFlags.Static | BindingFlags.Public);
                harmony.Patch(openMethod, null, new HarmonyMethod(postfix), null);
                ModLogger.Info("Harmony 패치 등록 완료: PassageDoor.OpenDoor");
            }

            if (closeMethod != null)
            {
                MethodInfo postfix = typeof(Door3DReplacer).GetMethod("OnDoorClosePostfix", BindingFlags.Static | BindingFlags.Public);
                harmony.Patch(closeMethod, null, new HarmonyMethod(postfix), null);
                ModLogger.Info("Harmony 패치 등록 완료: PassageDoor.CloseDoor");
            }
        }

        public static void OnDoorOpenPostfix(PassageDoor __instance)
        {
            if (__instance == null) return;
            Door3DLinkBehaviour link = __instance.GetComponent<Door3DLinkBehaviour>();
            if (link != null) link.SetOpen(true);
        }

        public static void OnDoorClosePostfix(PassageDoor __instance)
        {
            if (__instance == null) return;
            Door3DLinkBehaviour link = __instance.GetComponent<Door3DLinkBehaviour>();
            if (link != null) link.SetOpen(false);
        }

        public static void ScanScene(Scene scene)
        {
            if (!_enabled || _doorPrefab == null || !scene.IsValid()) return;
            if (string.Equals(scene.name, "NewTitleScene", StringComparison.Ordinal)) return;

            try
            {
                Scene3DHelper.EnsureSceneLight();

                PassageDoor[] doors = UnityEngine.Object.FindObjectsOfType<PassageDoor>();
                int newlySpawned = 0;

                for (int i = 0; i < doors.Length; i++)
                {
                    PassageDoor door = doors[i];
                    if (door == null || !door.gameObject.scene.IsValid()) continue;
                    if (door.GetComponent<Door3DLinkBehaviour>() != null) continue;

                    string path = Scene3DHelper.GetGameObjectPath(door.transform);
                    if (path.IndexOf("PassageMalcuteRoom", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                    if (path.IndexOf("Sefira_Malcute", StringComparison.OrdinalIgnoreCase) < 0 &&
                        path.IndexOf("PassageMalkuth", StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }

                    if (SpawnDoor3D(door, path))
                    {
                        newlySpawned++;
                        _spawnedCount++;
                    }
                }

                if (newlySpawned > 0)
                {
                    ModLogger.Info(string.Format("지휘팀 3D 문 소환 완료: {0}개 (누적 {1}개)", newlySpawned, _spawnedCount));
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error("Door3DReplacer.ScanScene 오류", ex);
            }
        }

        private static bool SpawnDoor3D(PassageDoor door, string path)
        {
            SpriteRenderer doorSprite = FindDoorSprite(door.transform);
            if (doorSprite == null)
            {
                ModLogger.Warn("DoorSprite를 찾지 못해 3D 문 배치를 건너뜁니다: " + path);
                return false;
            }

            Bounds b = doorSprite.bounds;
            float targetHeight = b.size.y > 0.2f ? b.size.y : 2.6f;
            float scaleFactor = targetHeight / 3.60f;

            GameObject door3d = UnityEngine.Object.Instantiate(_doorPrefab);
            door3d.name = DoorObjName;
            door3d.transform.SetParent(door.transform, true);

            door3d.transform.position = new Vector3(
                b.center.x,
                b.center.y - (targetHeight * 0.5f),
                doorSprite.transform.position.z - 0.15f);
            door3d.transform.rotation = Quaternion.identity;
            Scene3DHelper.SetWorldScale(door3d.transform, new Vector3(scaleFactor, scaleFactor, scaleFactor));

            doorSprite.enabled = false;

            Door3DLinkBehaviour link = door.gameObject.AddComponent<Door3DLinkBehaviour>();
            link.DoorAnimator = door3d.GetComponent<Animator>();
            link.OriginalDoorSprite = doorSprite;

            bool initiallyOpen = door.model != null && !door.model.IsClosed();
            link.SetOpen(initiallyOpen);

            return true;
        }

        private static SpriteRenderer FindDoorSprite(Transform doorTransform)
        {
            SpriteRenderer[] renderers = doorTransform.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                SpriteRenderer sr = renderers[i];
                if (sr != null && sr.gameObject.name.IndexOf("DoorSprite", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return sr;
                }
            }
            return renderers.Length > 0 ? renderers[0] : null;
        }
    }
}
