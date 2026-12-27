using UnityEngine;

public class SignalReceiver : MonoBehaviour
{
    // Singleton so the buttons can easily find it without searching the scene
    public static SignalReceiver Instance;
    
    [Tooltip("The lights in the Kitchen that will flash when a signal is received.")]
    public Light[] kitchenLights;
    
    [Tooltip("How long the flash lasts.")]
    public float flashDuration = 1.0f;
    
    public string LastDish { get; private set; }
    public int Sequence { get; private set; }
    public Color Signal { get; private set; }
    public bool Lit { get; private set; }
    Color[] colors;
    float[] intensities;
    float until;
    internal bool DedicatedLamps { get; set; }
    public float Pulse
    {
        get
        {
            if (!Lit || flashDuration<=0) return 0;
            float t=Mathf.Clamp01(1-(until-Time.unscaledTime)/flashDuration);
            return Mathf.SmoothStep(0,1,t/.12f)*Mathf.SmoothStep(0,1,(1-t)/.48f);
        }
    }

    void Awake()
    {
        Instance = this;
        colors = new Color[kitchenLights.Length];
        intensities = new float[kitchenLights.Length];
    }

    public void FlashLight(Color color)
    {
        if (!isActiveAndEnabled) return;
        LastDish = null;
        foreach (var pair in ManagerMonitorUI.RecipeColors)
            if (pair.Value == color) { LastDish = pair.Key; break; }

        for (int i=0; !DedicatedLamps && i<kitchenLights.Length; i++)
        {
            var lamp = kitchenLights[i];
            if (!lamp) continue;
            // The diner adjusts the room light after Awake. Snapshot once per burst.
            if (!Lit) { colors[i] = lamp.color; intensities[i] = lamp.intensity; }
            lamp.color = color;
            lamp.intensity = intensities[i] * 3f;
        }
        Signal = color;
        Sequence++;
        Lit = true;
        until = Time.unscaledTime + flashDuration;
    }

    void Update()
    {
        if (Lit && Time.unscaledTime >= until) Restore();
    }

    void Restore()
    {
        if (!Lit) return;
        for (int i=0; !DedicatedLamps && i<kitchenLights.Length; i++)
        {
            var lamp = kitchenLights[i];
            if (!lamp) continue;
            lamp.color = colors[i];
            lamp.intensity = intensities[i];
        }
        Lit = false;
    }

    void OnDisable() => Restore();
    void OnDestroy() { if (Instance == this) Instance = null; }
}
