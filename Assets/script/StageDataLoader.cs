using System;
using System.Collections.Generic;
using UnityEngine;

public static class StageDataLoader
{
    public static bool[,] ConvertToBoolArray(int[,] intArray)
    {
        int width = intArray.GetLength(0);
        int height = intArray.GetLength(1);
        bool[,] boolArray = new bool[width, height];

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                boolArray[x, y] = intArray[x, y] % 2 != 0; // 1と3がtrue（表）、0と2がfalse（裏）
            }
        }

        return boolArray;
    }

    public static int[,] LoadStageData(string path)
    {
        TextAsset textAsset = Resources.Load<TextAsset>(path);
        if (textAsset == null)
        {
            Debug.LogError($"ステージデータの読み込み失敗: Resources/{path}.txt が見つかりません");
            return null;
        }

        string[] lines = textAsset.text.Trim().Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
        int height = lines.Length;
        int width = lines[0].Trim().Split(' ').Length;

        int[,] data = new int[width, height];

        for (int y = 0; y < height; y++)
        {
            string[] tokens = lines[y].Trim().Split(' ');
            for (int x = 0; x < width; x++)
            {
                if (int.TryParse(tokens[x], out int value))
                {
                    data[x, y] = value;
                }
                else
                {
                    Debug.LogError($"不正な値が含まれています: {tokens[x]} (x={x}, y={y})");
                }
            }
        }

        return data;
    }

    public static (Vector2Int, Vector2Int)? FindLinkedPanelPair(int[,] intArray)
    {
        List<Vector2Int> pairCandidates = new List<Vector2Int>();

        int width = intArray.GetLength(0);
        int height = intArray.GetLength(1);

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                int val = intArray[x, y];
                if (val == 2 || val == 3)
                {
                    pairCandidates.Add(new Vector2Int(x, y));
                }
            }
        }

        if (pairCandidates.Count == 2)
        {
            return (pairCandidates[0], pairCandidates[1]);
        }

        if (pairCandidates.Count > 2)
        {
            Debug.LogWarning("連動パネルが2つを超えて定義されています。最初の2つのみ使用されます。");
            return (pairCandidates[0], pairCandidates[1]);
        }

        return null; // 見つからない
    }
}
