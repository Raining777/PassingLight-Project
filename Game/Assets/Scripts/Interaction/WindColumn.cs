using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class WindColumn : MonoBehaviour
{
    [SerializeField] private float liftSpeed = 7f;
    [Tooltip("Distance below the top where the lift eases off, so the player bobs near the top instead of flying out.")]
    [SerializeField] private float slowZone = 1.8f;
    [SerializeField] private float gustStrength = 4.5f;
    [SerializeField] private float gustSpeed = 1.6f;
    [SerializeField] private float sideWobble = 1.6f;
    [SerializeField] private float steer = 10f;

    private BoxCollider2D zone;
    private Rigidbody2D player;
    private Collider2D playerCollider;
    private float seed;
    private GrowingRoot bridge;

    internal bool TryGetRoof(out Bounds roof)
    {
        roof = default;
        if (!bridge || !bridge.isActiveAndEnabled || !bridge.Solid || !bridge.Solid.enabled) return false;
        roof = bridge.Solid.bounds;
        return roof.max.x > zone.bounds.min.x && roof.min.x < zone.bounds.max.x;
    }

    internal float TopAt(float x)
    {
        if (TryGetRoof(out var roof) && x >= roof.min.x && x <= roof.max.x)
            return roof.min.y;
        return zone.bounds.max.y;
    }

    private void Awake()
    {
        zone = GetComponent<BoxCollider2D>();
        zone.isTrigger = true;
        seed = Random.Range(0f, 100f);
    }

    private void Start()
    {
        var bounds = zone.bounds;
        foreach (var root in FindObjectsOfType<GrowingRoot>())
        {
            var start = root.transform.position;
            if (root.gameObject.scene != gameObject.scene || !root.GrowsRight ||
                start.y <= bounds.min.y || start.y >= bounds.max.y ||
                start.x > bounds.min.x || start.x + root.Reach < bounds.min.x) continue;
            bridge = root;
            break;
        }
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null)
        {
            playerCollider = p.GetComponent<Collider2D>();
            player = p.GetComponent<Rigidbody2D>();
        }
    }

    private void FixedUpdate()
    {
        if (player == null || playerCollider == null || player.bodyType != RigidbodyType2D.Dynamic) return;

        Bounds column = zone.bounds;
        Vector3 centre = playerCollider.bounds.center;
        centre.z = column.center.z;
        if (!column.Contains(centre)) return;

        float top = TopAt(centre.x);
        if (centre.y >= top) return;

        float dt = Time.fixedDeltaTime;
        float t = Time.time * gustSpeed;
        float gust = Mathf.PerlinNoise(t, seed) * 2f - 1f;
        float sideGust = Mathf.PerlinNoise(t, seed + 37f) * 2f - 1f;

        float distanceToTop = top - centre.y;
        float target = liftSpeed * Mathf.Clamp01(distanceToTop / slowZone) + gust * gustStrength * 0.5f;

        float vy = Mathf.Lerp(player.velocity.y, target, 1f - Mathf.Exp(-steer * dt));
        vy -= Physics2D.gravity.y * player.gravityScale * dt;
        player.velocity = new Vector2(player.velocity.x, vy);

        player.position += Vector2.right * (sideGust * sideWobble * dt);
    }

    private void OnDrawGizmos()
    {
        BoxCollider2D box = zone != null ? zone : GetComponent<BoxCollider2D>();
        if (box == null) return;
        Bounds b = box.bounds;
        Gizmos.color = new Color(0.8f, 0.95f, 1f, 0.5f);
        Gizmos.DrawWireCube(b.center, b.size);
        Vector3 bottom = new Vector3(b.center.x, b.min.y);
        Vector3 top = new Vector3(b.center.x, b.max.y);
        Gizmos.DrawLine(bottom, top);
        Gizmos.DrawLine(top, top + new Vector3(-0.3f, -0.4f));
        Gizmos.DrawLine(top, top + new Vector3(0.3f, -0.4f));
        Gizmos.color = new Color(0.8f, 0.95f, 1f, 0.25f);
        Gizmos.DrawLine(new Vector3(b.min.x, b.max.y - slowZone), new Vector3(b.max.x, b.max.y - slowZone));
    }
}
