using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class MainMenuBGM : MonoBehaviour
{
    private static MainMenuBGM _instance;
    public static MainMenuBGM Instance => _instance;

    [Header("BGM Settings")]
    [Tooltip("The music track that plays on the main menu. You can drag and drop your own .mp3 or .wav here anytime!")]
    public AudioClip mainMenuMusic;

    [Range(0f, 1f)]
    public float targetVolume = 0.55f;

    [Tooltip("Duration in seconds for the music to smoothly fade in on start.")]
    public float fadeInDuration = 1.2f;

    private AudioSource audioSource;
    private float currentVolume = 0f;

    private void OnEnable()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        if (scene.name != "MainMenu")
        {
            StopMusic();
            if (Application.isPlaying) Destroy(gameObject);
            else DestroyImmediate(gameObject);
        }
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            if (Application.isPlaying) Destroy(gameObject);
            else DestroyImmediate(gameObject);
            return;
        }
        _instance = this;

        audioSource = GetComponent<AudioSource>();
        audioSource.loop = true;
        audioSource.playOnAwake = false;
        audioSource.volume = 0f;
    }

    private void Start()
    {
        if (mainMenuMusic != null)
        {
            PlayMusic(mainMenuMusic);
        }
        else
        {
            // Auto-fallback load if not assigned in Inspector
            var clip = Resources.Load<AudioClip>("Music/MainMenu_CozyKitchen_BGM");
            if (clip != null)
            {
                PlayMusic(clip);
            }
        }
    }

    public void PlayMusic(AudioClip clip)
    {
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        if (clip == null) return;

        mainMenuMusic = clip;
        audioSource.clip = clip;
        audioSource.volume = 0f;
        currentVolume = 0f;
        audioSource.Play();
    }

    private void Update()
    {
        if (audioSource != null && audioSource.isPlaying && currentVolume < targetVolume)
        {
            float rate = (fadeInDuration > 0f) ? (targetVolume / fadeInDuration) : targetVolume;
            currentVolume = Mathf.MoveTowards(currentVolume, targetVolume, rate * Time.deltaTime);
            audioSource.volume = currentVolume;
        }
    }

    public void SetVolume(float vol)
    {
        targetVolume = Mathf.Clamp01(vol);
        currentVolume = targetVolume;
        if (audioSource != null) audioSource.volume = currentVolume;
    }

    public void StopMusic()
    {
        if (audioSource != null) audioSource.Stop();
    }
}
