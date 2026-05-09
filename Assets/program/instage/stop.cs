using UnityEngine;

public class PauseManager : MonoBehaviour
{
    private bool isPaused = false;
    [Range(0f, 1f)]
    public float slowTimeScale = 0.1f;

    void Update()
    {
        // 1. まずポーズの切り替え判定
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            TogglePause();
        }

        // 2. ポーズ中「でない」時だけ、スローの判定を行う
        if (!isPaused)
        {
            if (Input.GetKey(KeyCode.LeftShift))
            {
                Time.timeScale = slowTimeScale;
                Time.fixedDeltaTime = 0.02f * Time.timeScale;
            }
            else
            {
                Time.timeScale = 1f;
                Time.fixedDeltaTime = 0.02f;
            }
        }
    }

    public void TogglePause()
    {
        isPaused = !isPaused;

        if (isPaused)
        {
            Time.timeScale = 0f;
            // 物理演算も止めるため、ここも0にするのが確実です
            Time.fixedDeltaTime = 0.02f * 0f;
        }
        else
        {
            // ポーズ解除時はスロー判定に任せるため、一旦1に戻す
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
        }
    }
}