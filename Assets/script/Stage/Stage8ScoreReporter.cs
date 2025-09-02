using UnityEngine;
using unityroom.Api;  // ← 必須

/// <summary>
/// ステージ8をクリアしたとき、ターン数（moveCount）を unityroom のスコアボードに送信します。
/// GameManager からの StageCleared(stage, moveCount) イベントを購読します。
/// </summary>
public class Stage8ScoreReporter : MonoBehaviour
{
    [Header("unityroom スコアボード設定")]
    [Tooltip("unityroom の『スコアボードNo』")]
    public int scoreboardId = 1;

    [Tooltip("整数で送りたい場合はオン（true = 小数点を丸めて整数に）")]
    public bool sendAsInteger = true;

    private void OnEnable()
    {
        GameManager.StageCleared += HandleStageCleared;
    }

    private void OnDisable()
    {
        GameManager.StageCleared -= HandleStageCleared;
    }

    /// <summary>
    /// GameManager から呼ばれる。ステージ8だけ送信。
    /// </summary>
    private void HandleStageCleared(int stage, int moveCount)
    {
        if (stage != 8) return;

        // 送信値を作成
        float score = sendAsInteger ? Mathf.Round(moveCount) : moveCount;

        if (UnityroomApiClient.Instance == null)
        {
            Debug.LogWarning("[Stage8ScoreReporter] UnityroomApiClient.Instance が見つかりません。送信できません。");
            return;
        }

        // 送信前ログ
        Debug.Log($"[Stage8ScoreReporter] ステージ8クリアを検知。ターン数 {moveCount} をスコアボード {scoreboardId} に送信します…");

        try
        {
            // 送信
            UnityroomApiClient.Instance.SendScore(scoreboardId, score, ScoreboardWriteMode.Always);

            // 送信要求を出したことが分かるログ
            Debug.Log($"[Stage8ScoreReporter] SendScore 完了（scoreboardId={scoreboardId}, score={score}）。");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[Stage8ScoreReporter] 送信に失敗: {e}");
        }
    }
}
