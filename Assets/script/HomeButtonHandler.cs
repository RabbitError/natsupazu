using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class HomeButtonHandler : MonoBehaviour
{
    void Start()
    {
        var btn = GetComponent<Button>();
        if (btn != null) btn.onClick.AddListener(OnClick);
    }

    private void OnClick()
    {
        // ★ ボタンSE
        if (SEManager.Instance != null) SEManager.Instance.PlayButton();

        // カーテン無しで即座に遷移
        SceneManager.LoadScene("Stage List");
    }
}
