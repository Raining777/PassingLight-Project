using UnityEngine;

[DefaultExecutionOrder(100)]
[RequireComponent(typeof(SpriteRenderer))]
public class BackgroundParallax : MonoBehaviour
{
    [Tooltip("要跟随的摄像机。留空则用 Main Camera。")]
    public Camera targetCamera;

    [Header("摄像机活动范围（世界坐标，摄像机中心点）")]
    [Tooltip("摄像机中心最左/最下能到的位置")]
    public Vector2 cameraMin = new Vector2(-9f, -3f);
    [Tooltip("摄像机中心最右/最上能到的位置")]
    public Vector2 cameraMax = new Vector2(60f, 7f);

    [Header("大小")]
    [Tooltip("背景高度 = 屏幕高度 × 这个倍数。必须大于 1；越大，上下移动越明显，但画面也越放大。")]
    [Min(1.01f)] public float coverHeight = 1.15f;
    [Tooltip("背景宽度至少 = 屏幕宽度 × 这个倍数（防止超宽屏露边）。")]
    [Min(1.01f)] public float minCoverWidth = 1.05f;

    SpriteRenderer sr;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (targetCamera == null) targetCamera = Camera.main;
    }

    void LateUpdate()
    {
        if (targetCamera == null || sr == null || sr.sprite == null) return;

        float viewH = targetCamera.orthographicSize * 2f;
        float viewW = viewH * targetCamera.aspect;
        Vector2 spriteSize = sr.sprite.bounds.size;

        float scale = Mathf.Max(viewH * coverHeight / spriteSize.y,
                                viewW * minCoverWidth / spriteSize.x);
        transform.localScale = new Vector3(scale, scale, 1f);

        float slackX = spriteSize.x * scale - viewW;
        float slackY = spriteSize.y * scale - viewH;

        Vector3 cam = targetCamera.transform.position;
        float tx = InverseLerpSafe(cameraMin.x, cameraMax.x, cam.x);
        float ty = InverseLerpSafe(cameraMin.y, cameraMax.y, cam.y);

        Vector3 pos = transform.position;
        pos.x = cam.x + Mathf.Lerp(slackX * 0.5f, -slackX * 0.5f, tx);
        pos.y = cam.y + Mathf.Lerp(slackY * 0.5f, -slackY * 0.5f, ty);
        transform.position = pos;
    }

    static float InverseLerpSafe(float a, float b, float v)
    {
        return Mathf.Approximately(a, b) ? 0.5f : Mathf.InverseLerp(a, b, v);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 c = new Vector3((cameraMin.x + cameraMax.x) * 0.5f, (cameraMin.y + cameraMax.y) * 0.5f, 0f);
        Vector3 s = new Vector3(Mathf.Abs(cameraMax.x - cameraMin.x), Mathf.Abs(cameraMax.y - cameraMin.y), 0f);
        Gizmos.DrawWireCube(c, s);
    }
}
