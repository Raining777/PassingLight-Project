using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class DryLeaf : LightReceiver
{
    [Header("Crumbling")]
    [SerializeField] private float crumbleDelay = 0.6f;
    [SerializeField] private float shakeAmount = 0.06f;
    [SerializeField] private float fallDistance = 3f;
    [SerializeField] private float fallTime = 0.8f;
    [SerializeField] private float regrowTime = 3f;

    [Header("Lent light")]
    [SerializeField] private float returnDistance = 2.5f;
    [SerializeField] private float unusedReturnTime = 6f;

    private enum State { Resting, Trembling, Falling, Gone }

    private Collider2D leafCollider;
    private Transform visualTransform;
    private SpriteRenderer visualRenderer;
    private Vector3 visualBase;
    private Quaternion visualBaseRotation;
    private Collider2D playerCollider;
    private State state = State.Resting;
    private float timer;
    private float fadeIn = 1f;
    private bool playerCameClose;
    private float lentTimer;

    protected override void Awake()
    {
        leafCollider = GetComponent<Collider2D>();
        visualRenderer = GetComponentInChildren<SpriteRenderer>();
        if (visualRenderer != null)
        {
            visualTransform = visualRenderer.transform;
            visualBase = visualTransform.localPosition;
            visualBaseRotation = visualTransform.localRotation;
        }
        base.Awake();
    }

    private void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null) playerCollider = p.GetComponent<Collider2D>();
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (state != State.Resting || IsAwake || !collision.collider.CompareTag("Player")) return;
        bool onTop = LandingContact.FromAbove(collision);
        if (!onTop) return;
        state = State.Trembling;
        timer = crumbleDelay;
    }

    protected override void Update()
    {
        base.Update();
        float dt = Time.deltaTime;

        switch (state)
        {
            case State.Trembling:
                if (IsAwake) { StopTrembling(); break; }
                timer -= dt;
                float strength = 1f - Mathf.Clamp01(timer / crumbleDelay);
                if (visualTransform != null)
                    visualTransform.localPosition = visualBase + (Vector3)(Random.insideUnitCircle * shakeAmount * (0.4f + strength));
                if (timer <= 0f) Drop();
                break;

            case State.Falling:
                timer += dt;
                float t = Mathf.Clamp01(timer / fallTime);
                if (visualTransform != null)
                {
                    visualTransform.localPosition = visualBase + new Vector3(Mathf.Sin(t * 6f) * 0.3f, -fallDistance * t * t, 0f);
                    visualTransform.localRotation = visualBaseRotation * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 5f) * 35f);
                }
                SetAlpha(1f - t);
                if (t >= 1f) { state = State.Gone; timer = regrowTime; }
                break;

            case State.Gone:
                timer -= dt;
                if (timer <= 0f && (playerCollider == null || !PlayerOverlapsLeaf())) GrowBack();
                break;

            default:
                if (fadeIn < 1f)
                {
                    fadeIn = Mathf.MoveTowards(fadeIn, 1f, dt / 0.3f);
                    SetAlpha(fadeIn);
                }
                break;
        }

        TryReturnLight(dt);
    }

    private void Drop()
    {
        state = State.Falling;
        timer = 0f;
        leafCollider.enabled = false;
    }

    private void GrowBack()
    {
        state = State.Resting;
        leafCollider.enabled = true;
        if (visualTransform != null)
        {
            visualTransform.localPosition = visualBase;
            visualTransform.localRotation = visualBaseRotation;
        }
        fadeIn = 0f;
        SetAlpha(0f);
    }

    private void StopTrembling()
    {
        state = State.Resting;
        if (visualTransform != null) visualTransform.localPosition = visualBase;
    }

    private bool PlayerOverlapsLeaf()
    {
        return leafCollider.bounds.Intersects(playerCollider.bounds);
    }

    private void SetAlpha(float a)
    {
        if (visualRenderer == null) return;
        Color c = visualRenderer.color;
        c.a = a;
        visualRenderer.color = c;
    }


    protected override void OnWake()
    {
        playerCameClose = false;
        lentTimer = 0f;
    }

    private void TryReturnLight(float dt)
    {
        if (!IsAwake || AlwaysAwake || playerCollider == null) return;
        lentTimer += dt;

        Vector2 centre = leafCollider.bounds.center;
        bool near = Vector2.Distance(centre, playerCollider.ClosestPoint(centre)) <= returnDistance;
        if (near) playerCameClose = true;

        if ((playerCameClose && !near) || (!playerCameClose && lentTimer > unusedReturnTime))
            ReturnLightToPlayer();
    }

    protected override void OnReset()
    {
        GrowBack();
        fadeIn = 1f;
        SetAlpha(1f);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.9f, 0.3f, 0.35f);
        Gizmos.DrawWireSphere(transform.position, returnDistance);
    }
}
