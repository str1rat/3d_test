using System.Collections.Generic;

// シーンをまたいでも消えない「共有のメモ帳」
public static class GameData
{
    public static int MapSeed = -1;           // マップの形状を記憶するシード値
    public static int TargetCountryID = -1;   // 今攻め込んでいる国のID
    public static bool IsStageCleared = false;// ステージをクリアして戻ってきたか？
    public static int StartCountryID = -1;

    public static int BossCountryID = -1;     // ボスの国のID

    // 国ごとの所有者情報（Key: 国ID, Value: プレイヤーの土地か？）
    public static Dictionary<int, bool> CountryOwnership = new Dictionary<int, bool>();

    // ゲームリセット用
    public static void ResetGame()
    {
        MapSeed = -1;
        TargetCountryID = -1;
        IsStageCleared = false;
        BossCountryID = -1;
        CountryOwnership.Clear();
    }
}