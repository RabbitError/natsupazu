using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DG.Tweening;

public class CurtainController : MonoBehaviour
{
    public static CurtainController Instance { get; private set; }

    [Header("必須: 画面を覆うイメージ(RectTransform)")]
    public RectTransform curtain;

    [Header("座標・時間")]
    public float startX = -1350f;
    public float endX   =  270f;
    public float closeDuration = 0.7f;
    public float openDuration  = 0.7f;

    [Header("挙動")]
    public bool bringToFrontOnPlay = true;
    public bool autoPlayOnSceneLoaded = false;

    [Header("表示設定")]
    [Tooltip("起動時から見た目を完全に消す（透明＆クリック貫通）")]
    public bool startInvisible = true;
    [Tooltip("透明時もクリックをブロックするならON（通常はOFF推奨）")]
    public bool blockRaycastWhenInvisible = false;

    private bool busy = false;
    private Image curtainImage; // 便宜用

    // ===== 自己ブート =====
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap() => EnsureInstance();

    private static void EnsureInstance()
    {
        if (Instance != null) return;

        var existing = FindObjectOfType<CurtainController>(true);
        if (existing != null)
        {
            Instance = existing;
            if (Instance.curtain == null)
            {
                var img = Instance.GetComponentInChildren<Image>(true);
                if (img != null) Instance.curtain = img.rectTransform;
            }
            DontDestroyOnLoad(Instance.gameObject);
            Instance.InitializeImage();
            Instance.ResetToStart();
            return;
        }

        // 自動生成（Canvas + Image）
        var root = new GameObject("[CurtainController_Auto]");
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        root.AddComponent<CanvasScaler>();
        root.AddComponent<GraphicRaycaster>();

        var imgGo = new GameObject("Curtain");
        imgGo.transform.SetParent(root.transform, false);
        var image = imgGo.AddComponent<Image>();
        // 生成直後の色は透明（黒が嫌ならここで 0 にしておく）
        image.color = new Color(0f, 0f, 0f, 0f);
        image.raycastTarget = false;

        var rt = image.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Instance = root.AddComponent<CurtainController>();
        Instance.curtain = rt;

        DontDestroyOnLoad(root);
        Instance.InitializeImage();
        Instance.ResetToStart();
    }

    private void InitializeImage()
    {
        if (curtain != null)
            curtainImage = curtain.GetComponent<Image>();

        if (curtainImage != null && startInvisible)
        {
            // 完全透明＆クリック貫通
            var c = curtainImage.color; c.a = 0f; curtainImage.color = c;
            curtainImage.raycastTarget = blockRaycastWhenInvisible;
        }
    }

    // ===== Unity lifecycle =====
    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (curtain == null)
        {
            var img = GetComponentInChildren<Image>(true);
            if (img != null) curtain = img.rectTransform;
        }
        InitializeImage();
        ResetToStart();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        if (autoPlayOnSceneLoaded) Open();
    }

    // ===== ユーティリティ =====
    private void ResetToStart()
    {
        if (curtain == null) return;
        curtain.DOKill();
        curtain.localScale = Vector3.one;
        curtain.localRotation = Quaternion.identity;
        var pos = curtain.anchoredPosition;
        curtain.anchoredPosition = new Vector2(startX, pos.y);
        if (!curtain.gameObject.activeSelf) curtain.gameObject.SetActive(true);
    }

    private void BringToFrontIfNeeded()
    {
        if (curtain != null && bringToFrontOnPlay)
            curtain.SetAsLastSibling();
    }

    // ===== 公開API =====
    public static void Play()
    {
        EnsureInstance();
        if (Instance == null) return;
        Instance.StartCoroutine(Instance.CoPlayOnce(null));
    }

    // シーン遷移はカーテン無しで直接ロード
    public static void TransitionTo(string sceneName, float extraDelayBeforeOpen = 0f)
    {
        EnsureInstance();
        SceneManager.LoadScene(sceneName);
    }

    public void Close(Action onClosed = null)
    {
        if (curtain == null) { onClosed?.Invoke(); return; }
        StartCoroutine(CoClose(onClosed));
    }

    public void Open()
    {
        if (curtain == null) return;
        StartCoroutine(CoOpen());
    }

    // ===== 内部コルーチン =====
    private IEnumerator CoPlayOnce(Action onMiddle)
    {
        if (busy || curtain == null) yield break;
        busy = true;

        BringToFrontIfNeeded();
        ResetToStart();

        // 可視化したくない場合でも座標アニメだけは動くが、画像が透明なので見えません
        yield return curtain.DOAnchorPosX(endX, closeDuration).SetEase(Ease.OutSine).WaitForCompletion();

        onMiddle?.Invoke();
        yield return null;

        yield return curtain.DOAnchorPosX(startX, openDuration).SetEase(Ease.InSine).WaitForCompletion();

        ResetToStart();
        busy = false;
    }

    private IEnumerator CoClose(Action onClosed)
    {
        BringToFrontIfNeeded();
        ResetToStart();
        yield return curtain.DOAnchorPosX(endX, closeDuration).SetEase(Ease.OutSine).WaitForCompletion();
        onClosed?.Invoke();
    }

    private IEnumerator CoOpen()
    {
        BringToFrontIfNeeded();
        var pos = curtain.anchoredPosition;
        curtain.anchoredPosition = new Vector2(endX, pos.y);
        yield return curtain.DOAnchorPosX(startX, openDuration).SetEase(Ease.InSine).WaitForCompletion();
        ResetToStart();
    }
}
