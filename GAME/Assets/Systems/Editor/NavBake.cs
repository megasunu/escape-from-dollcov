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
            string drawn = DrawPlans();
            foreach (var map in MapDatabase.All)
            {
                if (map.Plan == null) continue;
                // 한 지도가 잘못돼도 빌드는 이어 간다 (그 지도만 실행 중에 짓는다)
                try
                {
                    var watch = System.Diagnostics.Stopwatch.StartNew();
                    string sheet = drawn == null ? null : Path.Combine(drawn, map.Id + ".bytes");
                    if (sheet != null && !(File.Exists(sheet) && map.Plan.Restore(File.ReadAllBytes(sheet)))) Debug.LogWarning($"[돌코프 빌드] 길 {map.Id}: 검사한 설계도를 읽지 못해 편집기에서 그린 것을 씁니다");
                    var data = RaidWorld.Bake(map, out string print, out byte[] tape);
                    if (data == null) continue;
                    string path = Folder + "/" + map.Id;
                    AssetDatabase.CreateAsset(data, path + ".asset");
                    File.WriteAllText(path + "_print.txt", print);
                    File.WriteAllBytes(path + "_spots.bytes", tape);
                    var plan = map.Plan.Save();
                    File.WriteAllBytes(path + "_plan.bytes", plan);
                    Debug.Log($"[돌코프 빌드] 길 {map.Id} 설계도 지문 {MapPlan.Seal(plan)}");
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

        /// <summary>
        /// 설계도를 코드 검사와 같은 실행기로 그린다. 편집기 안에서 그리면 실수 끝자리가 달라 난수가 어긋나고, 검사하지 않은 지도가 실린다.
        /// 편집기에 딸린 컴파일러와 실행기만 쓴다. 안 되면 알리고 null 을 돌려준다 (그때는 편집기에서 그린 것을 쓴다).
        /// </summary>
        static string DrawPlans()
        {
            try
            {
                string data = EditorApplication.applicationContentsPath, repo = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
                string outDir = Path.Combine(repo, "GAME", "Temp", "PlanDraw");
                if (Directory.Exists(outDir)) Directory.Delete(outDir, true);
                Directory.CreateDirectory(outDir);
                string exe = Path.Combine(outDir, "PlanDraw.dll");
                var args = new System.Collections.Generic.List<string>
                {
                    "-nologo", "-langversion:9.0", "-nostdlib", "-optimize+", "-target:exe", "-nowarn:1701,1702",
                    $"-r:\"{Path.Combine(data, "NetStandard", "ref", "2.1.0", "netstandard.dll")}\"", $"-out:\"{exe}\"",
                };
                foreach (string dir in new[] { Path.Combine(Application.dataPath, "Systems", "Rules"), Path.Combine(Application.dataPath, "Data"), Path.Combine(repo, "ETC", "Tools", "PlanDraw") })
                    foreach (string f in Directory.GetFiles(dir, "*.cs", SearchOption.AllDirectories)) args.Add($"\"{f}\"");
                string list = Path.Combine(outDir, "files.rsp");
                File.WriteAllLines(list, args);
                File.WriteAllText(Path.ChangeExtension(exe, "runtimeconfig.json"), "{\"runtimeOptions\":{\"rollForward\":\"LatestMajor\",\"framework\":{\"name\":\"Microsoft.NETCore.App\",\"version\":\"6.0.0\"}}}");
                string said = Run(data, $"\"{Path.Combine(data, "DotNetSdkRoslyn", "csc.dll")}\" -noconfig @\"{list}\"");
                said += Run(data, $"\"{exe}\" \"{outDir}\"");
                Debug.Log("[돌코프 빌드] 길 설계도를 검사와 같은 실행기로 그림: " + said.Trim().Replace("\n", ", "));
                return outDir;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[돌코프 빌드] 길 설계도를 따로 그리지 못함 (편집기에서 그린 것을 씀): " + e.Message);
                return null;
            }
        }

        static string Run(string data, string arguments)
        {
            string host = Path.Combine(data, "NetCoreRuntime", Application.platform == RuntimePlatform.WindowsEditor ? "dotnet.exe" : "dotnet");
            using var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(host, arguments)
            { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true });
            var bad = p.StandardError.ReadToEndAsync();
            string said = p.StandardOutput.ReadToEnd();
            p.WaitForExit();
            if (p.ExitCode != 0) throw new Exception($"종료 {p.ExitCode}: {(said + bad.Result).Trim()}");
            return said;
        }
    }
}
