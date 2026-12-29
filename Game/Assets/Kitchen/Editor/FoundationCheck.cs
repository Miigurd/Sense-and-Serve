using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Kitchen.Editor
{
    public static class FoundationCheck
    {
        // Only service an explicit request in the desktop editor, never an import worker.
        [InitializeOnLoadMethod]
        private static void Listen()
        {
            if (Application.isBatchMode || AssetDatabase.IsAssetImportWorkerProcess()) return;
            double next = 0;
            EditorApplication.update += () =>
            {
                if (EditorApplication.timeSinceStartup < next) return;
                next = EditorApplication.timeSinceStartup + 1;
                bool build = File.Exists("Library/BuildPractice.request");
                string request = build ? "Library/BuildPractice.request" : "Library/CheckFoundation.request";
                string result = Path.ChangeExtension(request, "result");
                if (!File.Exists(request) || EditorApplication.isCompiling ||
                    EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
                string token = File.ReadAllText(request);
                if (!Guid.TryParseExact(token, "N", out _)) return;
                File.Delete(request);
                try
                {
                    if (build) BuildPractice(); else Run();
                    File.WriteAllText(result, token + " PASS");
                }
                catch (Exception error)
                {
                    File.WriteAllText(result, token + " FAIL " + error.Message);
                    Debug.LogException(error);
                }
            };
        }

        [MenuItem("Kitchen/Build Windows Practice")]
        public static void BuildPractice()
        {
            Run();
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { VoiceImport.Folder }))
            {
                var importer = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                if (VoiceImport.Configure(importer)) importer.SaveAndReimport();
            }
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1080;
            PlayerSettings.defaultScreenHeight = 640;
            PlayerSettings.resizableWindow = true;
            AssetDatabase.SaveAssets();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { "Assets/Kitchen/Scenes/Practice.unity" },
                locationPathName = "Builds/Practice/OnePan.exe",
                target = BuildTarget.StandaloneWindows64
            });
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new InvalidOperationException("Windows build failed");
        }

        [MenuItem("Kitchen/Verify Foundation")]
        public static void Run()
        {
            const string path = "Assets/Kitchen/Scenes/Practice.unity";
            var scenes = EditorBuildSettings.scenes;
            if (scenes.Length != 1 || !scenes[0].enabled || scenes[0].path != path)
                throw new InvalidOperationException("Practice must be the only build scene.");

            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                var cameras = roots.SelectMany(r => r.GetComponentsInChildren<Camera>())
                    .Where(c => c.isActiveAndEnabled).ToArray();
                var listeners = roots.SelectMany(r => r.GetComponentsInChildren<AudioListener>())
                    .Where(l => l.isActiveAndEnabled).ToArray();
                if (cameras.Length != 1 || listeners.Length != 1 ||
                    !cameras[0].CompareTag("MainCamera") || cameras[0].gameObject != listeners[0].gameObject)
                    throw new InvalidOperationException("Expected one main camera with one listener.");
                Debug.Log("PASS Kitchen foundation");
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }
    }

    internal sealed class VoiceImport : AssetPostprocessor
    {
        public const string Folder = "Assets/Kitchen/Resources/Voice";
        void OnPreprocessAudio()
        {
            if (assetPath.StartsWith(Folder + "/", StringComparison.Ordinal))
                Configure((AudioImporter)assetImporter);
        }

        internal static bool Configure(AudioImporter importer)
        {
            var settings = importer.defaultSampleSettings;
            if (settings.loadType == AudioClipLoadType.DecompressOnLoad &&
                settings.compressionFormat == AudioCompressionFormat.PCM &&
                settings.preloadAudioData && !importer.loadInBackground) return false;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.PCM;
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;
            importer.loadInBackground = false;
            return true;
        }
    }
}
