using UnityEngine;
using TMPro;

/// <summary>
/// たてよこアイテムの現在パターンを表示するだけの軽量HUD。
/// GameManager の公開プロパティを読むだけ（イベント不要）。
/// </summary>
public class FlipPatternIndicator : MonoBehaviour
{
    [Header("参照")]
    [Tooltip("表示先の TextMeshProUGUI を割り当ててください")]
    public TextMeshProUGUI targetText;
    [Tooltip("未設定なら自動で GameManager.Instance を探します")]
    public GameManager gameManager;

    [Header("表示文字（Inspectorで自由に差し替え可能）")]
    public string horizontalText = "□□□";   // 横(1x3)
    public string verticalText   = "□\n□\n□"; // 縦(3x1)
    public string inactiveText   = "";        // 非表示にしたいなら空文字

    [Header("オプション")]
    [Tooltip("未発動時はオブジェクト自体を隠す")]
    public bool hideWhenInactive = false;

    // キャッシュして無駄な更新を減らす
    private int _prevRemain = int.MinValue;
    private FlipPattern _prevPattern = (FlipPattern)(-1);

    void Reset()
    {
        if (!targetText) targetText = GetComponentInChildren<TextMeshProUGUI>();
    }

    void Update()
    {
        if (gameManager == null) gameManager = GameManager.Instance;
        if (!targetText || gameManager == null) return;

        int remain = gameManager.ItemRemainingTurns;            // 残り手数
        FlipPattern patt = gameManager.CurrentFlipPatternPublic; // 現在のパターン（未発動なら Cross）

        if (remain == _prevRemain && patt == _prevPattern) return; // 変化なし

        _prevRemain = remain;
        _prevPattern = patt;

        if (remain <= 0 || patt == FlipPattern.Cross)
        {
            targetText.text = inactiveText;
            if (hideWhenInactive) targetText.gameObject.SetActive(false);
        }
        else
        {
            if (hideWhenInactive && !targetText.gameObject.activeSelf)
                targetText.gameObject.SetActive(true);

            switch (patt)
            {
                case FlipPattern.H1x3: targetText.text = horizontalText; break;
                case FlipPattern.V3x1: targetText.text = verticalText;   break;
                default:               targetText.text = inactiveText;    break;
            }
        }
    }
}
