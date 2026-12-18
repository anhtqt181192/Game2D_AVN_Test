using System.Linq;
using CuuCung.Home;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CuuCung.EditorTools
{
    /// <summary>
    /// Thiết lập một lần khi mở project: tên game, màn hình ngang, đưa scene Home vào Build,
    /// và mở scene Home nếu đang ở scene trống. Thêm menu "Cửu Cung" trên thanh menu Unity.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        const string HomeScene = "Assets/_Game/Scenes/Home.unity";
        const string DoneKey = "CuuCung.ProjectSetup.v3";

        /// <summary>Các scene của game, theo thứ tự trong Build (Home mở đầu tiên).</summary>
        public static readonly string[] GameScenes =
        {
            HomeScene, "Assets/_Game/Scenes/Campaign.unity", "Assets/_Game/Scenes/Battle.unity"
        };

        static ProjectSetup()
        {
            EditorApplication.delayCall += FirstRun;
        }

        static void FirstRun()
        {
            if (EditorPrefs.GetBool(DoneKey + Application.dataPath)) return;
            EditorPrefs.SetBool(DoneKey + Application.dataPath, true);
            ApplySettings();

            var active = EditorSceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(active.path) && !active.isDirty && System.IO.File.Exists(HomeScene))
                EditorSceneManager.OpenScene(HomeScene);
        }

        [MenuItem("Cửu Cung/Áp dụng cài đặt project")]
        public static void ApplySettings()
        {
            PlayerSettings.companyName = "AVN";
            PlayerSettings.productName = "Cửu Cung Tam Quốc";
            PlayerSettings.defaultScreenWidth = 1344;
            PlayerSettings.defaultScreenHeight = 756;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = false;
            PlayerSettings.defaultIsNativeResolution = false;

            // Home, Campaign, Battle đứng đầu Build theo đúng thứ tự; giữ lại scene khác người dùng tự thêm
            var others = EditorBuildSettings.scenes.Where(s => !GameScenes.Contains(s.path)).ToList();
            var scenes = GameScenes.Where(System.IO.File.Exists).Select(p => new EditorBuildSettingsScene(p, true)).ToList();
            scenes.AddRange(others);
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("[Cửu Cung] Đã áp dụng cài đặt: tên game, màn hình ngang 16:9, scene Home / Campaign / Battle trong Build.");
        }

        [MenuItem("Cửu Cung/Mở scene Vượt Ải")]
        static void OpenCampaign() => OpenScene(GameScenes[1]);

        [MenuItem("Cửu Cung/Mở scene Chiến đấu (trận thử)")]
        static void OpenBattle() => OpenScene(GameScenes[2]);

        static void OpenScene(string path)
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(path);
        }

        [MenuItem("Cửu Cung/Mở scene Trang chủ")]
        static void OpenHome()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(HomeScene);
        }

        /// <summary>
        /// Dựng sẵn UI Trang chủ thành GameObject trong scene để kéo thả, chỉnh vị trí trong Editor.
        /// Nếu không dựng sẵn, UI vẫn được tạo tự động khi bấm Play.
        /// </summary>
        [MenuItem("Cửu Cung/Dựng UI Trang chủ vào Scene")]
        static void BuildHomeIntoScene()
        {
            var home = Object.FindAnyObjectByType<HomeScreen>();
            if (home == null)
            {
                EditorUtility.DisplayDialog("Cửu Cung", "Scene đang mở không có HomeScreen. Hãy mở scene Home trước.", "OK");
                return;
            }
            var old = home.transform.Find(HomeScreen.CanvasName);
            if (old != null)
            {
                if (!EditorUtility.DisplayDialog("Cửu Cung", "Scene đã có UI. Xoá và dựng lại từ đầu?", "Dựng lại", "Huỷ")) return;
                Undo.DestroyObjectImmediate(old.gameObject);
            }

            AssetDatabase.ImportAsset("Assets/_Game/Resources", ImportAssetOptions.ImportRecursive);
            home.Build();
            var canvas = home.transform.Find(HomeScreen.CanvasName);
            Undo.RegisterCreatedObjectUndo(canvas.gameObject, "Dựng UI Trang chủ");
            EditorUtility.SetDirty(home);
            EditorSceneManager.MarkSceneDirty(home.gameObject.scene);
            Selection.activeGameObject = canvas.gameObject;
        }
    }
}
