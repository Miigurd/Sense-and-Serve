using Fusion;
using UnityEngine;

// MIGRATION NOTE: Fusion's NetworkTransform naturally handles Client-Authoritative movement 
// when the client has Input Authority. This script is kept to prevent "Missing Script" errors on prefabs,
// but it is now deprecated. You should replace this with a standard Fusion NetworkTransform in your prefabs.
public class ClientNetworkTransform : MonoBehaviour
{
    private void Awake()
    {
        Debug.LogWarning("ClientNetworkTransform is deprecated in Photon Fusion. Please replace it with Fusion's NetworkTransform component on the prefab.");
    }
}
