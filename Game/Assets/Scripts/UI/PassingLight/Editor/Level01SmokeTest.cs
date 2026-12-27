using System.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PassingLight.Editor
{
    public static class Level01SmokeTest
    {
        const string ScenePath = "Assets/Scenes/Level01.unity";

        [MenuItem("Passing Light/Level 01/Run Smoke Test (Play Mode)")]
        public static void RunFromMenu()
        {
            if (!EditorApplication.isPlaying && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                Launch(ScenePath, "level");
        }

        public static void RunBatchSmoke() => Launch(ScenePath, "level");
        public static void RunJourney() => Launch("Assets/Scenes/MainMenu.unity", "journey");

        static void Launch(string scene, string mode)
        {
            EditorSceneManager.OpenScene(scene);
            SessionState.SetString("PassingLight.Test",mode);
            EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Attach()
        {
            string mode=SessionState.GetString("PassingLight.Test","");
            if(mode=="") return;
            SessionState.EraseString("PassingLight.Test");
            var go=new GameObject("Passing Light tests");
            if(mode=="journey") go.AddComponent<JourneySmoke>();
            else
            {
                var driver=go.AddComponent<SmokeDriver>();
                driver.ExitEditorWhenDone=Application.isBatchMode;
                driver.autoExitPlayMode=!Application.isBatchMode;
            }
        }
    }
}
