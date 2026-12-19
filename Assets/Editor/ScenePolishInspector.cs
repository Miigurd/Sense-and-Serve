using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Text;

public static class ScenePolishInspector
{
    [MenuItem("SenseAndServe/Inspect Scene Polish")]
    public static void InspectCurrentScene()
    {
        var scene = EditorSceneManager.GetActiveScene();
        StringBuilder sb = new StringBuilder();
        sb.AppendLine($"=== SCENE AUDIT: {scene.name} ===");

        var renderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        sb.AppendLine($"Total MeshRenderers: {renderers.Length}");

        foreach (var mr in renderers)
        {
            if (!mr.enabled || !mr.gameObject.activeInHierarchy) continue;

            var filter = mr.GetComponent<MeshFilter>();
            string meshName = filter != null && filter.sharedMesh != null ? filter.sharedMesh.name : "NoMesh";
            string matName = mr.sharedMaterial != null ? mr.sharedMaterial.name : "NoMat";
            
            // Check for primitives or Yellow/Blue/Red flat mats
            if (meshName == "Cube" || meshName == "Cylinder" || meshName == "Plane" || matName.Contains("Yellow") || matName.Contains("Blue") || matName.Contains("Red") || matName.Contains("Green"))
            {
                sb.AppendLine($"[PRIMITIVE/FLAT] Object: '{mr.gameObject.name}' | Parent: '{(mr.transform.parent != null ? mr.transform.parent.name : "Root")}' | Mesh: {meshName} | Mat: {matName} | Pos: {mr.transform.position} | Scale: {mr.transform.lossyScale} | Bounds: {mr.bounds.size}");
            }
        }

        // Check Stations
        string[] stationNames = { "CuttingBoardStation", "CookingPotStation", "RestockStation", "PrepTable_1", "PrepTable_2", "CookingHob_1", "CookingHob_2", "OrderWindow" };
        sb.AppendLine("--- KEY STATIONS ---");
        foreach (var s in stationNames)
        {
            var go = GameObject.Find(s);
            if (go != null)
            {
                var col = go.GetComponent<Collider>();
                string colInfo = col != null ? $"ColBounds={col.bounds.size}, center={col.bounds.center}" : "NoCol";
                sb.AppendLine($"Station: '{s}' at Pos={go.transform.position}, Scale={go.transform.lossyScale}, {colInfo}");
            }
            else
            {
                sb.AppendLine($"Station: '{s}' NOT FOUND");
            }
        }

        Debug.Log(sb.ToString());
    }
}
