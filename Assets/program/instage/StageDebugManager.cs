using UnityEngine;
using UnityEngine.SceneManagement;

public class StageDebugManager : MonoBehaviour
{
    [Header("戻るマップのシーン名")]
    public string mapSceneName = "stagechoose"; // 

    // ボタンから呼び出す関数
    public void OnClearButtonPress()
    {
        Debug.Log("【デバッグ】強制クリア！フラグを立てて帰還します。");

        // 1. クリアフラグをONにする
        GameData.IsStageCleared = true;

        // 2. マップシーンに戻る
        SceneManager.LoadScene(mapSceneName);
    }
}