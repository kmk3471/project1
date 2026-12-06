using System.IO;
using UnityEditor;
using UnityEngine;

public static class BuildAssetBundles
{
    [MenuItem("Lobotomy3D/Build AssetBundles (Win64)")]
    public static void BuildAllAssetBundles()
    {
        string outDir = "Assets/AssetBundles";
        if (!Directory.Exists(outDir))
        {
            Directory.CreateDirectory(outDir);
        }

        BuildPipeline.BuildAssetBundles(
            outDir,
            BuildAssetBundleOptions.ChunkBasedCompression,
            BuildTarget.StandaloneWindows64);

        AssetDatabase.Refresh();
        Debug.Log("[Lobotomy3D] AssetBundle 빌드 완료: " + Path.GetFullPath(outDir));
        EditorUtility.RevealInFinder(outDir);
    }
}
