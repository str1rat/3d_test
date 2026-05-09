using UnityEngine;

public class CameraHorizontalOrbit : MonoBehaviour
{
    public Transform target;
    public float distance = 50.0f;
    public float xSpeed = 120.0f;

    [Header("角度の設定")]
    public float fixedVerticalAngle = 30.0f; // 上下の角度をここで固定

    [Header("ズームの設定")]
    public float zoomSpeed = 10.0f;
    public float minDistance = 50.0f;
    public float maxDistance = 100.0f;

    private float x = 0.0f;

    void Start()
    {
        // 初期状態の角度を取得
        Vector3 angles = transform.eulerAngles;
        x = angles.y;
    }

    void LateUpdate()
    {
        if (target == null) return;

        // --- 左右回転の処理（右ドラッグ） ---
        if (Input.GetMouseButton(1))
        {
            x += Input.GetAxis("Mouse X") * xSpeed * 0.02f;
        }

        // --- ズームの処理（ホイール） ---
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        distance -= scroll * zoomSpeed;
        distance = Mathf.Clamp(distance, minDistance, maxDistance);

        // --- 位置と回転の適用 ---
        // Y軸（上下）は fixedVerticalAngle で固定、X軸（左右）だけ変数 x で動かす
        Quaternion rotation = Quaternion.Euler(fixedVerticalAngle, x, 0);
        Vector3 position = rotation * new Vector3(0.0f, 0.0f, -distance) + target.position;

        transform.rotation = rotation;
        transform.position = position;
    }
}