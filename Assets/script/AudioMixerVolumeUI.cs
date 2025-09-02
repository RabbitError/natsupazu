using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

/// <summary>
/// AudioMixer の公開パラメータ(BGMVol / SEVol)を
/// 2本のスライダーでコントロールします。
/// </summary>
public class AudioMixerVolumeUI : MonoBehaviour
{
    [Header("Mixer & Exposed Params")]
    public AudioMixer mixer;         // .mixer アセット
    public string bgmParam = "BGMVol";
    public string seParam  = "SEVol";

    [Header("Sliders (0..1)")]
    public Slider bgmSlider;         // 上：BGM
    public Slider seSlider;          // 下：SE

    [Header("dB Range")]
    public float minDb = -80f;       // 無音
    public float maxDb = 0f;         // フル

    void Awake()
    {
        if (bgmSlider) bgmSlider.onValueChanged.AddListener(SetBgm);
        if (seSlider)  seSlider.onValueChanged.AddListener(SetSe);
    }

    void Start()
    {
        // Mixerの現在値→スライダー初期値へ反映
        float db;
        if (mixer && bgmSlider && mixer.GetFloat(bgmParam, out db))
            bgmSlider.SetValueWithoutNotify(FromDb(db));
        if (mixer && seSlider && mixer.GetFloat(seParam, out db))
            seSlider.SetValueWithoutNotify(FromDb(db));
    }

    public void SetBgm(float t)
    {
        if (!mixer) return;
        mixer.SetFloat(bgmParam, ToDb(t));
    }

    public void SetSe(float t)
    {
        if (!mixer) return;
        mixer.SetFloat(seParam, ToDb(t));
    }

    // 0..1 → dB
    float ToDb(float t) => Mathf.Lerp(minDb, maxDb, Mathf.Clamp01(t));
    // dB → 0..1
    float FromDb(float db) => Mathf.InverseLerp(minDb, maxDb, Mathf.Clamp(db, minDb, maxDb));
}
