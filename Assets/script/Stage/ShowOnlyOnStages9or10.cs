using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShowOnlyOnStages9or10 : MonoBehaviour
{
    [Header("表示条件")]
    [Tooltip("true: ステージが 9 or 10 のときだけ表示")]
    public bool onlyStages9or10 = true;

    [Header("表示/非表示のやり方")]
    [Tooltip("true: GameObject を SetActive で切替 / false: Renderer や Graphic の有効無効で切替")]
    public bool hideByDeactivating = false;

    [Tooltip("子オブジェクトにも適用（hideByDeactivating=false のときに有効）")]
    public bool includeChildren = true;

    [Header("デバッグ")]
    public bool logDecision = false;

    // キャッシュ
    Renderer[] renderers;
    Graphic[]  graphics;
    TextMeshProUGUI[] tmps;

    void Awake()
    {
        CacheTargets();
    }

    void OnEnable()
    {
        // 破棄→再生成のケースに備えて毎回キャッシュを更新
        CacheTargets();

        // すぐ一度判定
        RefreshVisibility();

        // ステージ確定後にも判定し直す
        GameManager.StageLoaded += OnStageLoaded;
    }

    void OnDisable()
    {
        GameManager.StageLoaded -= OnStageLoaded;
    }

    void OnDestroy()
    {
        // シーン破棄時に呼ばれる。ここでも確実に解除（二重解除OK）
        GameManager.StageLoaded -= OnStageLoaded;
    }

    void OnStageLoaded()
    {
        // 破棄済みなら何もしない（Destroy 後の幽霊参照対策）
        if (!this || this.gameObject == null) return;
        RefreshVisibility();
    }

    void RefreshVisibility()
    {
        // 念のためのガード
        if (!this || gameObject == null) return;

        int stage = GetCurrentStageNumber();
        bool shouldShow = ShouldShow(stage);

        if (logDecision)
            Debug.Log($"[ShowOnlyOnStages9or10] stage={stage}, show={shouldShow}", this);

        ApplyVisible(shouldShow);
    }

    bool ShouldShow(int stage)
    {
        if (!onlyStages9or10) return true;
        return stage == 9 || stage == 10;
    }

    int GetCurrentStageNumber()
    {
        if (GameManager.Instance != null)
            return GameManager.Instance.currentStage;

        if (PlayerPrefs.HasKey("SelectedStage"))
            return PlayerPrefs.GetInt("SelectedStage", -1);

        // 不明：StageLoaded が来たときに再評価される
        return -1;
    }

    void ApplyVisible(bool show)
    {
        // 破棄済みガード
        if (!this || gameObject == null) return;

        if (hideByDeactivating)
        {
            // SetActive(false) によって OnDisable が走り、購読解除される
            gameObject.SetActive(show);
            return;
        }

        if (renderers != null)
            foreach (var r in renderers)
                if (r) r.enabled = show;

        if (graphics != null)
            foreach (var g in graphics)
                if (g) g.enabled = show;

        if (tmps != null)
            foreach (var t in tmps)
                if (t) t.enabled = show;
    }

    void CacheTargets()
    {
        if (hideByDeactivating) return; // SetActive 切替時は配列不要

        renderers = includeChildren ? GetComponentsInChildren<Renderer>(true)
                                    : GetComponents<Renderer>();

        graphics  = includeChildren ? GetComponentsInChildren<Graphic>(true)
                                    : GetComponents<Graphic>();

        tmps      = includeChildren ? GetComponentsInChildren<TextMeshProUGUI>(true)
                                    : GetComponents<TextMeshProUGUI>();
    }
}
