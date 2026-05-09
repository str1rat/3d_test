using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class CountryBehavior : MonoBehaviour
{
    [Header("UI設定")]
    public string myCountryName;
    public TextMeshProUGUI uiText;

    [Header("システム情報（自動設定）")]
    public int countryID;
    public int stepFromStart = -1; // スタート地点からの距離（難易度Lv）
    public int continentSize;      // 所属する大陸の大きさ（国の数）
    public List<CountryBehavior> neighbors = new List<CountryBehavior>();

    [Header("地理フラグ")]
    public bool isCoastal;   // 外海に面しているか
    public bool isLakeside;  // 内陸の湖に面しているか
    public bool isPlayer;    // プレイヤーの領土
    public bool isBoss;      // ボスの領土

    [Header("ステージ設定")]
    public int stageSeed;
    public string stageSceneName = "instage";

    [Header("地形情報")]
    public Color dominantColor; // 地形の代表色

    [Header("色設定")]
    public Color hoverColor = Color.yellow;
    public Color playerColor = Color.blue;
    public Color bossColor = Color.red;
    public Color defaultColor = Color.white;
    public Color disableColor = Color.gray;

    private Renderer _renderer;
    private Color _baseColor;

    void Awake()
    {
        _renderer = GetComponent<Renderer>();
    }

    // 色更新メソッド（ContinentDeformerから呼ばれる）
    public void UpdateColor()
    {
        if (_renderer == null) _renderer = GetComponent<Renderer>();

        if (isBoss) _baseColor = bossColor;
        else if (isPlayer) _baseColor = playerColor;
        else _baseColor = defaultColor;

        if (_renderer.sharedMaterial != null)
        {
            _renderer.sharedMaterial.color = _baseColor;
        }
    }

    void OnMouseEnter()
    {
        // カーソルを乗せたときの色変更
        if (_renderer != null) _renderer.material.color = hoverColor;

        if (uiText != null)
        {
            // 1. 領土の状態
            string status = isPlayer ? "【領土】" : (CanAttack() ? "【攻撃可能】" : "【移動不可】");

            // 2. 地理情報（沿岸・湖畔）
            string geoInfo = "";
            if (isCoastal) geoInfo += " <color=#00FFFF>【沿岸】</color>"; // 水色で表示
            if (isLakeside) geoInfo += " <color=#00FF00>【湖畔】</color>"; // 緑色で表示

            // 3. 地形の色（16進数カラーコード）
            string colorHex = ColorUtility.ToHtmlStringRGB(dominantColor);

            // テキスト組み立て
            // <nobr>は改行禁止タグです
            uiText.text = $"{status}{geoInfo}\n" +
                          $"{myCountryName}\n" +
                          $"ID:{countryID} / Lv:{stepFromStart}\n" +
                          $"<color=#{colorHex}>■</color> <nobr>地形カラー</nobr>";
        }
    }

    void OnMouseExit()
    {
        // 色とテキストを元に戻す
        if (_renderer != null) _renderer.material.color = _baseColor;
        if (uiText != null) uiText.text = "";
    }

    // クリック判定
    void OnMouseDown()
    {
        // 1. すでに自分の国なら何もしない
        if (isPlayer)
        {
            Debug.Log("ここは既に我が領土です。");
            return;
        }

        // 2. 隣接チェック
        if (!CanAttack())
        {
            Debug.Log("隣接する領土がないため、進軍できません！");
            return;
        }

        // 3. 攻め込めるならシーン遷移
        Debug.Log($"{myCountryName} (ID:{countryID}) へ出撃します！");

        // どの国を攻めるかGameDataに保存
        GameData.TargetCountryID = countryID;

        // シーン遷移
        SceneManager.LoadScene(stageSceneName);
    }

    // 「攻め込める条件」を判定する関数
    public bool CanAttack()
    {
        // 隣の国リストを見て、ひとつでも「isPlayer（自分の国）」があればOK
        foreach (var neighbor in neighbors)
        {
            if (neighbor.isPlayer) return true;
        }
        return false;
    }
}