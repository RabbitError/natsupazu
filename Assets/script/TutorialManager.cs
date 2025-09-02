using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using DG.Tweening;

public class TutorialManager : MonoBehaviour
{
    [Header("Prefabs & Parents")]
    public GameObject panelPrefab;      // 盤面＆目標プレビュー共通で使う
    public GameObject circlePrefab;
    public Transform panelParent;

    [Header("UI")]
    public Canvas mainCanvas;
    public Camera uiCamera;
    public GameObject skipButton;
    public Button tateyokoButton;   // 特殊効果1（縦横：4手）
    public Button tanituButton;     // 特殊効果2（単一マス：1回）
    public TextMeshProUGUI itemStatusLabel;
    public GameObject tutorialMessagePanel;
    public TextMeshProUGUI tutorialMessageText;

    // ================= 左側の目標プレビュー =================
    [Header("Target Preview (Left)")]
    [Tooltip("目標プレビューをぶら下げる親。未指定なら起動時に自動生成")]
    public Transform targetParent;
    [Tooltip("目標プレビューの左上ワールド座標（TargetPatternManagerと同値）")]
    public Vector3 targetStartPos = new Vector3(-8.31f, 3.32f, 0f);
    [Tooltip("目標プレビューの1セル間隔（1.1 * 0.5）")]
    public float targetSpacing = 1.1f * 0.5f;
    [Tooltip("目標プレビューの1セルスケール（0.5）")]
    public float targetScale = 0.5f;

    // ===== 盤面 =====
    private Panel[,] panels;
    private const int W = 5;
    private const int H = 5;

    [Header("初期状態(5x5) [行,列]")]
    public bool[,] initialState = new bool[5, 5]
    {
        { true,  true,  false, false,  false  },
        { true,  true,  true,  false,  true   },
        { false, true,  false, false,  true   },
        { false, true,  false, false,  false  },
        { true,  false, true,  true,   false  }
    };

    // ===== 連動ペア（クリック時のみ片割れもFlip） =====
    [Serializable] public struct LinkedPair { public Vector2Int a; public Vector2Int b; }
    [Header("連動ペア（必要ならInspectorで設定）")]
    public List<LinkedPair> linkedPairs = new List<LinkedPair>();

    [Header("連動ペア（座標系）")]
    [Tooltip("Inspectorに 1始まり(x,y) で入力している場合はON。例：(1,3)-(4,4)")]
    public bool linkedPairsAreOneOrigin = true;
    [Tooltip("起動時に正規化後の座標をログ出力します")]
    public bool debugLogLinkedPairs = true;
    private bool _linkedPairsNormalized = false;

    // ===== 誘導クリック座標（1始まりで設定・Inspectorで増やせます）=====
    [Header("誘導：基本操作 (1始まり x,y)")]
    public List<Vector2Int> basicGuideTargets_1Origin = new List<Vector2Int> {
        new Vector2Int(3,3), new Vector2Int(2,2), new Vector2Int(5,5)
    };
    [Header("誘導：連動 (1始まり x,y)")]
    public List<Vector2Int> linkedGuideTargets_1Origin = new List<Vector2Int> {
        new Vector2Int(3,1), new Vector2Int(4,4)
    };
    [Header("誘導：縦横 (1始まり x,y) ※4手想定")]
    public List<Vector2Int> tateyokoGuideTargets_1Origin = new List<Vector2Int> {
        new Vector2Int(1,4), new Vector2Int(3,4), new Vector2Int(4,4), new Vector2Int(2,2)
    };
    [Header("誘導：単一マス (1始まり x,y) ※1手のみ")]
    public List<Vector2Int> tanituGuideTargets_1Origin = new List<Vector2Int> {
        new Vector2Int(5,2) // ご指定の(5,2)
    };

    // ===== 段落テキスト（各行が1クリックで進む）=====
    [Header("Step1: 目標")]
    public List<string> step1_goal = new List<string> {
        "このゲームの目標は、すべてのパネルを左のパネルと同じ状態にすることだよ！"
    };
    [Header("Step2: 基本操作")]
    public List<string> step2_basic = new List<string> {
        "パネルをクリックすると隣接するパネルがひっくり返るよ。", "試しにやってみよう！"
    };
    [Header("Step3: 連動の説明（文）")]
    public List<string> step3_linkedExplain = new List<string> {
        "素晴らしい！次はステージギミックについて説明するよ。",
        "各ステージには、連動パネルというギミックがあるんだ。",
        "パネルを直接クリックすると、離れた場所にある連動パネルも一緒にひっくり返るよ！"
    };
    [Header("Step4: 連動完了 → たてよこボタン点滅")]
    public List<string> step4_afterLinked = new List<string> {
        "次は特殊効果について説明するよ！", "右側の光っているところを押して！"
    };
    [Header("Step5: たてよこ説明 → その後 盤面操作")]
    public List<string> step5_tateyoko = new List<string> {
        "この特殊効果を発動すると、4ターンだけ反転パターンが変化するよ。",
        "縦長、横長3つのパネルをひっくり返すことができるんだ。",
        "パターンは、横、縦、横、縦の順に変わるよ！",
        "実際にクリックしてみて！"
    };
    [Header("Step6: たてよこ操作後 → たんいつボタン点滅")]
    public List<string> step6_afterTateyoko = new List<string> {
        "2つ目の特殊効果について説明するよ！", "右側の光っているところを押して！"
    };
    [Header("Step7: たんいつ（単一マス）説明")]
    public List<string> step7_tanitu = new List<string> {
        "この効果はとても強力！指定したパネルを1マスだけひっくり返すことができるんだ。",
        "どうしても1マスだけ残っちゃうこともあるから、最後に使うのがおすすめだよ！"
    };
    [Header("Step8: 終了メッセージ → 2秒後 MainScene")]
    public List<string> step8_finish = new List<string> {
        "基本操作はわかったかな？", "それでは、実際にパネルをクリックしてプレイしてみよう！", "→MainScene"
    };

    // ===== 縦横アイテム（チュートリアル内実装：4手 H→V→H→V）=====
    private enum FlipPatternInternal { Cross, H1x3, V3x1 }
    private readonly FlipPatternInternal[] seq = new[] { FlipPatternInternal.H1x3, FlipPatternInternal.V3x1, FlipPatternInternal.H1x3, FlipPatternInternal.V3x1 };
    private int turnsLeft = 0, seqIdx = 0;

    // ===== 単一マスアイテム（1回発動・1回使用）=====
    private bool tanituArmed = false;      // 武装中（次クリックが単一マス）
    private bool tanituConsumed = false;   // 使用済
    private Vector2Int tanituGuideTarget;  // 誘導クリック先（0始まり）

    // Glow
    [Header("Glow Settings")]
    public Color glowColor = Color.yellow;
    public float glowDuration = 0.5f;
    private GameObject currentCircle;

    // 進行
    private enum Phase
    {
        Step1,                // 目標
        Step2_Guide,          // 基本操作の誘導（3手）
        Step3_LinkedExplain,  // 連動の文章
        Step3_LinkedGuide,    // 連動の誘導（2手）
        Step4_PressTateyoko,  // 縦横ボタン押下待ち（ボタン光る）
        Step5_Tateyoko_Guide, // 縦横の誘導（4手）
        Step6_PressTanitu,    // 単一マスボタン押下待ち（ボタン光る）
        Step7_Tanitu_Guide,   // 単一マスの誘導（1手）
        Step8,                // 終了→MainScene
        Finished
    }
    private Phase phase;

    private List<Vector2Int> guideQueue; // 0始まり
    private int guideIndex;

    private readonly List<string> pages = new List<string>();
    private int pageIndex = -1;
    private Action onPagesFinished;

    // ===== Unity =====
    void Start()
    {
        // 連動ペア座標の正規化（1始まり→0始まり）
        NormalizeLinkedPairs();

        // 盤面
        panels = new Panel[W, H];
        InitializePanels();
        CenterPanelParent();

        // UI（ボタン）
        if (tateyokoButton != null) tateyokoButton.onClick.AddListener(OnTateyokoPressed);
        if (tanituButton   != null) tanituButton.onClick.AddListener(OnTanituPressed);

        SetButtonInteractable(tateyokoButton, false);
        SetButtonInteractable(tanituButton,   false);

        // 文字色（背景が明るい場合）
        if (itemStatusLabel != null)      itemStatusLabel.color = Color.black;
        if (tutorialMessageText != null)  tutorialMessageText.color = Color.black;

        UpdateItemStatusLabel();

        if (skipButton != null) skipButton.SetActive(true);

        // 左の目標プレビュー（5×5すべて true を表示）
        BuildTutorialTargetAllTrue();

        // チュートリアル開始
        EnterStep1();
    }

    void Update()
    {
        // メッセージパネルが表示中は、スキップボタン以外クリックで一行進む
        if (tutorialMessagePanel != null && tutorialMessagePanel.activeSelf)
        {
            if (Input.GetMouseButtonDown(0) && !ClickedOnSkip())
            {
                AdvanceMessage();
            }
        }
    }

    private bool ClickedOnSkip()
    {
        if (skipButton == null) return false;
        var rt = skipButton.GetComponent<RectTransform>();
        if (rt == null) return false;
        Camera cam = uiCamera != null ? uiCamera : Camera.main;
        return RectTransformUtility.RectangleContainsScreenPoint(rt, Input.mousePosition, cam);
    }

    // ===== 盤面生成 =====
    void InitializePanels()
    {
        float spacing = 1.1f;
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            GameObject obj = Instantiate(panelPrefab, panelParent);
            obj.transform.localPosition = new Vector3(x * spacing, -y * spacing, 0);

            Panel p = obj.GetComponent<Panel>();
            p.SetTutorialManager(this);
            p.SetPosition(x, y);
            p.SetInitialState(initialState[y, x]);
            p.DisableInteraction();

            panels[x, y] = p;
        }
    }

    void CenterPanelParent()
    {
        float spacing = 1.1f;
        float width = W * spacing;
        float height = H * spacing;
        panelParent.localPosition = new Vector3(-width / 2 + spacing / 2, height / 2 - spacing / 2, 0);
    }

    // ================= 目標プレビュー =================
    private void BuildTutorialTargetAllTrue()
    {
        if (targetParent == null)
        {
            var go = new GameObject("TutorialTarget");
            targetParent = go.transform;
            targetParent.SetParent(transform, false);
            targetParent.position = Vector3.zero;
        }

        bool[,] pattern = new bool[5, 5];
        for (int x = 0; x < 5; x++)
            for (int y = 0; y < 5; y++)
                pattern[x, y] = true;

        ClearTargetPanels();
        ShowTargetPattern(pattern);
    }

    private void ClearTargetPanels()
    {
        if (targetParent == null) return;
        for (int i = targetParent.childCount - 1; i >= 0; i--)
            Destroy(targetParent.GetChild(i).gameObject);
    }

    private void ShowTargetPattern(bool[,] targetPattern)
    {
        if (panelPrefab == null)
        {
            Debug.LogError("Panel Prefabが設定されていません。", this);
            return;
        }

        int width = targetPattern.GetLength(0);
        int height = targetPattern.GetLength(1);

        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            GameObject obj = Instantiate(panelPrefab, targetParent);
            obj.transform.localScale = Vector3.one * targetScale;
            obj.transform.position = targetStartPos + new Vector3(x * targetSpacing, -y * targetSpacing, 0f);

            Panel p = obj.GetComponent<Panel>();
            if (p != null)
            {
                p.SetInitialState(targetPattern[x, y]);
                p.DisableInteraction();
            }
            else
            {
                Debug.LogError("Panel スクリプトがプレハブに存在しません。", obj);
            }
        }
    }

    // ===== フェーズ遷移 =====
    private void EnterStep1()
    {
        phase = Phase.Step1;
        ShowPages(step1_goal, EnterStep2_Guide);
    }

    private void EnterStep2_Guide()
    {
        phase = Phase.Step2_Guide;
        guideQueue = ToZeroOrigin(basicGuideTargets_1Origin);
        guideIndex = 0;

        ShowPages(step2_basic, () =>
        {
            if (guideQueue.Count == 0) { EnterStep3_LinkedExplain(); return; }
            HighlightTargetPanel(guideQueue[0]);
            EnableOnly(guideQueue[0]);
        });
    }

    private void EnterStep3_LinkedExplain()
    {
        phase = Phase.Step3_LinkedExplain;
        ClearHighlight();
        DisableAllPanels();

        ShowPages(step3_linkedExplain, EnterStep3_LinkedGuide);
    }

    private void EnterStep3_LinkedGuide()
    {
        phase = Phase.Step3_LinkedGuide;

        guideQueue = ToZeroOrigin(linkedGuideTargets_1Origin); // (3,1)→(4,4)
        guideIndex = 0;

        if (guideQueue.Count == 0) { EnterStep4_PressTateyoko(); return; }

        HighlightTargetPanel(guideQueue[0]);
        EnableOnly(guideQueue[0]);
    }

    private void EnterStep4_PressTateyoko()
    {
        phase = Phase.Step4_PressTateyoko;
        ClearHighlight();
        DisableAllPanels();

        ShowPages(step4_afterLinked, () =>
        {
            // ボタンを光らせる（点滅＋発光）
            var item = tateyokoButton != null ? tateyokoButton.GetComponent<Item>() : null;
            if (item != null) item.StartGlow();
            SetButtonInteractable(tateyokoButton, true);
        });
    }

    private void EnterStep5_Tateyoko_Guide()
    {
        phase = Phase.Step5_Tateyoko_Guide;

        // 4手の縦横シーケンス開始
        turnsLeft = 4; seqIdx = 0; UpdateItemStatusLabel();

        guideQueue = ToZeroOrigin(tateyokoGuideTargets_1Origin);
        guideIndex = 0;

        // ボタン光を停止
        var item = tateyokoButton != null ? tateyokoButton.GetComponent<Item>() : null;
        if (item != null) item.StopGlow();
        SetButtonInteractable(tateyokoButton, false);

        ShowPages(step5_tateyoko, () =>
        {
            if (guideQueue.Count == 0) { EnterStep6_PressTanitu(); return; }
            HighlightTargetPanel(guideQueue[0]);
            EnableOnly(guideQueue[0]);
        });
    }

    private void EnterStep6_PressTanitu()
    {
        phase = Phase.Step6_PressTanitu;
        ClearHighlight();
        DisableAllPanels();

        ShowPages(step6_afterTateyoko, () =>
        {
            var item = tanituButton != null ? tanituButton.GetComponent<Item>() : null;
            if (item != null) item.StartGlow();   // 単一マスボタンを光らせる
            SetButtonInteractable(tanituButton, true);
        });
    }

    private void EnterStep7_Tanitu_Guide()
    {
        phase = Phase.Step7_Tanitu_Guide;

        // 単一マス：武装（次の1クリックのみ単一反転）
        tanituArmed = true;

        // 誘導先（0始まり）：設定があれば先頭、無ければ中央
        tanituGuideTarget = (tanituGuideTargets_1Origin != null && tanituGuideTargets_1Origin.Count > 0)
            ? new Vector2Int(tanituGuideTargets_1Origin[0].x - 1, tanituGuideTargets_1Origin[0].y - 1)
            : new Vector2Int(2, 2);

        // ボタン光を停止＆操作不可へ
        var item = tanituButton != null ? tanituButton.GetComponent<Item>() : null;
        if (item != null) item.StopGlow();
        SetButtonInteractable(tanituButton, false);

        ShowPages(step7_tanitu, () =>
        {
            HighlightTargetPanel(tanituGuideTarget);
            EnableOnly(tanituGuideTarget);
            UpdateItemStatusLabel();
        });
    }

    private void EnterStep8_Finish()
    {
        phase = Phase.Step8;
        tutorialMessagePanel?.SetActive(false);
        ClearHighlight();
        DisableAllPanels();
        Invoke(nameof(GoToMainScene), 2f);
    }

    private void GoToMainScene() => SceneManager.LoadScene("MainScene");

    // ===== ページャ =====
    private void ShowPages(List<string> lines, Action onFinished = null)
    {
        pages.Clear();
        if (lines != null) pages.AddRange(lines);
        pageIndex = -1;
        onPagesFinished = onFinished;
        AdvanceMessage();
    }

    /// <summary>UI の「次へ」相当。メッセージを1行進める</summary>
    public void AdvanceMessage()
    {
        if (pages.Count == 0) { tutorialMessagePanel?.SetActive(false); onPagesFinished?.Invoke(); return; }

        pageIndex++;
        if (pageIndex >= pages.Count) { tutorialMessagePanel?.SetActive(false); onPagesFinished?.Invoke(); return; }

        if (tutorialMessagePanel != null) tutorialMessagePanel.SetActive(true);
        if (tutorialMessageText != null)  tutorialMessageText.text = pages[pageIndex];
    }

    // ===== クリック（Panel から）=====
    public void OnPanelClicked(int x, int y)
    {
        // ★ 単一マスアイテムが武装中なら最優先（1クリックのみ）
        if (tanituArmed && !tanituConsumed)
        {
            panels[x, y].Flip();                // そのマスだけ反転
            tanituArmed = false;
            tanituConsumed = true;

            if (phase == Phase.Step7_Tanitu_Guide)
            {
                StopGlowAt(tanituGuideTarget);
                EnterStep8_Finish();
            }
            UpdateItemStatusLabel();
            return;
        }

        switch (phase)
        {
            case Phase.Step2_Guide:
            case Phase.Step3_LinkedGuide:
            case Phase.Step5_Tateyoko_Guide:
                HandleGuidedClick(x, y);
                break;
        }
    }

    private void HandleGuidedClick(int x, int y)
    {
        if (guideQueue == null || guideIndex >= guideQueue.Count) return;
        var expected = guideQueue[guideIndex];
        if (x != expected.x || y != expected.y) return;

        FlipByCurrentPattern(x, y);

        StopGlowAt(expected);
        guideIndex++;

        if (guideIndex >= guideQueue.Count)
        {
            if (phase == Phase.Step2_Guide)            EnterStep3_LinkedExplain();
            else if (phase == Phase.Step3_LinkedGuide) EnterStep4_PressTateyoko();
            else if (phase == Phase.Step5_Tateyoko_Guide) EnterStep6_PressTanitu();
        }
        else
        {
            var next = guideQueue[guideIndex];
            HighlightTargetPanel(next);
            EnableOnly(next);
        }
    }

    // ===== 外部トリガ（Item.cs から呼ばれる：ボタン押下）=====
    public bool TryTriggerTateyokoFromExternal()
    {
        // ガイダンスどおりのタイミングで押されたら誘導開始
        if (phase == Phase.Step4_PressTateyoko)
        {
            EnterStep5_Tateyoko_Guide();
            return true;
        }

        // それ以外でも未発動なら有効化だけは許可（保険）
        if (turnsLeft <= 0)
        {
            turnsLeft = 4;
            seqIdx = 0;
            UpdateItemStatusLabel();
            return true;
        }
        return false;
    }

    public bool TryTriggerSingleFromExternal()
    {
        if (tanituConsumed || tanituArmed) return false;

        if (phase == Phase.Step6_PressTanitu)
        {
            EnterStep7_Tanitu_Guide();
            return true;
        }

        // それ以外でも武装だけ許可（保険）
        tanituArmed = true;
        UpdateItemStatusLabel();
        return true;
    }

    // ===== 反転ロジック（チュートリアル内）=====
    private void FlipByCurrentPattern(int x, int y)
    {
        var patt = (turnsLeft > 0) ? seq[seqIdx] : FlipPatternInternal.Cross;
        ApplyFlipPattern(x, y, patt);
        TryTriggerLinkedPartner(x, y);

        if (turnsLeft > 0)
        {
            turnsLeft--;
            if (turnsLeft > 0) seqIdx = (seqIdx + 1) % seq.Length;
            else seqIdx = 0;
        }
        UpdateItemStatusLabel();
    }

    private void ApplyFlipPattern(int x, int y, FlipPatternInternal pattern)
    {
        foreach (var c in GetCellsToToggle(x, y, pattern))
            if (IsInside(c.x, c.y)) panels[c.x, c.y].Flip();
    }

    private List<Vector2Int> GetCellsToToggle(int x, int y, FlipPatternInternal pattern)
    {
        var cells = new List<Vector2Int>(5);
        switch (pattern)
        {
            case FlipPatternInternal.Cross:
                cells.Add(new Vector2Int(x, y));
                cells.Add(new Vector2Int(x + 1, y));
                cells.Add(new Vector2Int(x - 1, y));
                cells.Add(new Vector2Int(x, y + 1));
                cells.Add(new Vector2Int(x, y - 1));
                break;
            case FlipPatternInternal.H1x3:
                cells.Add(new Vector2Int(x - 1, y));
                cells.Add(new Vector2Int(x, y));
                cells.Add(new Vector2Int(x + 1, y));
                break;
            case FlipPatternInternal.V3x1:
                cells.Add(new Vector2Int(x, y + 1));
                cells.Add(new Vector2Int(x, y));
                cells.Add(new Vector2Int(x, y - 1));
                break;
        }
        return cells;
    }

    private void TryTriggerLinkedPartner(int x, int y)
    {
        // 1始まり→0始まりの正規化を保険でもう一度（重複適用は防いでいる）
        NormalizeLinkedPairs();

        if (linkedPairs == null || linkedPairs.Count == 0) return;
        for (int i = 0; i < linkedPairs.Count; i++)
        {
            var p = linkedPairs[i];
            if       (p.a.x == x && p.a.y == y) { if (IsInside(p.b.x, p.b.y)) panels[p.b.x, p.b.y].Flip(); return; }
            else if (p.b.x == x && p.b.y == y) { if (IsInside(p.a.x, p.a.y)) panels[p.a.x, p.a.y].Flip(); return; }
        }
    }

    // ===== ユーティリティ =====
    private List<Vector2Int> ToZeroOrigin(List<Vector2Int> oneOrigin)
    {
        var list = new List<Vector2Int>(oneOrigin.Count);
        for (int i = 0; i < oneOrigin.Count; i++)
            list.Add(new Vector2Int(oneOrigin[i].x - 1, oneOrigin[i].y - 1));
        return list;
    }

    private bool IsInside(int x, int y) => (x >= 0 && x < W && y >= 0 && y < H);

    private void EnableOnly(Vector2Int p)
    {
        DisableAllPanels();
        if (IsInside(p.x, p.y)) panels[p.x, p.y].EnableInteraction();
    }

    private void EnableAll()
    {
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
            panels[x, y].EnableInteraction();
    }

    private void DisableAllPanels()
    {
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
            panels[x, y].DisableInteraction();
    }

    private void HighlightTargetPanel(Vector2Int pos)
    {
        ClearHighlight();
        var target = panels[pos.x, pos.y];
        var sr = target.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            sr.DOKill();
            sr.DOColor(glowColor, glowDuration).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine);
        }
        Vector3 circlePos = target.transform.position; circlePos.z = -1f;
        currentCircle = Instantiate(circlePrefab, panelParent);
        currentCircle.transform.position = circlePos;
        currentCircle.transform.localScale = Vector3.one * 0.5f;
    }

    private void StopGlowAt(Vector2Int pos)
    {
        var sr = panels[pos.x, pos.y].GetComponent<SpriteRenderer>();
        if (sr != null) { sr.DOKill(); panels[pos.x, pos.y].UpdateColor(); }
        if (currentCircle != null) { Destroy(currentCircle); currentCircle = null; }
    }

    private void ClearHighlight()
    {
        if (currentCircle != null) { Destroy(currentCircle); currentCircle = null; }
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            var sr = panels[x, y].GetComponent<SpriteRenderer>();
            if (sr != null) { sr.DOKill(); panels[x, y].UpdateColor(); }
        }
    }

    private void SetButtonInteractable(Button btn, bool enabled)
    {
        if (btn == null) return;
        btn.interactable = enabled;
        var cg = btn.GetComponent<CanvasGroup>();
        if (cg != null) cg.alpha = enabled ? 1f : 0.6f;
    }

    private void UpdateItemStatusLabel()
    {
        if (itemStatusLabel == null) return;

        string hvText = (turnsLeft <= 0)
            ? "アイテム：未発動（通常：十字）"
            : $"アイテム有効：残り{turnsLeft}手 / 現在:{((seq[seqIdx]==FlipPatternInternal.H1x3) ? "1×3（横）" : "3×1（縦）")}";

        string tanituText = tanituConsumed ? " / 単一マス：使用済"
                           : tanituArmed   ? " / 単一マス：武装中"
                           : " / 単一マス：未使用";

        itemStatusLabel.text = hvText + tanituText;
    }

    // ====== ボタン押下（UI） ======
    private void OnTateyokoPressed()
    {
        if (phase != Phase.Step4_PressTateyoko) return;
        EnterStep5_Tateyoko_Guide();
    }

    private void OnTanituPressed()
    {
        if (phase != Phase.Step6_PressTanitu) return;
        if (tanituConsumed) return; // 使い切っていたら無視
        EnterStep7_Tanitu_Guide();
    }

    // ===== 連動ペアの正規化（1始まり→0始まり）=====
    private void NormalizeLinkedPairs()
    {
        if (_linkedPairsNormalized) return;
        if (linkedPairs == null) { _linkedPairsNormalized = true; return; }

        if (linkedPairsAreOneOrigin)
        {
            for (int i = 0; i < linkedPairs.Count; i++)
            {
                var p = linkedPairs[i];
                p.a = new Vector2Int(p.a.x - 1, p.a.y - 1);
                p.b = new Vector2Int(p.b.x - 1, p.b.y - 1);
                linkedPairs[i] = p;
            }
        }

        _linkedPairsNormalized = true;

        if (debugLogLinkedPairs)
        {
            for (int i = 0; i < linkedPairs.Count; i++)
            {
                var p = linkedPairs[i];
                Debug.Log($"[Tutorial] LinkedPair #{i}: A({p.a.x},{p.a.y}) <-> B({p.b.x},{p.b.y})  // 0始まりに正規化済み");
            }
        }
    }
}
