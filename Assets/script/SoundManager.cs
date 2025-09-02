using UnityEngine;

public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    [Header("Audio Clips")]
    public AudioClip buttonClickClip;
    public AudioClip panelFlipClip;

    [Header("Volume")]
    [Range(0f, 1f)] public float masterVolume = 1f;
    [Range(0f, 1f)] public float buttonVolume = 0.8f;
    [Range(0f, 1f)] public float panelVolume  = 0.8f;

    [Header("Pitch Randomize (自然なばらつき用)")]
    public bool randomizePitch = true;
    [Range(0.8f, 1.2f)] public float minPitch = 0.95f;
    [Range(0.8f, 1.2f)] public float maxPitch = 1.05f;

    private AudioSource source;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
    }

    public void PlayButtonClick()
    {
        PlayOneShot(buttonClickClip, buttonVolume);
    }

    public void PlayPanelFlip()
    {
        PlayOneShot(panelFlipClip, panelVolume);
    }

    private void PlayOneShot(AudioClip clip, float vol)
    {
        if (clip == null || source == null) return;

        float oldPitch = source.pitch;
        if (randomizePitch)
        {
            source.pitch = Random.Range(minPitch, maxPitch);
        }

        source.PlayOneShot(clip, Mathf.Clamp01(masterVolume * vol));

        // 元に戻す
        source.pitch = oldPitch;
    }
}
