using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class UndoButtonHandler : MonoBehaviour
{
    [Header("参照")]
    public GameManager gameManager;          // 未設定なら起動時に自動で探します
    private Button btn;

    [Header("クールタイム設定")]
    [Tooltip("押してから再び押せるようになるまでの秒数")]
    public float cooldownSeconds = 0.5f;

    private bool cooling = false;

    void Awake()
    {
        btn = GetComponent<Button>();
        if (gameManager == null) gameManager = GameManager.Instance;
    }

    void Start()
    {
        if (btn != null)
            btn.onClick.AddListener(UndoAction);
    }

    private void UndoAction()
    {
        if (cooling) return;                         // クールタイム中は無視
        if (gameManager == null) gameManager = GameManager.Instance;
        if (gameManager == null) return;

        gameManager.UndoLastFlip();

        // クールダウン開始（ボタンを一時的に押せなくする）
        StartCoroutine(Cooldown());
    }

    private IEnumerator Cooldown()
    {
        cooling = true;
        if (btn != null) btn.interactable = false;
        yield return new WaitForSeconds(cooldownSeconds);
        if (btn != null) btn.interactable = true;
        cooling = false;
    }
}
