// TutorialMessages.cs（MonoBehaviour版：アタッチ可能）
using UnityEngine;
using System.Collections.Generic;

public class TutorialMessages : MonoBehaviour
{
    [Header("このゲームのクリア目標")]
    public string goalMessage = "このゲームの目標は、全てのパネルを左のパネルと同じ状態にすることだよ！";

    [Header("パネルの基本操作")]
    public string basicOperationMessage = "パネルをクリックすると、そのパネルと隣接するパネルが反転するんだ。";

    [Header("ステージギミック（連動パネル）")]
    public string linkedPanelMessage = "このステージには、連動パネルというギミックがあるよ。パネルを直接クリックすると、離れた場所にある連動パネルも一緒に反転するんだ。";

    [Header("アイテムの説明")]
    public string itemMessage = "このアイテムボタンを押すと、4ターンだけ反転パターンが変化するよ！『1×3（横）』→『3×1（縦）』→『1×3（横）』→『3×1（縦）』の順で反転するんだ。";

    [Header("チュートリアルクリア時のメッセージ")]
    public string clearMessage = "おめでとう！チュートリアルをクリアしました。";

    [Header("プレイ誘導メッセージ")]
    public string playInductionMessage = "基本操作はわかったかな？それでは、実際にパネルをクリックして試してみよう！";

    [Header("各クリックに対応するメッセージ")]
    public List<string> stepMessages = new List<string>
    {
        "光っているパネルを押してみよう。",
        "素晴らしい！次はパネルの連動です。連動しているパネルをクリックしてください。",
        "連動パネルもうまく使って、全てのパネルをひっくり返しましょう！",
    };
}
