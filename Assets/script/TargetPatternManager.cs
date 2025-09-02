using UnityEngine;

public class TargetPatternManager : MonoBehaviour
{
    public GameObject panelPrefab;
    public GameManager gameManager;

    private bool[,] targetPattern;

    public void SetTargetPattern(bool[,] pattern)
    {
        targetPattern = pattern;
        ClearOldPanels();   // ★ 追加：前のパネルを削除
        ShowPattern();
    }

    private void ClearOldPanels()
    {
        // 子オブジェクトにあるパネルをすべて削除
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Destroy(transform.GetChild(i).gameObject);
        }
    }

    private void ShowPattern()
    {
        if (panelPrefab == null)
        {
            Debug.LogError("Panel Prefabが設定されていません。", this);
            return;
        }

        float spacing = 1.1f * 0.5f;
        int width = targetPattern.GetLength(0);
        int height = targetPattern.GetLength(1);

        Vector3 startPos = new Vector3(-8.5f, 3.0f, 0f); // 固定表示位置

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                GameObject obj = Instantiate(panelPrefab, transform); // ★ 親を this にすることで管理可能に
                obj.transform.localScale = Vector3.one * 0.5f;
                obj.transform.position = startPos + new Vector3(x * spacing, -y * spacing, 0f);

                Panel panel = obj.GetComponent<Panel>();
                if (panel != null)
                {
                    panel.SetInitialState(targetPattern[x, y]);
                    panel.DisableInteraction();
                }
                else
                {
                    Debug.LogError("Panel スクリプトがプレハブに存在しません。", obj);
                }
            }
        }
    }

    public bool CheckIfClear()
    {
        Panel[,] currentGrid = gameManager.GetGrid();
        int width = targetPattern.GetLength(0);
        int height = targetPattern.GetLength(1);

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (currentGrid[x, y].IsFaceUp != targetPattern[x, y])
                {
                    return false;
                }
            }
        }

        return true;
    }

    public void Undo()
    {
        // 必要であれば実装
    }
}
