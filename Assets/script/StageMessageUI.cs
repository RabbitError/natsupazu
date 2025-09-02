using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class StageMessageUI : MonoBehaviour
{
    [Header("UI(自動生成対応)")]
    [Tooltip("画面を覆う半透明/透明の子オブジェクト。未設定でも自動生成されます。")]
    public GameObject panelRoot;
    public TextMeshProUGUI messageText;

    [Header("クリックを許可したいUI（オーバーレイ中も押せる）")]
    public Button homeButton;
    public Button restartButton;

    [Header("ステージ9イントロ（クリック送り）")]
    [TextArea] public List<string> stage9IntroLines = new();

    [Header("ステージ10イントロ（クリック送り）")]
    [TextArea] public List<string> stage10IntroLines = new();

    [Header("汎用クリア表示（10以外）")]
    [TextArea] public List<string> genericClearLines = new() { "クリア！" };

    [Header("ステージ10 クリア時の文章（クリック送り）")]
    [TextArea] public List<string> stage10ClearLines = new();

    // 内部
    private bool showing = false;
    private readonly List<string> pages = new();
    private int pageIndex = -1;
    private Action onFinished;

    private EventSystem es;
    private GraphicRaycaster gr;
    private Camera uiCam;

    void Awake()
    {
        EnsureOverlay();

        var canvas = GetComponentInParent<Canvas>();
        gr = canvas != null ? canvas.GetComponent<GraphicRaycaster>() : null;
        es = EventSystem.current;
        uiCam = (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
              ? canvas.worldCamera : Camera.main;

        if (panelRoot != null) panelRoot.SetActive(false);
    }

    void Update()
    {
        if (!showing) return;

        if (Input.GetMouseButtonDown(0))
        {
            if (TryForwardToButton(homeButton))    return;
            if (TryForwardToButton(restartButton)) return;

            NextPage();
        }
    }

    // ===== API =====
    public void ShowLines(List<string> lines, Action finished = null)
    {
        EnsureOverlay();

        pages.Clear();
        if (lines != null && lines.Count > 0) pages.AddRange(lines);
        else pages.Add("　");

        pageIndex = -1;
        onFinished = finished;

        panelRoot.SetActive(true);
        showing = true;
        NextPage();
    }

    public void ShowStage9Intro(Action finished = null)  => ShowLines(stage9IntroLines, finished);
    public void ShowStage10Intro(Action finished = null) => ShowLines(stage10IntroLines, finished);
    public void ShowGenericClear(Action finished = null) => ShowLines(genericClearLines, finished);
    public void ShowStage10Clear(Action finished = null) => ShowLines(stage10ClearLines, finished);

    public bool IsShowing => showing;

    // ===== 内部 =====
    private void NextPage()
    {
        pageIndex++;
        if (pageIndex >= pages.Count) { Hide(); return; }
        if (messageText != null) messageText.text = pages[pageIndex];
    }

    private void Hide()
    {
        showing = false;
        if (panelRoot != null) panelRoot.SetActive(false);

        var cb = onFinished; onFinished = null;
        cb?.Invoke();
    }

    private bool TryForwardToButton(Button btn)
    {
        if (btn == null) return false;

        bool hit = false;
        if (gr != null && es != null)
        {
            var ped = new PointerEventData(es) { position = Input.mousePosition };
            var results = new List<RaycastResult>();
            gr.Raycast(ped, results);
            for (int i = 0; i < results.Count; i++)
            {
                if (results[i].gameObject == btn.gameObject || results[i].gameObject.transform.IsChildOf(btn.transform))
                {
                    hit = true; break;
                }
            }
        }
        else
        {
            var rt = btn.transform as RectTransform;
            if (rt != null && RectTransformUtility.RectangleContainsScreenPoint(rt, Input.mousePosition, uiCam))
                hit = true;
        }

        if (!hit) return false;

        btn.onClick?.Invoke();
        return true;
    }

    private void EnsureOverlay()
    {
        var canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;

        if (panelRoot == null || panelRoot.GetComponent<Canvas>() != null)
        {
            var pr = new GameObject("MessageOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            pr.transform.SetParent(canvas.transform, false);
            var rt = (RectTransform)pr.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

            var img = pr.GetComponent<Image>();
            img.color = new Color(0, 0, 0, 0f);
            img.raycastTarget = true;

            var txtGO = new GameObject("MessageText", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGO.transform.SetParent(pr.transform, false);
            var trt = (RectTransform)txtGO.transform;
            trt.anchorMin = new Vector2(0.1f, 0.85f);
            trt.anchorMax = new Vector2(0.9f, 0.98f);
            trt.offsetMin = trt.offsetMax = Vector2.zero;

            var tmp = txtGO.GetComponent<TextMeshProUGUI>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 48;
            tmp.enableWordWrapping = true;
            tmp.color = Color.black;
            tmp.text = "";

            panelRoot = pr;
            messageText = tmp;
        }
        else
        {
            var img = panelRoot.GetComponent<Image>();
            if (img == null) img = panelRoot.AddComponent<Image>();
            img.color = new Color(0, 0, 0, 0f);
            img.raycastTarget = true;

            if (messageText == null)
                messageText = panelRoot.GetComponentInChildren<TextMeshProUGUI>(true);
        }
    }
}
