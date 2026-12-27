using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PassingLight.Editor
{
    public static class Level01Screenshot
    {
        const string ScenePath = "Assets/Scenes/Level01.unity";
        const string OutFolder = "Screenshots";

        public static void RunBatch()
        {
            EditorSceneManager.OpenScene(ScenePath);

            var viewpoints = new[]
            {
                new Vector3(-2f, 1f, -10f),
                new Vector3(14.5f, -1f, -10f),
                new Vector3(45f, 2f, -10f),
                new Vector3(94.5f, -4f, -10f),
                new Vector3(119f, 7f, -10f),
            };

            var cameraObject = new GameObject("Screenshot Camera", typeof(Camera));
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(127, 166, 184, 255);

            int width = 1280, height = 720;
            RenderTexture renderTexture = new RenderTexture(width, height, 24);
            camera.targetTexture = renderTexture;

            if (!System.IO.Directory.Exists(OutFolder))
            {
                System.IO.Directory.CreateDirectory(OutFolder);
            }

            int index = 1;
            foreach (Vector3 position in viewpoints)
            {
                cameraObject.transform.position = position;
                camera.Render();

                RenderTexture.active = renderTexture;
                Texture2D texture = new Texture2D(width, height, TextureFormat.RGB24, false);
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                texture.Apply();
                byte[] png = texture.EncodeToPNG();
                string path = OutFolder + "/Level01_" + index++ + ".png";
                System.IO.File.WriteAllBytes(path, png);
                Debug.Log("SCREENSHOT_SAVED: " + path);
                Object.DestroyImmediate(texture);
            }

            RenderTexture.active = null;
            Object.DestroyImmediate(cameraObject);
            Debug.Log("SCREENSHOT_DONE");
        }
    }
}
