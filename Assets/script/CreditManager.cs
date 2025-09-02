using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// クレジットパネルの表示・非表示を管理するクラス。
/// ※この版では OnClick の設定は不要。外部（CreditToggleRelay）から呼ばれます。
/// </summary>
public class CreditManager : MonoBehaviour
{
    [Header("UI Elements")]
    [Tooltip("クレジットパネルをここに割り当てます")]
    public GameObject creditPanel;

    [Tooltip("（任意）初期状態で表示にするなら true")]
    public bool showOnStart = false;

    private void Start()
    {
        if (creditPanel != null)
        {
            creditPanel.SetActive(showOnStart);
        }
        else
        {
            Debug.LogWarning("[CreditManager] creditPanel が未割り当てです。", this);
        }
    }

    /// <summary>外部から呼んでパネルの表示をトグル。</summary>
    public void ToggleCreditPanel()
    {
        if (creditPanel == null)
        {
            Debug.LogWarning("[CreditManager] creditPanel が未割り当てです。", this);
            return;
        }
        creditPanel.SetActive(!creditPanel.activeSelf);
    }

    /// <summary>明示的に表示。</summary>
    public void ShowCreditPanel()
    {
        if (creditPanel == null) return;
        creditPanel.SetActive(true);
    }

    /// <summary>明示的に非表示。</summary>
    public void HideCreditPanel()
    {
        if (creditPanel == null) return;
        creditPanel.SetActive(false);
    }
}
