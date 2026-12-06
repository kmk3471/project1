using System.Text;
using UnityEngine;

namespace LobotomyUIRemake
{
    public static class Scene3DHelper
    {
        private const string LightObjName = "LobotomyUIRemake_3DLight";

        public static void EnsureSceneLight()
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

            if (QualitySettings.pixelLightCount < 8)
            {
                QualitySettings.pixelLightCount = 8;
            }

            ModLogger.Info("인게임 3D 카툰 조명(공통 Directional, pixelLightCount=" + QualitySettings.pixelLightCount + ") 생성 완료.");
        }

        public static void SetWorldScale(Transform t, Vector3 targetWorldScale)
        {
            if (t == null) return;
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

        public static string GetGameObjectPath(Transform t)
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

        public static bool IsAreaInCameraView(Camera cam, Vector3 center, float halfW, float halfH, float margin)
        {
            if (cam == null) return true;

            Vector3 minVp = cam.WorldToViewportPoint(new Vector3(center.x - halfW, center.y - halfH, center.z));
            Vector3 maxVp = cam.WorldToViewportPoint(new Vector3(center.x + halfW, center.y + halfH, center.z));

            float minX = Mathf.Min(minVp.x, maxVp.x);
            float maxX = Mathf.Max(minVp.x, maxVp.x);
            float minY = Mathf.Min(minVp.y, maxVp.y);
            float maxY = Mathf.Max(minVp.y, maxVp.y);

            if (maxX < -margin || minX > 1f + margin) return false;
            if (maxY < -margin || minY > 1f + margin) return false;
            return true;
        }
    }
}
