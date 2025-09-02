using UnityEngine;

/// <summary>
/// このスクリプトがアタッチされたUI要素を、その親Canvas内で最も奥に表示するようにします。
/// </summary>
public class BringToFront : MonoBehaviour
{
    /// <summary>
    /// UI要素をクリックしたときに呼び出されるメソッド。
    /// OnClickイベントなどでこのメソッドを呼び出すように設定してください。
    /// </summary>
    public void OnClickBringToFront()
    {
        // このコンポーネントがアタッチされているGameObjectのRectTransformを取得
        RectTransform rectTransform = GetComponent<RectTransform>();
        
        // RectTransformが取得できたか確認
        if (rectTransform != null)
        {
            // 親のCanvas内での表示順を最初に設定することで、最も奥に表示される
            rectTransform.SetAsFirstSibling();
            Debug.Log($"{gameObject.name} を最奥に表示しました。");
        }
        else
        {
            Debug.LogWarning("RectTransform が見つかりませんでした。このスクリプトはUI要素にアタッチしてください。");
        }
    }
}
