using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class RestartButtonHandler : MonoBehaviour
{
    [Header("カーテン演出（任意）")]
    public Hide hideComponent;                 // MainScene に置いてある Hide

    [Header("リセットまでの待ち時間(秒)")]
    public float resetDelay = 1f;

    [Header("再読み込み後のロック時間(秒)")]
    public float postReloadLockSeconds = 0.5f; // ←ご要望

    private Button _btn;

    void Awake()
    {
        _btn = GetComponent<Button>();
        if (_btn != null) _btn.onClick.AddListener(OnClick);

        if (hideComponent == null) hideComponent = FindObjectOfType<Hide>();
    }

    void OnEnable()
    {
        GameManager.StageLoaded += OnStageLoaded;
    }

    void OnDisable()
    {
        GameManager.StageLoaded -= OnStageLoaded;
        if (_btn != null) _btn.onClick.RemoveListener(OnClick);
    }

    private void OnClick()
    {
        if (_btn != null) _btn.interactable = false;  // 連打防止：押した瞬間から無効

        // やり直し時にも拍手SEを鳴らす（仕様）
        if (SEManager.Instance != null) SEManager.Instance.PlayClear();

        // 既存挙動：カーテン演出と再読み込み
        if (hideComponent != null) hideComponent.PlayCurtain();
        StartCoroutine(ResetAfterDelay());
    }

    private IEnumerator ResetAfterDelay()
    {
        yield return new WaitForSeconds(resetDelay);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.LoadCurrentStage();  // 現在ステージを再読み込み（StageLoaded が発火）
        }
        else
        {
            Debug.LogWarning("[RestartButtonHandler] GameManager.Instance が見つかりません。");
            // 念のため、ボタンを復帰させておく
            if (_btn != null) _btn.interactable = true;
        }
    }

    // GameManager からの読み込み完了通知
    private void OnStageLoaded()
    {
        // 読み込み“後”さらに 0.5 秒押せないようにする
        StartCoroutine(UnlockAfter(postReloadLockSeconds));
    }

    private IEnumerator UnlockAfter(float t)
    {
        yield return new WaitForSeconds(t);
        if (_btn != null) _btn.interactable = true;
    }
}
