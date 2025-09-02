using UnityEngine;
using UnityEngine.SceneManagement; // シーン管理のために必要

public class StageSelectManager : MonoBehaviour
{
    // 選択されたステージ番号を保存するためのキー
    private const string SelectedStageKey = "SelectedStage";

    /// <summary>
    /// ボタンがクリックされたときに呼び出されるメソッド。
    /// 選択されたステージ番号を保存し、MainSceneをロードします。
    /// </summary>
    /// <param name="stageNumber">選択されたステージの番号</param>
    public void SelectStage(int stageNumber)
    {
        // PlayerPrefsに選択されたステージ番号を保存します。
        // これにより、MainSceneがロードされたときにこの値を取得できます。
        PlayerPrefs.SetInt(SelectedStageKey, stageNumber);
        Debug.Log($"ステージ {stageNumber} が選択されました。");

        // MainSceneをロードします。
        // シーン名はBuild Settingsに追加した名前と一致させる必要があります。
        SceneManager.LoadScene("MainScene");
    }

    /// <summary>
    /// PlayerPrefsから保存されたステージ番号を取得する静的メソッド。
    /// GameManagerなど、他のスクリプトから呼び出されます。
    /// </summary>
    /// <returns>保存されたステージ番号。見つからない場合はデフォルト値（例: 1）を返します。</returns>
    public static int GetSelectedStage()
    {
        // PlayerPrefsからステージ番号を取得します。
        // キーが存在しない場合、第2引数のデフォルト値が返されます。
        return PlayerPrefs.GetInt(SelectedStageKey, 1); // デフォルトはステージ1
    }
}
