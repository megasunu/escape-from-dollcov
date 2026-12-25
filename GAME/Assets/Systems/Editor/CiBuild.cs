using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Dollcov.EditorTools
{
    /// <summary>
    /// 깃허브 자동 실행(.github/workflows/build.yml)에서 부르는 빌드 입구.
    /// 장면이 저장소에 없으므로 먼저 만들고 빌드한다.
    /// 명령줄: -executeMethod Dollcov.EditorTools.CiBuild.Build -buildTarget WebGL -customBuildPath build/WebGL/Dollcov
    /// </summary>
    public static class CiBuild
    {
        public static void Build()
        {
            string target = Arg("-buildTarget") ?? Arg("-customBuildTarget") ?? "WebGL";
            string path = Arg("-customBuildPath") ?? Path.Combine("build", target, "Dollcov");
            Debug.Log($"[돌코프 빌드] 대상 {target}, 경로 {path}");

            ProjectSetup.EnsureScene();
            ProjectSetup.EnsureBuildShaders();
            NavBake.All();

            PlayerSettings.productName = "Escape from Dollcov";
            PlayerSettings.companyName = "Dollcov Team";
            PlayerSettings.runInBackground = true;

            var opts = new BuildPlayerOptions { scenes = new[] { ProjectSetup.ScenePath }, options = BuildOptions.None };
            if (target.Equals("WebGL", StringComparison.OrdinalIgnoreCase))
            {
                // 깃허브 페이지는 압축 파일 머리글을 붙여 주지 않으므로, 브라우저가 직접 풀 수 있게 한다
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
                PlayerSettings.WebGL.decompressionFallback = true;
                PlayerSettings.WebGL.dataCaching = true;
                // 실행 중에 코드로 붙이는 기능(충돌체 등)이 잘려 나가지 않게 엔진 기능 자르기를 끈다 (link.xml 도 함께 지킴)
                PlayerSettings.stripEngineCode = false;
                PlayerSettings.defaultWebScreenWidth = 1600;
                PlayerSettings.defaultWebScreenHeight = 900;
                opts.target = BuildTarget.WebGL;
                opts.locationPathName = path;
            }
            else
            {
                opts.target = BuildTarget.StandaloneWindows64;
                opts.locationPathName = path.EndsWith(".exe") ? path : Path.Combine(path, "EscapeFromDollcov.exe");
            }

            var report = BuildPipeline.BuildPlayer(opts);
            var s = report.summary;
            if (s.result == BuildResult.Succeeded && opts.target == BuildTarget.WebGL) PatchWebIndex(path);
            Debug.Log($"[돌코프 빌드] 결과 {s.result}, 오류 {s.totalErrors}, 크기 {s.totalSize / 1048576f:0.0}MB, 걸린 시간 {s.totalTime}");
            if (Application.isBatchMode) EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
        }

        /// <summary>
        /// 기본 첫 화면 문서에서 저장 폴더 자동 동기화를 켠다. 끄면 엔진이 시작할 때마다
        /// "JS_FileSystem_Sync() 수동 동기화는 곧 없어진다"는 경고를 브라우저 콘솔에 남긴다.
        /// (켜면 파일이 바뀔 때마다 브라우저 저장소로 옮겨 적으므로 저장도 그대로 남는다.)
        /// </summary>
        static void PatchWebIndex(string path)
        {
            string index = Path.Combine(path, "index.html");
            if (!File.Exists(index)) { Debug.LogWarning("[돌코프 빌드] index.html 없음: " + index); return; }
            string html = File.ReadAllText(index);
            const string Off = "// config.autoSyncPersistentDataPath = true;";
            if (html.Contains(Off)) html = html.Replace(Off, "config.autoSyncPersistentDataPath = true;");
            else if (!html.Contains("autoSyncPersistentDataPath")) html = html.Replace("var config = {", "var config = {\n        autoSyncPersistentDataPath: true,");
            File.WriteAllText(index, html);
        }

        static string Arg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i].Equals(name, StringComparison.OrdinalIgnoreCase)) return args[i + 1];
            return null;
        }
    }
}
