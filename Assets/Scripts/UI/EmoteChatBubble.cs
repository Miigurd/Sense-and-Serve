using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class EmoteChatBubble : MonoBehaviour
{
    private Transform mainCamera;

    void Start()
    {
        if (Camera.main != null)
            mainCamera = Camera.main.transform;
            
        Destroy(gameObject, 4f); // Destroy after 4 seconds
    }

    void Update()
    {
        if (mainCamera != null)
        {
            // Billboard effect: Make it face the camera
            transform.LookAt(transform.position + mainCamera.rotation * Vector3.forward,
                             mainCamera.rotation * Vector3.up);
        }
    }
}
