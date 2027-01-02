using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dollcov.EditorTools
{
    /// <summary>
    /// 프로젝트를 처음 열면 자동으로 기본 장면과 설정을 만든다.
    /// 사용자는 편집기에서 재생 버튼만 누르면 된다.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        public const string ScenePath = "Assets/Systems/Scenes/Main.unity";

        static ProjectSetup()
        {
            EditorApplication.delayCall += EnsureSetup;
        }

        static void EnsureSetup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            EnsureScene();
            EnsurePlayerSettings();
        }

        public static void EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var marker = new GameObject("이 장면에서 재생 버튼을 누르세요");
                SceneManager.MoveGameObjectToScene(marker, scene);
                EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.Refresh();
                Debug.Log("[돌코프] 기본 장면을 만들었습니다: " + ScenePath);
            }

            var scenes = EditorBuildSettings.scenes;
            bool listed = false;
            foreach (var s in scenes) if (s.path == ScenePath) listed = true;
            if (!listed)
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            // 열린 장면이 비어 있는 이름 없는 장면이면 기본 장면을 연다
            var active = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(active.path) && !active.isDirty)
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        /// <summary>
        /// 실행 중에 코드로 만드는 재질이 쓰는 셰이더를 빌드에 꼭 넣는다.
        /// 장면에 아무것도 없으니 그냥 두면 유니티가 빼 버려서 화면이 분홍색이 된다.
        /// </summary>
        public static readonly string[] RuntimeShaders = { "Standard", "Sprites/Default", "Legacy Shaders/Diffuse", "Dollcov/Toon", "Dollcov/Gear", "Dollcov/Doll", "Dollcov/Face", "Dollcov/Avatar", "Dollcov/AvatarFace", "Dollcov/Surface", "Dollcov/Fx", "Dollcov/Glow", "Dollcov/InnerLight", "Dollcov/RoomShot", "Dollcov/DepthFirst" };

        public static void EnsureBuildShaders()
        {
            var settings = UnityEngine.Rendering.GraphicsSettings.GetGraphicsSettings();
            if (settings == null) return;
            var so = new SerializedObject(settings);
            var list = so.FindProperty("m_AlwaysIncludedShaders");
            if (list == null) return;
            bool changed = KeepFog(so);
            foreach (var name in RuntimeShaders)
            {
                var sh = Shader.Find(name);
                if (sh == null) { Debug.LogWarning("[돌코프] 셰이더를 찾지 못함: " + name); continue; }
                bool has = false;
                for (int i = 0; i < list.arraySize; i++)
                    if (list.GetArrayElementAtIndex(i).objectReferenceValue == sh) has = true;
                if (has) continue;
                list.InsertArrayElementAtIndex(list.arraySize);
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = sh;
                changed = true;
            }
            if (changed)
            {
                so.ApplyModifiedProperties();
                AssetDatabase.SaveAssets();
                Debug.Log("[돌코프] 빌드에 넣을 셰이더와 안개를 등록했습니다.");
            }
        }

        /// <summary>
        /// 안개 그리기를 빌드에 남긴다. 안개는 출격할 때 코드로 켜는데 장면에는 꺼져 있어서,
        /// 그냥 두면 유니티가 안 쓰는 기능으로 보고 셰이더에서 빼 버린다 (SceneLighting 은 거리에 비례하는 안개만 쓴다).
        /// </summary>
        static bool KeepFog(SerializedObject so)
        {
            bool changed = false;
            void Set(string name, int value)
            {
                var p = so.FindProperty(name);
                if (p == null) { Debug.LogWarning("[돌코프] 그래픽 설정을 찾지 못함: " + name); return; }
                bool isBool = p.propertyType == SerializedPropertyType.Boolean;
                if ((isBool ? (p.boolValue ? 1 : 0) : p.intValue) == value) return;
                if (isBool) p.boolValue = value != 0;
                else p.intValue = value;
                changed = true;
            }
            Set("m_FogStripping", 1); // 0 자동, 1 직접 고름
            Set("m_FogKeepLinear", 1);
            Set("m_FogKeepExp", 0);
            Set("m_FogKeepExp2", 0);
            return changed;
        }

        static void EnsurePlayerSettings()
        {
            EnsureBuildShaders();
            if (PlayerSettings.productName != "Escape from Dollcov")
            {
                PlayerSettings.productName = "Escape from Dollcov";
                PlayerSettings.companyName = "Dollcov Team";
            }
            PlayerSettings.runInBackground = true;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;

            // 입력 처리 방식: 기존 입력 관리자 사용 (0). 새 입력 체계로 바뀌어 있으면 되돌린다.
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets != null && assets.Length > 0)
            {
                var so = new SerializedObject(assets[0]);
                var prop = so.FindProperty("activeInputHandler");
                if (prop != null && prop.intValue == 1)
                {
                    prop.intValue = 2; // 둘 다 사용
                    so.ApplyModifiedProperties();
                    Debug.LogWarning("[돌코프] 입력 처리 방식을 '둘 다'로 바꿨습니다. 편집기를 다시 시작해 주세요.");
                }
            }
        }

        [MenuItem("돌코프/게임 실행 장면 열기")]
        static void OpenMain()
        {
            EnsureScene();
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        [MenuItem("돌코프/윈도우용 실행 파일 만들기")]
        static void BuildWindows()
        {
            EnsureScene();
            var path = EditorUtility.SaveFolderPanel("실행 파일을 저장할 폴더", "Builds", "Windows");
            if (string.IsNullOrEmpty(path)) return;
            NavBake.All();
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = Path.Combine(path, "EscapeFromDollcov.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("[돌코프] 빌드 결과: " + report.summary.result);
        }

        [MenuItem("돌코프/저장 파일 폴더 열기")]
        static void OpenSaveFolder() => EditorUtility.RevealInFinder(Application.persistentDataPath);
    }
}
