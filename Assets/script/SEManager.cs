using UnityEngine;

/// <summary>
/// 効果音(SE)の再生を一元管理。SEは2系統(A/B)をサポート。
/// スライダーは両系統へ同じ音量を反映。PlayerPrefs: vol_se
/// </summary>
public class SEManager : MonoBehaviour
{
    public static SEManager Instance { get; private set; }

    public enum SEChannel { Auto, A, B }

    [Header("再生用 AudioSource（未設定なら自動）")]
    public AudioSource sfxSourceA;   // 例：ボタンなどUI
    public AudioSource sfxSourceB;   // 例：パネル反転・拍手など

    [Header("効果音クリップ")]
    public AudioClip buttonClickClip;
    public AudioClip panelClickClip;
    public AudioClip stageClearClip;

    [Range(0f,1f)]
    [SerializeField] private float volume = 1.0f;
    public float Volume
    {
        get => volume;
        set
        {
            volume = Mathf.Clamp01(value);
            if (sfxSourceA != null) sfxSourceA.volume = volume;
            if (sfxSourceB != null) sfxSourceB.volume = volume;
            PlayerPrefs.SetFloat("vol_se", volume);
        }
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // AudioManager があればそこから拝借
        if (AudioManager.Instance != null)
        {
            if (sfxSourceA == null) sfxSourceA = AudioManager.Instance.seSource1;
            if (sfxSourceB == null) sfxSourceB = AudioManager.Instance.seSource2;
        }

        // どちらか足りなければ自前で用意
        if (sfxSourceA == null) sfxSourceA = CreateChildSource("SE_A");
        if (sfxSourceB == null) sfxSourceB = CreateChildSource("SE_B");

        Volume = PlayerPrefs.GetFloat("vol_se", 1f);
    }

    private AudioSource CreateChildSource(string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var src = go.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = false;
        src.spatialBlend = 0f;
        return src;
    }

    public void PlayOneShot(AudioClip clip, SEChannel ch = SEChannel.Auto, float vol = 1f)
    {
        if (clip == null) return;

        AudioSource target = null;
        switch (ch)
        {
            case SEChannel.A:   target = sfxSourceA; break;
            case SEChannel.B:   target = sfxSourceB; break;
            case SEChannel.Auto:
                // シンプルにAを優先。必要なら空いている方を選ぶロジックに変更可
                target = sfxSourceA != null ? sfxSourceA : sfxSourceB;
                break;
        }
        if (target == null) return;
        target.PlayOneShot(clip, Mathf.Clamp01(Volume * vol));
    }

    // 便利メソッド（既定のルーティング）
    public void PlayButton() => PlayOneShot(buttonClickClip, SEChannel.A);
    public void PlayPanel()  => PlayOneShot(panelClickClip,  SEChannel.B);
    public void PlayClear()  => PlayOneShot(stageClearClip,  SEChannel.B);
}
