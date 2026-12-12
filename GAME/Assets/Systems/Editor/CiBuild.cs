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
            Debug.Log($"[돌코프 빌드] 결과 {s.result}, 오류 {s.totalErrors}, 크기 {s.totalSize / 1048576f:0.0}MB, 걸린 시간 {s.totalTime}");
            if (Application.isBatchMode) EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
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
