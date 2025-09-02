using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// BGM/SE スライダーを AudioManager / SEManager と双方向連携。
/// </summary>
public class AudioSettingsUI : MonoBehaviour
{
    [Header("Sliders (0〜1)")]
    public Slider bgmSlider;   // 上：BGM
    public Slider seSlider;    // 下：SE（A/B 両方に反映）

    [Header("初期値（PlayerPrefs 未保存時）")]
    [Range(0f,1f)] public float defaultBGM = 1f;
    [Range(0f,1f)] public float defaultSE  = 1f;

    bool wired;

    void Start()
    {
        float bgm = PlayerPrefs.GetFloat("vol_bgm", defaultBGM);
        float se  = PlayerPrefs.GetFloat("vol_se",  defaultSE);

        if (bgmSlider != null) { bgmSlider.minValue = 0; bgmSlider.maxValue = 1; bgmSlider.wholeNumbers = false; bgmSlider.SetValueWithoutNotify(bgm); }
        if (seSlider  != null) { seSlider.minValue  = 0; seSlider.maxValue  = 1; seSlider.wholeNumbers  = false; seSlider.SetValueWithoutNotify(se); }

        if (AudioManager.Instance != null) AudioManager.Instance.SetBGMVolume(bgm);
        if (SEManager.Instance     != null) SEManager.Instance.Volume = se;

        Wire();
    }

    void OnEnable()  => Wire();
    void OnDisable() => Unwire();

    void Wire()
    {
        if (wired) return;
        if (bgmSlider) bgmSlider.onValueChanged.AddListener(OnBgmChanged);
        if (seSlider)  seSlider.onValueChanged.AddListener(OnSeChanged);
        wired = true;
    }
    void Unwire()
    {
        if (!wired) return;
        if (bgmSlider) bgmSlider.onValueChanged.RemoveListener(OnBgmChanged);
        if (seSlider)  seSlider.onValueChanged.RemoveListener(OnSeChanged);
        wired = false;
    }

    void OnBgmChanged(float v)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.SetBGMVolume(v);
    }

    void OnSeChanged(float v)
    {
        if (SEManager.Instance != null) SEManager.Instance.Volume = v; // A/B 両方へ反映
    }
}
