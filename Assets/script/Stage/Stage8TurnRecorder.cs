using UnityEngine;

/// <summary>
/// ステージ8のターン数を記録・永続化（PlayerPrefs）する補完専用マネージャ。
/// ゲーム全体で1つだけ存在（DontDestroyOnLoad）。
/// 
/// 使い方：
/// 1) シーン内のどこかにアタッチ（空の GameObject でもOK）
/// 2) GameManager から以下の2か所で通知するだけ
///    - CountMove() の最後： Stage8TurnRecorder.NotifyMoveCount(currentStage, moveCount);
///    - OnStageClear() の最初： Stage8TurnRecorder.NotifyStageCleared(currentStage, moveCount);
/// 
/// 取得：
///   Stage8TurnRecorder.GetLastTurns();  // 最後にクリアした時のターン
///   Stage8TurnRecorder.GetBestTurns();  // ベスト（少ない方を採用）
/// </summary>
public class Stage8TurnRecorder : MonoBehaviour
{
    public static Stage8TurnRecorder Instance { get; private set; }

    // PlayerPrefsキー
    private const string KEY_LAST = "S8_LastTurns";
    private const string KEY_BEST = "S8_BestTurns";

    // メモリ上のキャッシュ
    private int lastTurns = -1;  // 直近クリア時のターン（未記録=-1）
    private int bestTurns = -1;  // ベスト（少ないほど良い。未記録=-1）

    // 進行中のカウント（ステージ8プレイ中のみ更新）
    private int currentTurns = 0;

    private void Awake()
    {
        // シングルトン
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // 保存値を読み込み
        lastTurns = PlayerPrefs.GetInt(KEY_LAST, -1);
        bestTurns = PlayerPrefs.GetInt(KEY_BEST, -1);
    }

    /// <summary>
    /// 毎手の更新通知（GameManager.CountMove の最後で呼ぶ）
    /// </summary>
    public static void NotifyMoveCount(int stage, int moveCount)
    {
        if (Instance == null) return;
        if (stage != 8) return; // ステージ8以外は無視

        Instance.currentTurns = moveCount;
    }

    /// <summary>
    /// クリア通知（GameManager.OnStageClear の冒頭で呼ぶ）
    /// </summary>
    public static void NotifyStageCleared(int stage, int moveCountAtClear)
    {
        if (Instance == null) return;
        if (stage != 8) return;

        // 最終ターン確定
        Instance.lastTurns = moveCountAtClear;
        PlayerPrefs.SetInt(KEY_LAST, Instance.lastTurns);

        // ベスト更新（小さい方を採用／初回はそのまま採用）
        if (Instance.bestTurns < 0 || moveCountAtClear < Instance.bestTurns)
        {
            Instance.bestTurns = moveCountAtClear;
            PlayerPrefs.SetInt(KEY_BEST, Instance.bestTurns);
        }
        PlayerPrefs.Save();
    }

    /// <summary>最後にクリアした時のターン数（未記録なら -1）</summary>
    public static int GetLastTurns() => Instance != null ? Instance.lastTurns : -1;

    /// <summary>ベストターン（未記録なら -1）</summary>
    public static int GetBestTurns() => Instance != null ? Instance.bestTurns : -1;

    /// <summary>保存を全消去（必要ならデバッグ用に）</summary>
    public static void ClearSaves()
    {
        if (Instance == null) return;
        Instance.lastTurns = -1;
        Instance.bestTurns = -1;
        PlayerPrefs.DeleteKey(KEY_LAST);
        PlayerPrefs.DeleteKey(KEY_BEST);
        PlayerPrefs.Save();
    }
}