using UnityEngine;
using DG.Tweening; // DOTweenを使うために必要

public class TweeningObject : MonoBehaviour
{
    // === インスペクターで設定する公開変数 ===
    
    [Header("アニメーション設定")]
    [Tooltip("揺らす距離")]
    public float moveDistance = 0.5f;

    [Tooltip("一方向の揺れの時間")]
    public float moveDuration = 1.0f;

    [Tooltip("揺れの間隔（ポーズ時間）")]
    public float pauseDuration = 0.5f;

    [Tooltip("揺れを繰り返す回数。-1で無限ループ")]
    public int loopCount = -1;

    // === プライベート変数 ===
    private Sequence mySequence;
    private Vector3 originalPosition;

    void Start()
    {
        // 最初の位置を保存
        originalPosition = transform.position;

        // アニメーションを開始
        StartUpAndDownTween();
    }

    void OnDisable()
    {
        // オブジェクトが無効になったときにシーケンスを安全に停止
        if (mySequence != null)
        {
            mySequence.Kill();
        }
    }

    /// <summary>
    /// 上下に揺れるアニメーションを作成し、再生します。
    /// </summary>
    private void StartUpAndDownTween()
    {
        // DOTweenのシーケンスを作成
        mySequence = DOTween.Sequence();

        // 1. 上に移動するアニメーションを追加
        mySequence.Append(transform.DOMoveY(originalPosition.y + moveDistance, moveDuration));

        // 2. 一定時間待機するポーズを追加
        mySequence.AppendInterval(pauseDuration);

        // 3. 下に移動するアニメーションを追加（元の位置に戻る）
        mySequence.Append(transform.DOMoveY(originalPosition.y, moveDuration));

        // 4. 一定時間待機するポーズを追加
        mySequence.AppendInterval(pauseDuration);
        
        // 5. シーケンス全体をループ
        mySequence.SetLoops(loopCount, LoopType.Restart);
    }
}