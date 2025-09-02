using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class Hide : MonoBehaviour
{
    [Header("画面を覆うカーテン(RectTransform)")]
    public RectTransform curtain;

    [Header("アニメーション")]
    public float startPosition = -700f;  // 左端（開始/戻り）
    public float endPosition   =  700f;  // 右側（覆う位置）
    public float duration = 0.5f;        // 片道時間
    public bool bringToFrontOnPlay = true; // 再生時に最前面へ

    public bool IsPlaying { get; private set; }

    void Awake()
    {
        if (curtain == null)
        {
            var rtSelf = GetComponent<RectTransform>();
            if (rtSelf != null && GetComponent<Image>() != null) curtain = rtSelf;
            if (curtain == null)
            {
                var childImg = GetComponentInChildren<Image>(true);
                if (childImg != null) curtain = childImg.rectTransform;
            }
        }

        if (curtain == null)
        {
            Debug.LogError("[Hide] curtain が未設定です。Image(またはRectTransform)を割り当ててください。", this);
        }
    }

    void Start() => ResetToStartPosition();

    private void ResetToStartPosition()
    {
        if (curtain == null) return;
        var y = curtain.anchoredPosition.y;
        curtain.localScale = Vector3.one;
        curtain.localRotation = Quaternion.identity;
        curtain.anchoredPosition = new Vector2(startPosition, y);
    }

    /// <summary>往復（覆って戻す）だけ</summary>
    public void PlayCurtain()
    {
        if (IsPlaying || curtain == null) { Debug.LogWarning("[Hide] 再生できません。", this); return; }
        IsPlaying = true;
        if (bringToFrontOnPlay) curtain.SetAsLastSibling();
        ResetToStartPosition();
        if (!curtain.gameObject.activeSelf) curtain.gameObject.SetActive(true);
        curtain.DOKill();

        Sequence seq = DOTween.Sequence();
        seq.Append(curtain.DOAnchorPosX(endPosition, duration).SetEase(Ease.OutSine));
        seq.AppendInterval(0.02f);
        seq.Append(curtain.DOAnchorPosX(startPosition, duration).SetEase(Ease.InSine));
        seq.OnComplete(() => { IsPlaying = false; ResetToStartPosition(); });
    }

    /// <summary>覆う→(midAction)→少し待って→戻す</summary>
    public void PlayWith(Action midAction)
    {
        if (IsPlaying || curtain == null) { midAction?.Invoke(); return; }
        IsPlaying = true;

        if (bringToFrontOnPlay) curtain.SetAsLastSibling();
        ResetToStartPosition();
        if (!curtain.gameObject.activeSelf) curtain.gameObject.SetActive(true);
        curtain.DOKill();

        Sequence seq = DOTween.Sequence();
        seq.Append(curtain.DOAnchorPosX(endPosition, duration).SetEase(Ease.OutSine));
        seq.AppendCallback(() => midAction?.Invoke());
        seq.AppendInterval(0.15f); // シーン/初期化の安定待ち
        seq.Append(curtain.DOAnchorPosX(startPosition, duration).SetEase(Ease.InSine));
        seq.OnComplete(() => { IsPlaying = false; ResetToStartPosition(); });
    }
}
