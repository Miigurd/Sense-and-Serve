using UnityEngine;
using System.Collections;

public class SignalReceiver : MonoBehaviour
{
    // Singleton so the buttons can easily find it without searching the scene
    public static SignalReceiver Instance;
    
    [Tooltip("The lights in the Kitchen that will flash when a signal is received.")]
    public Light[] kitchenLights;
    
    [Tooltip("How long the flash lasts.")]
    public float flashDuration = 1.0f;
    
    private Color originalColor = Color.white;
    private float originalIntensity = 1f;

    void Awake()
    {
        Instance = this;
        
        // Save the default state of the lights so we can revert back to normal
        if (kitchenLights.Length > 0 && kitchenLights[0] != null)
        {
            originalColor = kitchenLights[0].color;
            originalIntensity = kitchenLights[0].intensity;
        }
    }

    public void FlashLight(Color signalColor)
    {
        StopAllCoroutines();
        StartCoroutine(FlashRoutine(signalColor));
    }

    private IEnumerator FlashRoutine(Color flashColor)
    {
        // Flash the lights to the signal color!
        foreach (var light in kitchenLights)
        {
            if (light != null)
            {
                light.color = flashColor;
                light.intensity = originalIntensity * 3f; // Make it pop!
            }
        }

        // Wait for the duration
        yield return new WaitForSeconds(flashDuration);

        // Revert the lights back to normal
        foreach (var light in kitchenLights)
        {
            if (light != null)
            {
                light.color = originalColor;
                light.intensity = originalIntensity;
            }
        }
    }
}
