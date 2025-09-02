using UnityEngine;

/// <summary>
/// BGM と SE の AudioSource を保持（SEは2系統）
/// 音量は PlayerPrefs と連携: "vol_bgm" / "vol_se"
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Audio Sources")]
    public AudioSource bgmSource;   // BGM
    public AudioSource seSource1;   // SE A（UIなど）
    public AudioSource seSource2;   // SE B（ゲーム効果音など）

    [Range(0f,1f)]
    [SerializeField] private float bgmVolume = 1f;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // BGM 初期化
        if (bgmSource != null)
        {
            bgmSource.loop = true;
            bgmSource.playOnAwake = false;
            SetBGMVolume(PlayerPrefs.GetFloat("vol_bgm", 1f));
            if (!bgmSource.isPlaying) bgmSource.Play();
        }

        // SE 初期化（保存値反映）
        float seVol = PlayerPrefs.GetFloat("vol_se", 1f);
        if (seSource1 != null) seSource1.volume = seVol;
        if (seSource2 != null) seSource2.volume = seVol;
    }

    public void SetBGMVolume(float volume)
    {
        bgmVolume = Mathf.Clamp01(volume);
        if (bgmSource != null) bgmSource.volume = bgmVolume;
        PlayerPrefs.SetFloat("vol_bgm", bgmVolume);
    }

    public float GetBGMVolume() => bgmVolume;
}
