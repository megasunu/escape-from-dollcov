using System;
using System.IO;
using Dollcov.Core.Progress;
using Dollcov.Data;
using Dollcov.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Dollcov.EditorTools
{
    /// <summary>
    /// 빌드 직전에 고정 지도의 길찾기 바닥을 미리 지어 자료로 넣는다. 첫 출격에서 길을 계산하느라 멈추지 않게 한다.
    /// 만든 자료(Assets/Baked)는 저장소에 넣지 않는다. 자료가 없거나 지형과 맞지 않으면 게임이 실행 중에 짓는다.
    /// </summary>
    public static class NavBake
    {
        const string Folder = "Assets/Baked/Resources/Nav";

        [MenuItem("돌코프/길찾기 바닥 미리 짓기")]
        public static void All()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AssetDatabase.DeleteAsset(Folder);
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            BaseContent.Register();
            foreach (var map in MapDatabase.All)
            {
                if (map.Plan == null) continue;
                // 한 지도가 잘못돼도 빌드는 이어 간다 (그 지도만 실행 중에 짓는다)
                try
                {
                    var watch = System.Diagnostics.Stopwatch.StartNew();
                    var data = RaidWorld.Bake(map, out string print, out byte[] tape);
                    if (data == null) continue;
                    string path = Folder + "/" + map.Id;
                    AssetDatabase.CreateAsset(data, path + ".asset");
                    File.WriteAllText(path + "_print.txt", print);
                    File.WriteAllBytes(path + "_spots.bytes", tape);
                    File.WriteAllBytes(path + "_plan.bytes", map.Plan.Save());
                    Debug.Log($"[돌코프 빌드] 길 {map.Id} 넣음: {new FileInfo(path + ".asset").Length / 1048576f:0.0}MB, {watch.ElapsedMilliseconds}ms, 메모리 {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576}MB");
                }
                catch (Exception e) { Debug.LogWarning($"[돌코프 빌드] 길 {map.Id} 짓지 못함: {e}"); }
                // 다음 지도를 짓기 전에 아무도 안 쓰는 그물·재질·그림을 비운다
                EditorUtility.UnloadUnusedAssetsImmediate();
                GC.Collect();
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene(ProjectSetup.ScenePath, OpenSceneMode.Single);
        }
    }
}
