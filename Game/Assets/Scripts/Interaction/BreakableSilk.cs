using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class BreakableSilk : MonoBehaviour
{
    [Tooltip("How hard the player has to hit it (relative speed, tiles per second). Standing or gently walking onto it does not break it.")]
    [SerializeField] private float breakSpeed = 2f;
    [SerializeField] private float shakeTime = 0.12f;
    [SerializeField] private float shakeAmount = 0.05f;
    [SerializeField] private SpriteRenderer visual;

    [Header("Loose ends")]
    [Tooltip("Silk is elastic: each loose end springs back to this fraction of its length.")]
    [SerializeField] private float recoil = 0.65f;
    [SerializeField] private float silkGravity = 4f;
    [SerializeField] private float airDrag = 2.5f;
    [SerializeField] private float snapWhip = 6f;
    [SerializeField] private float drift = 0.6f;
    [SerializeField] private int segments = 10;
    [SerializeField] private float minPieceLength = 0.15f;

    public event Action<BreakableSilk, Vector2> Snapped;

    private enum State { Intact, Shaking, Broken }

    private class LooseEnd
    {
        public Vector2[] points;
        public Vector2[] previous;
        public float segmentLength;
        public LineRenderer line;
        public float seed;
    }

    private static Material threadMaterial;

    private Collider2D silk;
    private State state = State.Intact;
    private float timer;
    private Vector3 basePosition;
    private Vector2 hitPoint;
    private readonly List<LooseEnd> looseEnds = new List<LooseEnd>();

    public bool IsBroken => state == State.Broken;

    private void Awake()
    {
        silk = GetComponent<Collider2D>();
        if (visual == null) visual = GetComponent<SpriteRenderer>();
        basePosition = transform.localPosition;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (state != State.Intact || !collision.collider.CompareTag("Player")) return;
        if (collision.relativeVelocity.magnitude < breakSpeed) return;

        hitPoint = collision.contactCount > 0 ? collision.GetContact(0).point : (Vector2)collision.transform.position;
        state = State.Shaking;
        timer = shakeTime;
    }

    private void Update()
    {
        if (state == State.Shaking)
        {
            timer -= Time.deltaTime;
            transform.localPosition = basePosition + (Vector3)(UnityEngine.Random.insideUnitCircle * shakeAmount);
            if (timer <= 0f) Snap();
        }
        else if (state == State.Broken)
        {
            SwingLooseEnds(Time.deltaTime);
        }
    }

    public void RestoreGap()
    {
        if (IsBroken) return;
        state = State.Broken;
        silk.enabled = false;
        if (visual) visual.enabled = false;
    }

    private void Snap()
    {
        state = State.Broken;
        transform.localPosition = basePosition;
        silk.enabled = false;
        if (visual != null) visual.enabled = false;

        Vector2 dir = transform.right;
        float length = transform.lossyScale.x;
        Vector2 centre = transform.position;
        Vector2 leftEnd = centre - dir * (length * 0.5f);
        Vector2 rightEnd = centre + dir * (length * 0.5f);
        float split = Mathf.Clamp(Vector2.Dot(hitPoint - leftEnd, dir), 0f, length);

        float leftAngle = Mathf.Atan2(dir.y, dir.x);
        AddLooseEnd(leftEnd, leftAngle, split);
        AddLooseEnd(rightEnd, leftAngle + Mathf.PI, length - split);

        Snapped?.Invoke(this, leftEnd + dir * split);
    }

    private void AddLooseEnd(Vector2 anchor, float angle, float pieceLength)
    {
        if (visual == null || pieceLength < minPieceLength) return;

        int count = Mathf.Max(3, segments) + 1;
        Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        float restLength = pieceLength * Mathf.Clamp01(recoil);

        LooseEnd end = new LooseEnd
        {
            points = new Vector2[count],
            previous = new Vector2[count],
            segmentLength = restLength / (count - 1),
            seed = UnityEngine.Random.Range(0f, 100f)
        };

        float dt = 1f / 60f;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)(count - 1);
            Vector2 p = anchor + dir * (pieceLength * t);
            end.points[i] = p;
            Vector2 whip = (-dir * snapWhip + Vector2.up * snapWhip * 0.3f) * t * t;
            end.previous[i] = p - whip * dt;
        }

        GameObject lineObject = new GameObject(name + " (loose end)");
        lineObject.transform.SetParent(transform.parent, false);
        LineRenderer line = lineObject.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.positionCount = count;
        float width = transform.lossyScale.y;
        line.widthCurve = new AnimationCurve(new Keyframe(0f, width), new Keyframe(1f, width * 0.25f));
        line.numCapVertices = 2;
        line.sharedMaterial = ThreadMaterial();
        line.startColor = visual.color;
        line.endColor = new Color(visual.color.r, visual.color.g, visual.color.b, visual.color.a * 0.6f);
        line.sortingLayerID = visual.sortingLayerID;
        line.sortingOrder = visual.sortingOrder;
        end.line = line;

        looseEnds.Add(end);
        DrawLooseEnd(end);
    }

    private void SwingLooseEnds(float dt)
    {
        if (dt <= 0f) return;
        float keep = Mathf.Exp(-airDrag * dt);

        foreach (LooseEnd end in looseEnds)
        {
            Vector2[] p = end.points;
            Vector2[] prev = end.previous;
            float sway = (Mathf.PerlinNoise(Time.time * 0.7f, end.seed) * 2f - 1f) * drift;

            for (int i = 1; i < p.Length; i++)
            {
                Vector2 velocity = (p[i] - prev[i]) * keep;
                prev[i] = p[i];
                p[i] += velocity + new Vector2(sway, -silkGravity) * (dt * dt);
            }

            for (int iteration = 0; iteration < 6; iteration++)
            {
                for (int i = 0; i < p.Length - 1; i++)
                {
                    Vector2 delta = p[i + 1] - p[i];
                    float distance = delta.magnitude;
                    if (distance < 0.0001f) continue;
                    Vector2 fix = delta * ((distance - end.segmentLength) / distance);
                    if (i == 0) p[i + 1] -= fix;
                    else { p[i] += fix * 0.5f; p[i + 1] -= fix * 0.5f; }
                }
            }

            DrawLooseEnd(end);
        }
    }

    private static void DrawLooseEnd(LooseEnd end)
    {
        for (int i = 0; i < end.points.Length; i++)
            end.line.SetPosition(i, end.points[i]);
    }

    private static Material ThreadMaterial()
    {
        if (threadMaterial == null) threadMaterial = new Material(Shader.Find("Sprites/Default"));
        return threadMaterial;
    }
}
