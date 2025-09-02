using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
 
[RequireComponent(typeof(Button))]
[RequireComponent(typeof(CanvasGroup))]
public class Item : MonoBehaviour
{
    public enum ItemKind { TateYoko, SingleCell }
 
    [Header("種別")]
    public ItemKind kind = ItemKind.TateYoko;
 
    [Header("UI 参照")]
    public Button button;
    public TextMeshProUGUI label;
    public CanvasGroup canvasGroup;
 
    [Header("表示テキスト")]
    public string readyText = "X形反転(4手)";
    public string failText  = "発動不可";
 
    [Header("使用制限（通常時の既定値）")]
    public int defaultMaxUses = 1;
    private int usesLeft;
 
    [Header("Glow (任意)")]
    public Graphic glowTarget;            // 未指定なら Button.targetGraphic
    public Color glowColor = Color.yellow;
    public float glowDuration = 0.5f;
    public float pulseScale = 1.08f;
 
    void Reset()
    {
        button = GetComponent<Button>();
        label = GetComponentInChildren<TextMeshProUGUI>();
        canvasGroup = GetComponent<CanvasGroup>();
    }
 
    void Awake()
    {
        if (button == null) button = GetComponent<Button>();
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        if (glowTarget == null && button != null) glowTarget = button.targetGraphic;
 
        usesLeft = ResolveMaxUses();
        if (label != null && !string.IsNullOrEmpty(readyText)) label.text = readyText;
        UpdateInteractable();
    }
 
    void OnEnable()
    {
        if (button != null) button.onClick.AddListener(OnClick);
        GameManager.StageLoaded += OnStageLoaded;
        GameManager.ItemUseRefund += OnItemUseRefund;
    }
 
    void OnDisable()
    {
        if (button != null) button.onClick.RemoveListener(OnClick);
        GameManager.StageLoaded -= OnStageLoaded;
        GameManager.ItemUseRefund -= OnItemUseRefund;
    }
 
    private void OnStageLoaded() => ResetUses();
 
    private void OnItemUseRefund(ItemKind k)
    {
        if (k != kind) return;
        usesLeft = Mathf.Min(ResolveMaxUses(), usesLeft + 1);
        UpdateInteractable();
        if (label != null) label.text = readyText;
    }
 
    public void ResetUses()
    {
        usesLeft = ResolveMaxUses();
        if (label != null) label.text = readyText;
        UpdateInteractable();
    }
 
    private int ResolveMaxUses()
    {
        if (GameManager.Instance != null)
            return GameManager.Instance.GetItemMaxUses(kind, defaultMaxUses);
        return defaultMaxUses;
    }
 
    private void UpdateInteractable()
    {
        bool canUse = usesLeft > 0;
        if (button != null) button.interactable = canUse;
        if (canvasGroup != null) canvasGroup.alpha = canUse ? 1f : 0.5f;
    }
 
    private void OnClick()
    {
        if (SEManager.Instance != null) SEManager.Instance.PlayButton();
        if (usesLeft <= 0) return;
 
        bool ok = false;
 
        if (GameManager.Instance != null)
        {
            switch (kind)
            {
                case ItemKind.TateYoko:   ok = GameManager.Instance.ActivateFlipPatternItem(); break;
                case ItemKind.SingleCell: ok = GameManager.Instance.ActivateSingleFlipItem();  break;
            }
        }
        else
        {
            var tm = Object.FindObjectOfType<TutorialManager>();
            if (tm != null)
            {
                switch (kind)
                {
                    case ItemKind.TateYoko:   ok = tm.TryTriggerTateyokoFromExternal(); break;
                    case ItemKind.SingleCell: ok = tm.TryTriggerSingleFromExternal();  break;
                }
            }
        }
 
        if (ok)
        {
            usesLeft--;
            UpdateInteractable();
        }
        else
        {
            if (label != null && !string.IsNullOrEmpty(failText))
            {
                StopAllCoroutines();
                StartCoroutine(FlashFail());
            }
        }
    }
 
    private System.Collections.IEnumerator FlashFail()
    {
        string prev = label != null ? label.text : "";
        if (label != null) label.text = failText;
        yield return new WaitForSeconds(0.8f);
        if (label != null) label.text = readyText;
    }
 
    // ---- チュートリアルの装飾用（任意） ----
    public void StartGlow()
    {
        transform.DOKill();
        transform.localScale = Vector3.one;
        transform.DOScale(pulseScale, 0.5f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo);
 
        var g = glowTarget != null ? glowTarget : (button != null ? button.targetGraphic : null);
        if (g != null)
        {
            g.DOKill();
            g.DOColor(glowColor, glowDuration).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine);
        }
    }
 
    public void StopGlow()
    {
        transform.DOKill();
        transform.localScale = Vector3.one;
        var g = glowTarget != null ? glowTarget : (button != null ? button.targetGraphic : null);
        if (g != null) g.DOKill();
    }
}