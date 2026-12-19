using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

public static class SceneOrganizer
{
    private const string BackupFolder = "Assets/Scenes/OrganizerBackups~";
    private static readonly string[] ManagedScenes = { "MainMenu.unity", "Lobby.unity", "Level1.unity" };

    [MenuItem("Tools/Sense And Serve/Refresh Asset Database")]
    public static void RefreshAssetDB()
    {
        foreach (string scene in ManagedScenes)
        {
            AssetDatabase.ImportAsset("Assets/Scenes/" + scene, ImportAssetOptions.ForceUpdate);
        }
        AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
        Debug.Log("Asset Database refreshed successfully!");
    }

    [MenuItem("Tools/Sense And Serve/Update Organizer Backups")]
    public static void UpdateBackups()
    {
        if (!Directory.Exists(BackupFolder))
        {
            Directory.CreateDirectory(BackupFolder);
        }

        foreach (string scene in ManagedScenes)
        {
            string sourcePath = "Assets/Scenes/" + scene;
            string destPath = BackupFolder + "/" + scene;

            if (File.Exists(sourcePath))
            {
                File.Copy(sourcePath, destPath, true);
                
                // Also backup the .meta file to preserve Unity GUIDs
                if (File.Exists(sourcePath + ".meta"))
                {
                    File.Copy(sourcePath + ".meta", destPath + ".meta", true);
                }

                Debug.Log($"Backed up {scene} to {destPath}");
            }
            else
            {
                Debug.LogWarning($"Could not find {scene} to backup!");
            }
        }
        
        AssetDatabase.Refresh();
        Debug.Log("Scene backups updated successfully! 'Setup Scenes' will now restore to this state.");
    }

    [MenuItem("Tools/Sense And Serve/Setup Scenes")]
    public static void SetupScenes()
    {
        try
        {
            Debug.Log("==========================================");
            Debug.Log("Restoring scenes from backups...");

            if (!Directory.Exists(BackupFolder))
            {
                Debug.LogWarning("No backups folder found! Please run 'Tools -> Sense And Serve -> Update Organizer Backups' to create backups of your current scenes.");
                return;
            }

            // Close current scenes so we can safely overwrite the files
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            bool anyRestored = false;
            foreach (string scene in ManagedScenes)
            {
                string sourcePath = BackupFolder + "/" + scene;
                string destPath = "Assets/Scenes/" + scene;

                if (File.Exists(sourcePath))
                {
                    File.Copy(sourcePath, destPath, true);
                    
                    // Also restore the .meta file to preserve Unity GUIDs
                    if (File.Exists(sourcePath + ".meta"))
                    {
                        File.Copy(sourcePath + ".meta", destPath + ".meta", true);
                    }

                    Debug.Log($"Restored {scene} from backup.");
                    anyRestored = true;
                }
                else
                {
                    Debug.LogWarning($"Backup not found for {scene}. Skipping restore for this scene.");
                }
            }

            if (!anyRestored)
            {
                Debug.LogWarning("No backups were found. Please run 'Update Organizer Backups' first.");
            }

            // Update Build Settings
            string mainMenuPath = "Assets/Scenes/MainMenu.unity";
            string lobbyPath = "Assets/Scenes/Lobby.unity";
            string level1Path = "Assets/Scenes/Level1.unity";

            EditorBuildSettingsScene[] buildScenes = new EditorBuildSettingsScene[]
            {
                new EditorBuildSettingsScene(mainMenuPath, true), // Index 0
                new EditorBuildSettingsScene(lobbyPath, true),    // Index 1
                new EditorBuildSettingsScene(level1Path, true)    // Index 2
            };
            EditorBuildSettings.scenes = buildScenes;

            AssetDatabase.Refresh();
            
            // Re-open MainMenu as a starting point
            if (File.Exists(mainMenuPath))
            {
                EditorSceneManager.OpenScene(mainMenuPath, OpenSceneMode.Single);
            }

            Debug.Log("Scene restore and reorganization completed successfully! Build Settings set: 0: MainMenu, 1: Lobby, 2: Level1");
            Debug.Log("==========================================");
        }
        catch (System.Exception ex)
        {
            Debug.LogError("Error in SceneOrganizer.SetupScenes: " + ex.ToString());
        }
    }
}
