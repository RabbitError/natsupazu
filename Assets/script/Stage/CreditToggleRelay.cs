using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ボタン本体にアタッチするだけで、押下時に CreditManager へ通知するリレー。
/// インスペクタの OnClick 設定は不要（コードで自動登録）
/// </summary>
[RequireComponent(typeof(Button))]
public class CreditToggleRelay : MonoBehaviour
{
    [Header("通知先（未設定なら自動探索）")]
    public CreditManager target;

    [Header("（任意）SE 再生")]
    public bool playSEOnClick = true;

    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();

        // 未設定なら自動探索（シーンに1つ想定）
        if (target == null)
        {
            target = FindObjectOfType<CreditManager>();
            if (target == null)
            {
                Debug.LogWarning("[CreditToggleRelay] CreditManager が見つかりません。target を割り当てるか、シーンに配置してください。", this);
            }
        }
    }

    private void OnEnable()
    {
        if (button != null) button.onClick.AddListener(OnPressed);
    }

    private void OnDisable()
    {
        if (button != null) button.onClick.RemoveListener(OnPressed);
    }

    private void OnPressed()
    {
        // SE（任意）
        if (playSEOnClick && SEManager.Instance != null)
            SEManager.Instance.PlayButton();

        if (target != null)
        {
            target.ToggleCreditPanel();
        }
        else
        {
            Debug.LogWarning("[CreditToggleRelay] target が未設定です。", this);
        }
    }
}
