using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class ButtonClickSE : MonoBehaviour
{
    private Button btn;

    void Awake()
    {
        btn = GetComponent<Button>();
    }

    void OnEnable()
    {
        if (btn != null) btn.onClick.AddListener(OnClicked);
    }

    void OnDisable()
    {
        if (btn != null) btn.onClick.RemoveListener(OnClicked);
    }

    private void OnClicked()
    {
        if (SoundManager.Instance != null)
            SoundManager.Instance.PlayButtonClick();
    }
}
