using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

/// 反転パターン（他の場所で定義済みなら重複しないように）
public enum FlipPattern { Cross, H1x3, V3x1 }

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    // ===== イベント =====
    public static event Action StageLoaded;                         // ステージ読み込み完了
    public static event Action<Item.ItemKind> ItemUseRefund;       // アイテム発動のUndoでUIへ返金
    public static event Action<int,int> StageCleared;              // （stage, moveCount）外部通知用：例) unityroom 送信

    [Header("参照")]
    public GameObject panelPrefab;
    public Transform panelParent;
    public TargetPatternManager targetManager;
    public TextMeshProUGUI moveCountText;

    [Header("UI/演出")]
    public StageMessageUI stageMessage;     // クリックで進むメッセージ（9/10の冒頭・クリア時）
    public Hide curtain;                    // カーテン（やり直し/クリア後のみ使用）

    [Header("ステージ")]
    public int currentStage = 1;

    [Header("入力")]
    [Tooltip("パネルを連打できないようにするクールタイム（秒）")]
    public float flipCooldown = 0.5f;
    private float lastFlipTime = -999f;

    private Panel[,] grid;

    // ===== 履歴（手 or アイテム操作）=====
    private struct HistoryRecord
    {
        public enum Kind { Flip, SingleFlipMove, ActivateTateYoko, ActivateSingle }
        public Kind kind;

        // 盤面操作
        public int x, y;
        public FlipPattern pattern;
        public bool linkedTriggered;
        public int linkedX, linkedY;

        // アイテム状態のスナップショット（直前値）
        public int  turnsBefore;
        public int  indexBefore;
        public bool singleArmedBefore;
        public bool singleUsedBefore;
    }
    private readonly List<HistoryRecord> history = new();

    // 連動ペア（複数対応：ステージ10のランダムで 1～2 セット）
    private readonly List<(int ax, int ay, int bx, int by)> linkedPairs = new();

    // 手数
    private int moveCount = 0;
    public int CurrentMoveCount => moveCount;

    // ===== 縦横アイテム（4手 H→V→H→V）=====
    private readonly FlipPattern[] itemSequence = new[] { FlipPattern.H1x3, FlipPattern.V3x1, FlipPattern.H1x3, FlipPattern.V3x1 };
    private int itemRemainingTurns = 0;
    private int itemIndex = 0;

    // ===== 単一マスアイテム（1回発動・1回使用）=====
    private bool singleFlipArmed = false;   // 次クリックで単一マス
    private bool singleFlipUsed  = false;   // 既に使用済

    // ステージ9/10：やり直し直後だけイントロをスキップ
    private bool skipIntroOnce = false;

    // ===== 外部参照用（たてよこインジケータなど）=====
    public int ItemRemainingTurns => itemRemainingTurns;
    public FlipPattern CurrentFlipPatternPublic
        => (itemRemainingTurns > 0) ? itemSequence[itemIndex] : FlipPattern.Cross;

    // ===== Unity =====
    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }
    }

    private void Start()
    {
        if (PlayerPrefs.HasKey("SelectedStage"))
        {
            currentStage = PlayerPrefs.GetInt("SelectedStage");
            PlayerPrefs.DeleteKey("SelectedStage");
        }

        if (stageMessage == null) stageMessage = FindObjectOfType<StageMessageUI>();
        if (curtain      == null) curtain      = FindObjectOfType<Hide>();

        LoadCurrentStage();
    }

    // ===== ステージ読込 =====
    public void LoadCurrentStage()
    {
        history.Clear();
        ResetMoveCount();
        linkedPairs.Clear();

        CancelItem();
        singleFlipArmed = false;
        singleFlipUsed  = false;

        bool[,] start;
        bool[,] goal;

        if (currentStage == 9 || currentStage == 10)
        {
            // ★ ランダム生成（9/10のみ）
            BuildRandomStage(currentStage, out start, out goal);
        }
        else
        {
            // ★ 通常（Resources から）
            string stagePath = $"Stage{currentStage}";
            int[,] startInt = StageDataLoader.LoadStageData(stagePath + "/Start");
            int[,] goalInt  = StageDataLoader.LoadStageData(stagePath + "/Goal");

            if (startInt == null || goalInt == null)
            {
                Debug.LogError($"[GameManager] ステージ{currentStage}のデータに不整合があります。");
                start = goal = new bool[5, 5];   // フォールバック（5×5全裏）
            }
            else
            {
                int w = startInt.GetLength(0);
                int h = startInt.GetLength(1);
                start = new bool[w, h];

                var pairCands = new List<Vector2Int>();
                for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                {
                    int v = startInt[x, y];
                    if (v == 2 || v == 3) { pairCands.Add(new Vector2Int(x, y)); start[x, y] = (v == 3); }
                    else                   { start[x, y] = (v != 0); }
                }
                if (pairCands.Count >= 2)
                {
                    linkedPairs.Add((pairCands[0].x, pairCands[0].y, pairCands[1].x, pairCands[1].y));
                }

                goal = StageDataLoader.ConvertToBoolArray(goalInt);
            }
        }

        // 盤面と目標の生成
        ClearPanels();
        GeneratePanels(start);
        ReplaceTargetManager(goal);

        // UI側（アイテムボタン等）の初期化
        StageLoaded?.Invoke();

        // ステージ9/10の開幕メッセージ（やり直し直後はスキップ）
        if (!skipIntroOnce && stageMessage != null)
        {
            if (currentStage == 9  && stageMessage.stage9IntroLines.Count  > 0) stageMessage.ShowStage9Intro();
            if (currentStage == 10 && stageMessage.stage10IntroLines.Count > 0) stageMessage.ShowStage10Intro();
        }
        skipIntroOnce = false;
    }

    // ===== ランダムステージ生成（9/10）=====
    private void BuildRandomStage(int stage, out bool[,] start, out bool[,] goal)
    {
        int size = UnityEngine.Random.Range(5, 10); // 5～9
        start = new bool[size, size];
        goal  = new bool[size, size];

        // 50%くらいで表（true）
        for (int x = 0; x < size; x++)
        for (int y = 0; y < size; y++)
        {
            start[x, y] = UnityEngine.Random.value < 0.5f;
            goal [x, y] = UnityEngine.Random.value < 0.5f;
        }

        // 連動ペア（ステージ10のみ）
        linkedPairs.Clear();
        if (stage == 10)
        {
            int pairCount = (size <= 7) ? 1 : 2; // 5～7 → 1セット、8～9 → 2セット
            CreateRandomLinkedPairs(size, pairCount);
        }
    }

    private void CreateRandomLinkedPairs(int size, int count)
    {
        var used = new HashSet<(int, int)>();
        int tries = 0;

        while (linkedPairs.Count < count && tries < 200)
        {
            tries++;
            int ax = UnityEngine.Random.Range(0, size);
            int ay = UnityEngine.Random.Range(0, size);
            int bx = UnityEngine.Random.Range(0, size);
            int by = UnityEngine.Random.Range(0, size);

            if (ax == bx && ay == by) continue;
            if (used.Contains((ax, ay)) || used.Contains((bx, by))) continue;

            used.Add((ax, ay));
            used.Add((bx, by));
            linkedPairs.Add((ax, ay, bx, by));
        }
    }

    // ===== 盤面生成 =====
    private void ClearPanels()
    {
        if (panelParent == null) return;
        var toDestroy = new List<GameObject>();
        foreach (Transform child in panelParent) toDestroy.Add(child.gameObject);
        foreach (var go in toDestroy) Destroy(go);
    }

    private void GeneratePanels(bool[,] layout)
    {
        int width = layout.GetLength(0);
        int height = layout.GetLength(1);
        grid = new Panel[width, height];

        // サイズに合わせて自動スケール
        float baseSize = 5f;
        float scaleRatio = baseSize / Mathf.Max(width, height);
        float panelSize = 1f * scaleRatio;
        float spacing   = 0.1f * scaleRatio;

        float offsetX = (width  - 1) * (panelSize + spacing) / 2f;
        float offsetY = (height - 1) * (panelSize + spacing) / 2f;

        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            GameObject panel = Instantiate(panelPrefab, panelParent == null ? transform : panelParent);
            panel.transform.localScale = Vector3.one * panelSize;
            panel.transform.localPosition = new Vector3(
                x * (panelSize + spacing) - offsetX,
                -y * (panelSize + spacing) + offsetY,
                0f
            );

            Panel p = panel.GetComponent<Panel>();
            p.SetInitialState(layout[x, y]);
            p.SetCoordinates(x, y);
            p.SetGameManager(this); // Tutorialでない通常盤面
            grid[x, y] = p;
        }
    }

    private void ReplaceTargetManager(bool[,] goalData)
    {
        if (targetManager != null) Destroy(targetManager.gameObject);

        GameObject go = new GameObject("TargetPatternManager");
        targetManager = go.AddComponent<TargetPatternManager>();
        targetManager.panelPrefab = panelPrefab;
        targetManager.gameManager = this;
        go.transform.position = new Vector3(-6.5f, 2.9f, 0f); // 固定位置
        targetManager.SetTargetPattern(goalData);
    }

    // ====== アイテムAPI ======
    /// <summary>縦横（4手 H→V→H→V）を有効化</summary>
    public bool ActivateFlipPatternItem()
    {
        if (itemRemainingTurns > 0) return false;

        history.Add(new HistoryRecord {
            kind = HistoryRecord.Kind.ActivateTateYoko,
            turnsBefore = itemRemainingTurns,
            indexBefore = itemIndex,
            singleArmedBefore = singleFlipArmed,
            singleUsedBefore  = singleFlipUsed
        });

        itemRemainingTurns = 4;
        itemIndex = 0;

        if (SEManager.Instance) SEManager.Instance.PlayButton();
        return true;
    }

    /// <summary>単一マス（1回発動・1クリックのみ）を武装</summary>
    public bool ActivateSingleFlipItem()
    {
        if (singleFlipUsed || singleFlipArmed) return false;

        history.Add(new HistoryRecord {
            kind = HistoryRecord.Kind.ActivateSingle,
            turnsBefore = itemRemainingTurns,
            indexBefore = itemIndex,
            singleArmedBefore = singleFlipArmed,
            singleUsedBefore  = singleFlipUsed
        });

        singleFlipArmed = true;

        if (SEManager.Instance) SEManager.Instance.PlayButton();
        return true;
    }

    private void CancelItem()
    {
        itemRemainingTurns = 0;
        itemIndex = 0;
    }

    private FlipPattern GetCurrentFlipPattern()
        => (itemRemainingTurns > 0) ? itemSequence[itemIndex] : FlipPattern.Cross;

    private void ConsumeItemTurnIfNeeded()
    {
        if (itemRemainingTurns <= 0) return;
        itemRemainingTurns--;
        if (itemRemainingTurns > 0) itemIndex = (itemIndex + 1) % itemSequence.Length;
        else itemIndex = 0;
    }

    // ===== クリック処理 =====
    public void FlipPanel(int x, int y)
    {
        // メッセージ表示中は（StageMessageUI のオーバーレイでブロックされるが）保険で弾く
        if (stageMessage != null && stageMessage.IsShowing) return;

        // クールタイム
        if (Time.time - lastFlipTime < flipCooldown) return;
        lastFlipTime = Time.time;

        if (grid == null) return;
        if (!IsInside(x, y)) return;

        // 単一マスが武装中なら最優先
        if (singleFlipArmed)
        {
            history.Add(new HistoryRecord {
                kind = HistoryRecord.Kind.SingleFlipMove,
                x = x, y = y,
                turnsBefore = itemRemainingTurns,
                indexBefore = itemIndex,
                singleArmedBefore = true,
                singleUsedBefore  = false
            });

            singleFlipArmed = false;
            singleFlipUsed  = true;

            grid[x, y].Toggle();

            CountMove();

            if (targetManager != null && targetManager.CheckIfClear()) OnStageClear();
            return;
        }

        // 通常 or 縦横アイテム
        FlipPattern pattern = GetCurrentFlipPattern();

        bool linkedTriggered = false;
        int lx = -1, ly = -1;

        ApplyFlipPattern(x, y, pattern);

        // 連動（クリック時のみ・複数ペア対応）
        if (TryGetLinkedPartner(x, y, out int px, out int py))
        {
            grid[px, py].Toggle();
            linkedTriggered = true;
            lx = px; ly = py;
        }

        // 履歴
        history.Add(new HistoryRecord {
            kind = HistoryRecord.Kind.Flip,
            x = x, y = y, pattern = pattern,
            linkedTriggered = linkedTriggered, linkedX = lx, linkedY = ly,
            turnsBefore = itemRemainingTurns,
            indexBefore = itemIndex,
            singleArmedBefore = singleFlipArmed,
            singleUsedBefore  = singleFlipUsed
        });

        CountMove();
        ConsumeItemTurnIfNeeded();

        if (targetManager != null && targetManager.CheckIfClear()) OnStageClear();
    }

    private bool TryGetLinkedPartner(int x, int y, out int px, out int py)
    {
        for (int i = 0; i < linkedPairs.Count; i++)
        {
            var p = linkedPairs[i];
            if (p.ax == x && p.ay == y) { px = p.bx; py = p.by; return true; }
            if (p.bx == x && p.by == y) { px = p.ax; py = p.ay; return true; }
        }
        px = py = -1;
        return false;
    }

    private void ApplyFlipPattern(int x, int y, FlipPattern pattern)
    {
        foreach (var (cx, cy) in GetCellsToToggle(x, y, pattern))
            if (IsInside(cx, cy)) grid[cx, cy].Toggle();
    }

    private List<(int x, int y)> GetCellsToToggle(int x, int y, FlipPattern pattern)
    {
        var cells = new List<(int, int)>(5);
        switch (pattern)
        {
            case FlipPattern.Cross:
                cells.Add((x, y));
                cells.Add((x + 1, y));
                cells.Add((x - 1, y));
                cells.Add((x, y + 1));
                cells.Add((x, y - 1));
                break;
            case FlipPattern.H1x3:
                cells.Add((x - 1, y));
                cells.Add((x, y));
                cells.Add((x + 1, y));
                break;
            case FlipPattern.V3x1:
                cells.Add((x, y + 1));
                cells.Add((x, y));
                cells.Add((x, y - 1));
                break;
        }
        return cells;
    }

    private bool IsInside(int x, int y)
        => (x >= 0 && y >= 0 && grid != null && x < grid.GetLength(0) && y < grid.GetLength(1));

    // ===== Undo（盤面＋アイテム状態を復元。Undo も +1 カウント）=====
    public void UndoLastFlip()
    {
        if (history.Count == 0) return;

        var rec = history[history.Count - 1];
        history.RemoveAt(history.Count - 1);

        switch (rec.kind)
        {
            case HistoryRecord.Kind.Flip:
                ApplyFlipPattern(rec.x, rec.y, rec.pattern);
                if (rec.linkedTriggered && IsInside(rec.linkedX, rec.linkedY))
                    grid[rec.linkedX, rec.linkedY].Toggle();

                itemRemainingTurns = rec.turnsBefore;
                itemIndex          = rec.indexBefore;
                singleFlipArmed    = rec.singleArmedBefore;
                singleFlipUsed     = rec.singleUsedBefore;
                break;

            case HistoryRecord.Kind.SingleFlipMove:
                if (IsInside(rec.x, rec.y)) grid[rec.x, rec.y].Toggle();

                itemRemainingTurns = rec.turnsBefore;
                itemIndex          = rec.indexBefore;
                singleFlipArmed    = rec.singleArmedBefore; // true に戻る
                singleFlipUsed     = rec.singleUsedBefore;  // false に戻る
                break;

            case HistoryRecord.Kind.ActivateTateYoko:
                itemRemainingTurns = rec.turnsBefore;
                itemIndex          = rec.indexBefore;
                singleFlipArmed    = rec.singleArmedBefore;
                singleFlipUsed     = rec.singleUsedBefore;
                ItemUseRefund?.Invoke(Item.ItemKind.TateYoko);
                break;

            case HistoryRecord.Kind.ActivateSingle:
                itemRemainingTurns = rec.turnsBefore;
                itemIndex          = rec.indexBefore;
                singleFlipArmed    = rec.singleArmedBefore;
                singleFlipUsed     = rec.singleUsedBefore;
                ItemUseRefund?.Invoke(Item.ItemKind.SingleCell);
                break;
        }

        // Undo も“行動”として +1
        CountMove();
    }

    // ===== 手数 =====
    public void CountMove()
    {
        moveCount++;
        if (moveCountText != null) moveCountText.text = moveCount.ToString();
    }

    public void ResetMoveCount()
    {
        moveCount = 0;
        if (moveCountText != null) moveCountText.text = moveCount.ToString();
    }

    // ===== ステージクリア =====
    public void OnStageClear()
    {
        // まずは外部へ通知（例：unityroom 送信用）
        StageCleared?.Invoke(currentStage, moveCount);

        // 拍手SE（クリア時）
        if (SEManager.Instance) SEManager.Instance.PlayClear();

        // クリアフラグ更新
        int cleared = PlayerPrefs.GetInt("StageCleared", 1);
        if (currentStage >= cleared) PlayerPrefs.SetInt("StageCleared", currentStage + 1);

        // 10以外は「クリア！」、10は特別メッセージ → 消えた直後にカーテン → 1秒後遷移
        if (stageMessage != null)
        {
            if (currentStage == 10)
                stageMessage.ShowStage10Clear(() => StartCoroutine(CoGoStageSelectAfterCurtain()));
            else
                stageMessage.ShowGenericClear(() => StartCoroutine(CoNextStageWithCurtain()));
        }
        else
        {
            // フォールバック
            if (currentStage == 10) StartCoroutine(CoGoStageSelectAfterCurtain());
            else                    StartCoroutine(CoNextStageWithCurtain());
        }
    }

    private IEnumerator CoNextStageWithCurtain()
    {
        // メッセージが消えた直後にカーテン発動
        if (curtain != null) curtain.PlayCurtain();
        yield return new WaitForSeconds(1f); // 1秒後に切替

        currentStage++;
        LoadCurrentStage();
    }

    private IEnumerator CoGoStageSelectAfterCurtain()
    {
        if (curtain != null) curtain.PlayCurtain();
        yield return new WaitForSeconds(1f);

        SceneManager.LoadScene("Stage List");
    }

    // ===== リスタート（やり直し）=====
    public void RestartStageFromButton(float delay)
    {
        // 要望：やり直し時にも拍手SEを鳴らす
        if (SEManager.Instance) SEManager.Instance.PlayClear();

        skipIntroOnce = true; // 9/10の最初メッセージは出さない
        StartCoroutine(CoRestart(delay));
    }

    private IEnumerator CoRestart(float delay)
    {
        yield return new WaitForSeconds(delay);
        LoadCurrentStage();
    }

    // ===== アイテム使用回数（Item から参照）=====
    public int GetItemMaxUses(Item.ItemKind kind, int defaultValue)
    {
        // 9/10 は両アイテム 2 回、それ以外は Item 側のデフォルト
        if (currentStage == 9 || currentStage == 10) return 2;
        return defaultValue;
    }

    // 補助
    public Panel[,] GetGrid() => grid;
}
