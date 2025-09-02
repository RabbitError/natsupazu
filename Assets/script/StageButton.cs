using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class StageButton : MonoBehaviour
{
    [Header("共通")]
    public Button button;
    public TextMeshProUGUI label;

    [Header("用途切替")]
    public bool isItemButton = false;      // true=アイテム発動ボタン / false=ステージ選択ボタン

    [Header("ステージ選択用")]
    public int stageNumber = 0;            // ステージ選択に使う番号

    [Header("アイテム用（任意）")]
    public string itemLabel = "X形反転(4手)"; // ボタン表示用ラベル

    // ---- デバッグ：Pキー多重実行ガード ----
    private static float s_lastUnlockAt = -999f;

    void Reset()
    {
        button = GetComponent<Button>();
        label  = GetComponentInChildren<TextMeshProUGUI>();
    }

    void Awake()
    {
        if (button == null) button = GetComponent<Button>();
        if (label  == null) label  = GetComponentInChildren<TextMeshProUGUI>();
    }

    void Start()
    {
        SetupButton();
    }

    void Update()
    {
        // デバッグ解放：Pキーで全ステージ開放
        // if (!isItemButton && Input.GetKeyDown(KeyCode.P))
        // {
        //     // 多重発火ガード（複数の StageButton が同フレームで拾うのを防ぐ）
        //     if (Time.unscaledTime - s_lastUnlockAt > 0.2f)
        //     {
        //         s_lastUnlockAt = Time.unscaledTime;

        //         // 充分大きい値を入れて“全開放”
        //         PlayerPrefs.SetInt("StageCleared", 999);
        //         Debug.Log("[StageButton] Debug unlock: 全ステージを開放しました (StageCleared=999)");

        //         // シーン内の全 StageButton を即時更新
        //         RefreshAllButtonsInScene();
        //     }
        // }
    }

    // ---------- 初期セットアップ ----------
    private void SetupButton()
    {
        if (button == null)
        {
            Debug.LogError("[StageButton] Button コンポーネントが見つかりません。");
            return;
        }

        button.onClick.RemoveAllListeners();

        if (isItemButton)
        {
            // ========== アイテム発動ボタン ==========
            if (label != null) label.text = itemLabel;
            button.onClick.AddListener(OnItemButtonClicked);
        }
        else
        {
            // ========== ステージ選択ボタン ==========
            ApplyStageInteractable();
        }
    }

    // “ステージ選択ボタン”の見た目・押下可否を現在の解放状況から反映
    private void ApplyStageInteractable()
    {
        if (label != null && stageNumber > 0)
            label.text = stageNumber.ToString();

        button.onClick.RemoveAllListeners();

        if (stageNumber <= 0)
        {
            Debug.LogWarning("[StageButton] ステージ番号が設定されていません。");
            button.interactable = false;
            return;
        }

        int clearedStage = PlayerPrefs.GetInt("StageCleared", 1);
        if (stageNumber > clearedStage)
        {
            button.interactable = false;
        }
        else
        {
            button.interactable = true;
            button.onClick.AddListener(() => LoadStage(stageNumber));
        }
    }

    private static void RefreshAllButtonsInScene()
    {
        var all = FindObjectsOfType<StageButton>(true);
        foreach (var b in all)
        {
            if (!b.isItemButton)
                b.ApplyStageInteractable();
        }
    }

    // --------- アイテム発動側 ---------
    private void OnItemButtonClicked()
    {
        if (GameManager.Instance == null)
        {
            Debug.LogError("[StageButton] GameManager.Instance が見つかりません。MainScene で GameManager を配置してください。");
            return;
        }

        bool ok = GameManager.Instance.ActivateFlipPatternItem();
        if (!ok)
        {
            Debug.LogWarning("[StageButton] アイテムは現在発動できません（既に適用中/残り手数あり）。");
        }
    }

    // --------- ステージ遷移側 ---------
    private void LoadStage(int stage)
    {
        PlayerPrefs.SetInt("SelectedStage", stage); // 後でGameManagerが読み取る用
        SceneManager.LoadScene("MainScene");
    }
}
