using System;
using UnityEngine;

public class BounceFlower : LightReceiver
{
    [SerializeField] private float bounceVelocity = 14f;

    [Header("Touch to wake")]
    [Tooltip("On: lights up when touched and does not use the player's light. Off: needs the light from E.")]
    [SerializeField] private bool wakeOnTouch = true;
    [Tooltip("How far to the side (tiles from the flower's edge) the player can be before it starts to go dark. Height does not matter, so bouncing keeps it lit.")]
    [SerializeField] private float stayLitRange = 1.5f;
    [Tooltip("Seconds the flower stays lit after the player has moved out of range.")]
    [SerializeField] private float stayLitAfterLeaving = 0.8f;

    [Header("Squash when the player bounces")]
    [SerializeField] private Vector2 bounceSquash = new Vector2(0.3f, -0.35f);
    [SerializeField] private float squashDuration = 0.4f;

    public event Action<BounceFlower> Bounced;

    public override bool UsesPlayerLight => base.UsesPlayerLight && !wakeOnTouch;

    private Collider2D flowerCollider;
    private Transform player;
    private float sleepTimer;
    private Transform petals;
    private SpriteRenderer bloom;

    protected override void Awake()
    {
        flowerCollider = GetComponent<Collider2D>();
        if (this is Jellyfish) LandingContact.Width(flowerCollider, 2.12f);
        else
        {
            var art = transform.Find("BounceFlowerVisual");
            if (art)
            {
                LandingContact.Width(flowerCollider, 1.32f);
                petals = new GameObject("Petal alignment").transform;
                petals.SetParent(art.parent, false);
                petals.localPosition = art.localPosition;
                bloom = art.GetComponent<SpriteRenderer>();
                art.SetParent(petals, false);
                art.localPosition = Vector3.zero;
                petals.localScale = new Vector3(.84f, .67f, 1f);
                petals.position += Vector3.left * .19f;
            }
        }
        base.Awake();
    }

    protected override void Update()
    {
        base.Update();

        if (petals && (!bloom || !bloom.sprite || bloom.sprite.border.w <= 0))
        {
            var scale = petals.localScale;
            scale.y = Mathf.MoveTowards(scale.y, IsAwake ? .47f : .67f, Time.deltaTime);
            petals.localScale = scale;
        }

        if (!wakeOnTouch || AlwaysAwake || !IsAwake || player == null) return;

        if (PlayerIsNear())
        {
            sleepTimer = stayLitAfterLeaving;
            return;
        }

        sleepTimer -= Time.deltaTime;
        if (sleepTimer <= 0f)
        {
            player = null;
            Sleep();
        }
    }

    private void LateUpdate()
    {
        if (!bloom || !bloom.sprite) return;
        if (bloom.sprite.border.w > 0)
        {
            if (bloom.drawMode == SpriteDrawMode.Sliced) return;
            bloom.drawMode = SpriteDrawMode.Sliced;
            float height = bloom.sprite.rect.height / bloom.sprite.pixelsPerUnit;
            bloom.size = new Vector2(bloom.sprite.rect.width / bloom.sprite.pixelsPerUnit, height * .64f);
            petals.localScale = new Vector3(.84f, .82f, 1);
        }
        else if (bloom.drawMode != SpriteDrawMode.Simple)
        {
            bloom.drawMode = SpriteDrawMode.Simple;
            petals.localScale = new Vector3(.84f, .47f, 1);
        }
    }

    private Rigidbody2D launched;

    protected void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.rigidbody == launched) launched = null;
    }

    protected void OnCollisionEnter2D(Collision2D collision)
    {
        if (!collision.collider.CompareTag("Player")) return;

        if (wakeOnTouch)
        {
            player = collision.transform;
            sleepTimer = stayLitAfterLeaving;
            WakeWithoutLight();
        }

        TryBounce(collision);
    }

    protected void OnCollisionStay2D(Collision2D collision)
    {
        if (collision.collider.CompareTag("Player")) TryBounce(collision);
    }

    private void TryBounce(Collision2D collision)
    {
        if (!IsAwake || !LandingContact.FromAbove(collision)) return;

        Rigidbody2D playerBody = collision.rigidbody;
        if (!playerBody) return;
        if (launched == playerBody) return;
        launched = playerBody;
        playerBody.velocity = new Vector2(playerBody.velocity.x, bounceVelocity);
        PunchVisual(bounceSquash, squashDuration);
        SetAnimatorTrigger(AnimatorParams.Bounce);
        Bounced?.Invoke(this);
    }

    private bool PlayerIsNear()
    {
        Bounds b = flowerCollider.bounds;
        float x = player.position.x;
        float sideways = Mathf.Max(0f, Mathf.Max(b.min.x - x, x - b.max.x));
        return sideways <= stayLitRange;
    }

    protected override void OnReset()
    {
        launched = null;
        player = null;
        sleepTimer = 0f;
    }

    private void OnDrawGizmosSelected()
    {
        if (!wakeOnTouch) return;
        Collider2D c = flowerCollider != null ? flowerCollider : GetComponent<Collider2D>();
        if (c == null) return;
        Bounds b = c.bounds;
        Gizmos.color = new Color(1f, 0.9f, 0.3f, 0.6f);
        float left = b.min.x - stayLitRange;
        float right = b.max.x + stayLitRange;
        Gizmos.DrawLine(new Vector3(left, b.min.y), new Vector3(left, b.max.y + 4f));
        Gizmos.DrawLine(new Vector3(right, b.min.y), new Vector3(right, b.max.y + 4f));
    }
}
