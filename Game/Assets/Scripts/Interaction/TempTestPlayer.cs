using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class TempTestPlayer : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 6f;
    [Tooltip("How fast extra speed from a launch (willow, wind chime) eases back to normal. Same rule as B's PlayerController.")]
    [SerializeField] private float boostDecay = 8f;
    [SerializeField] private float jumpVelocity = 12f;
    [SerializeField] private int maxJumps = 2;

    [Header("Stun (eel shock)")]
    [SerializeField] private Vector2 stunKnockback = new Vector2(6f, 5f);
    [SerializeField] private Color stunColor = new Color(1f, 1f, 0.4f);

    [Header("Placeholder look (E will replace this)")]
    [SerializeField] private Color brightColor = new Color(0.3f, 0.6f, 1f);
    [SerializeField] private Color dimColor = new Color(0.15f, 0.25f, 0.45f);

    private Rigidbody2D body;
    private Collider2D bodyCollider;
    private SpriteRenderer spriteRenderer;
    private PlayerLight playerLight;
    private int jumpsLeft;
    private Vector2 respawnPoint;
    private float stunTimer;
    private Color normalColor;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        playerLight = GetComponent<PlayerLight>();
        jumpsLeft = maxJumps;
        respawnPoint = transform.position;
        normalColor = brightColor;
    }

    private void OnEnable()
    {
        if (playerLight != null) playerLight.LightCountChanged += UpdateBrightness;
        HazardEvents.PlayerHit += OnHitByHazard;
        HazardEvents.PlayerStunned += OnStunned;
    }

    private void OnDisable()
    {
        if (playerLight != null) playerLight.LightCountChanged -= UpdateBrightness;
        HazardEvents.PlayerHit -= OnHitByHazard;
        HazardEvents.PlayerStunned -= OnStunned;
    }

    private void UpdateBrightness(int current, int max)
    {
        normalColor = current > 0 ? brightColor : dimColor;
        if (spriteRenderer != null && stunTimer <= 0f) spriteRenderer.color = normalColor;
    }

    private void OnHitByHazard(GameObject hazard)
    {
        stunTimer = 0f;
        body.velocity = Vector2.zero;
        body.position = respawnPoint;
        if (playerLight != null) playerLight.ResetAllLight();
    }

    private void OnStunned(Vector2 sourcePos, float duration, float strength)
    {
        float side = Mathf.Sign(transform.position.x - sourcePos.x);
        if (side == 0f) side = 1f;
        body.velocity = new Vector2(stunKnockback.x * side, stunKnockback.y) * strength;
    stunTimer = duration;
    }

    private bool JumpPressed() => Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W);

    private void Update()
    {
        if (stunTimer > 0f)
        {
            stunTimer -= Time.deltaTime;

            float slowedX = Mathf.MoveTowards(body.velocity.x, 0f, 15f * Time.deltaTime);
            body.velocity = new Vector2(slowedX, body.velocity.y);

            if (spriteRenderer != null)
            {
                bool flashOn = Mathf.Repeat(Time.time * 12f, 1f) > 0.5f;
                spriteRenderer.color = flashOn ? stunColor : normalColor;
                if (stunTimer <= 0f) spriteRenderer.color = normalColor;
            }
            return;
        }

        float x = Input.GetAxisRaw("Horizontal");
        float vx = body.velocity.x;
        if (Mathf.Abs(vx) > moveSpeed && (x == 0f || Mathf.Sign(x) == Mathf.Sign(vx)))
        {
            vx = Mathf.MoveTowards(vx, Mathf.Sign(vx) * moveSpeed, boostDecay * Time.deltaTime);
        }
        else
        {
            vx = x * moveSpeed;
        }
        body.velocity = new Vector2(vx, body.velocity.y);

        if (IsGrounded() && body.velocity.y <= 0.1f)
        {
            jumpsLeft = maxJumps;
        }

        if (JumpPressed() && jumpsLeft > 0)
        {
            body.velocity = new Vector2(body.velocity.x, jumpVelocity);
            jumpsLeft--;
        }
    }

    private bool IsGrounded()
    {
        Bounds b = bodyCollider.bounds;
        Vector2 center = new Vector2(b.center.x, b.min.y - 0.05f);
        Vector2 size = new Vector2(b.size.x * 0.9f, 0.1f);

        foreach (Collider2D hit in Physics2D.OverlapBoxAll(center, size, 0f))
        {
            if (hit != bodyCollider && !hit.isTrigger) return true;
        }
        return false;
    }
}