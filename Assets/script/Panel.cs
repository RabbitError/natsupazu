using DG.Tweening;
using UnityEngine;

/// <summary>個々のパネルの挙動</summary>
public class Panel : MonoBehaviour
{
    [Header("色で表現")]
    public Color onColor  = Color.blue;   // 表
    public Color offColor = Color.white;  // 裏
    private SpriteRenderer sr;

    private bool isOn = false;
    private int x, y;

    // 参照
    public GameManager manager;
    private TutorialManager tutorialManager;
    private bool isTutorial = false;
    private bool canClick = true;

    [Header("フリップ演出（任意）")]
    public float flipDuration = 0.25f;
    public Ease  flipEaseIn  = Ease.InQuad;
    public Ease  flipEaseOut = Ease.OutQuad;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    void OnMouseDown()
    {
        if (!canClick) return;

        // ★ クリックSEを1回だけ
        if (SEManager.Instance != null) SEManager.Instance.PlayPanel();

        if (isTutorial)
        {
            tutorialManager.OnPanelClicked(x, y);
        }
        else if (manager != null)
        {
            manager.FlipPanel(x, y);
        }
    }

    public void SetCoordinates(int xPos, int yPos) { x = xPos; y = yPos; }
    public void SetPosition(int xPos, int yPos)    { SetCoordinates(xPos, yPos); }
    public void SetGameManager(GameManager gm)     { manager = gm;  isTutorial = false; }
    public void SetTutorialManager(TutorialManager tm) { tutorialManager = tm; isTutorial = true; }

    public void SetInitialState(bool on) { isOn = on; UpdateColor(); }
    public void SetState(bool state, bool animated = true)
    {
        if (isOn == state) { UpdateColor(); return; }
        isOn = state;

        if (!animated || flipDuration <= 0f)
        {
            UpdateColor();
            return;
        }

        // 横つぶし→色切替→戻し
        Vector3 original = transform.localScale;
        float half = flipDuration * 0.5f;

        transform.DOKill();
        DOTween.Sequence()
            .Append(transform.DOScaleX(0f, half).SetEase(flipEaseIn))
            .AppendCallback(UpdateColor)
            .Append(transform.DOScaleX(original.x, half).SetEase(flipEaseOut));
    }

    public void Toggle() => SetState(!isOn, true);
    public void Flip()   => SetState(!isOn, true);

    public bool IsFaceUp => isOn;

    public void EnableInteraction()  { canClick = true; }
    public void DisableInteraction() { canClick = false; }

    public void UpdateColor()
    {
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        // true=表(青)、false=裏(白)
        sr.color = isOn ? onColor : offColor;
    }
}
