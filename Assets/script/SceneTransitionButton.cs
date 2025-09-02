using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneTransitionButton : MonoBehaviour
{
    public string targetSceneName = "MainScene"; // 遷移先のシーン名
    private Button button;

    void Start()
    {
        button = GetComponent<Button>();
        if (button != null)
        {
            button.onClick.AddListener(OnButtonClicked);
        }
        else
        {
            Debug.LogError("Button component not found on this GameObject.");
        }
    }

    void OnButtonClicked()
    {
        Debug.Log("Skip button clicked, loading scene: " + targetSceneName);
        SceneManager.LoadScene(targetSceneName);
    }
}
