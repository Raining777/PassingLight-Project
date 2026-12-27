using UnityEngine;

public class BackgroundPreviewPan : MonoBehaviour
{
    public float speed = 8f;
    public Vector2 min = new Vector2(-12f, -5f);
    public Vector2 max = new Vector2(63f, 9f);

    void Update()
    {
        Vector3 p = transform.position;
        p.x += Input.GetAxisRaw("Horizontal") * speed * Time.deltaTime;
        p.y += Input.GetAxisRaw("Vertical") * speed * Time.deltaTime;
        p.x = Mathf.Clamp(p.x, min.x, max.x);
        p.y = Mathf.Clamp(p.y, min.y, max.y);
        transform.position = p;
    }
}
