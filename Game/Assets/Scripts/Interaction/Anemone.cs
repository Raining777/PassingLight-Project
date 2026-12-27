using System;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(100)]
public class Anemone : LightReceiver
{
    [Header("Tentacles")]
    [SerializeField] private Collider2D tentacleZone;
    [SerializeField] private Transform tentacleVisual;
    [SerializeField] private float outTime = 2f;
    [SerializeField] private float inTime = 1.5f;
    [SerializeField] private float stretchSpeed = 4f;

    [Header("Tentacle colours (placeholder, E will replace these)")]
    [SerializeField] private Color tentacleColor = new Color(0.93f, 0.5f, 0.66f, 0.86f);
    [SerializeField] private Color calmTentacleColor = new Color(0.72f, 0.88f, 0.97f, 0.86f);

    [Header("Grab")]
    [SerializeField] private float pullSpeed = 2f;
    [SerializeField] private float holdTime = 4f;
    [SerializeField] private float releaseCooldown = 1f;
    [SerializeField] private bool lightCalmsIt = true;

    [Header("Breaking free")]
    [SerializeField] private int escapePresses = 4;
    [SerializeField] private float escapeHop = 6f;
    [Tooltip("If ticked, jumping and waiting do not free the player: only giving it light does. " +
             "If the player has no light left to give, it still lets go after Hold Time so nobody gets stuck.")]
    [SerializeField] private bool onlyLightFrees = false;

    public event Action<Anemone> PlayerGrabbed;
    public event Action<Anemone, bool> PlayerReleased;

    public int EscapePressesNeeded => onlyLightFrees ? 0 : escapePresses;
    public int EscapePressesSoFar => escapeCount;
    public Rigidbody2D HeldPlayer => grabbed;
    public bool IsCalmed => Calm;
    public float Reach => tentacleVisual == null ? 0f : Mathf.InverseLerp(.2f * fullTentacleScale.y, fullTentacleScale.y, tentacleVisual.localScale.y);

    private readonly List<Collider2D> hits = new List<Collider2D>();
    private ContactFilter2D everything;
    private SpriteRenderer[] tentacleSprites = new SpriteRenderer[0];

    private Vector3 fullTentacleScale;
    private float cycleTimer;
    private bool tentaclesOut = true;
    private Rigidbody2D grabbed;
    private float holdTimer;
    private float cooldownTimer;
    private int escapeCount;
    private bool breakFree;

    protected override void Awake()
    {
        everything = new ContactFilter2D().NoFilter();
        if (tentacleVisual != null)
        {
            fullTentacleScale = tentacleVisual.localScale;
            tentacleSprites = tentacleVisual.GetComponentsInChildren<SpriteRenderer>(true);
        }
        if (tentacleZone != null)
        {
            tentacleZone.isTrigger = true;
            if (tentacleZone is BoxCollider2D box && tentacleSprites.Length > 1)
            {
                bool painted = GetComponentInChildren<AnemoneMotion>() != null;
                var bounds = tentacleSprites[1].bounds;
                foreach (var tip in tentacleSprites)
                    if (tip.transform != tentacleVisual && (tip.enabled || painted)) bounds.Encapsulate(tip.bounds);
                Vector2 lo = box.transform.InverseTransformPoint(bounds.min);
                Vector2 hi = box.transform.InverseTransformPoint(bounds.max);
                box.offset = (lo+hi)*.5f;
                box.size = new Vector2(Mathf.Abs(hi.x-lo.x), Mathf.Abs(hi.y-lo.y));
            }
        }
        cycleTimer = outTime;
        base.Awake();
    }

    private bool Calm => lightCalmsIt && IsAwake;

    protected override void Update()
    {
        base.Update();
        if (grabbed == null || escapePresses <= 0 || onlyLightFrees || Time.timeScale == 0f) return;

        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W))
        {
            escapeCount++;
            if (escapeCount >= escapePresses) breakFree = true;
        }
    }

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        if (cooldownTimer > 0f) cooldownTimer -= dt;

        if (Calm)
        {
            tentaclesOut = false;
        }
        else
        {
            cycleTimer -= dt;
            if (cycleTimer <= 0f)
            {
                tentaclesOut = !tentaclesOut;
                cycleTimer = tentaclesOut ? outTime : inTime;
            }
        }
        UpdateTentacleVisual(dt);

        if (grabbed != null)
        {
            HoldPlayer(dt);
        }
        else if (tentaclesOut && cooldownTimer <= 0f)
        {
            Rigidbody2D player = FindPlayerInTentacles();
            if (player != null) Grab(player);
        }
    }

    private void Grab(Rigidbody2D player)
    {
        grabbed = player;
        holdTimer = holdTime;
        escapeCount = 0;
        breakFree = false;
        PlayerGrabbed?.Invoke(this);
    }

    private void HoldPlayer(float dt)
    {
        if (breakFree)
        {
            grabbed.velocity = new Vector2(0f, escapeHop);
            Release(true);
            return;
        }

        Vector2 holdPoint = (Vector2)transform.position + Vector2.up * 0.8f;
        grabbed.velocity = Vector2.zero;
        grabbed.position = Vector2.MoveTowards(grabbed.position, holdPoint, pullSpeed * dt);

        holdTimer -= dt;
        bool timedOut = holdTimer <= 0f && (!onlyLightFrees || !PlayerCanGiveLight());
        if (timedOut || Calm) Release(false);
    }

    private bool PlayerCanGiveLight()
    {
        if (grabbed == null) return false;
        PlayerLight light = grabbed.GetComponentInParent<PlayerLight>();
        if (light == null) light = grabbed.GetComponentInChildren<PlayerLight>();
        return light != null && (light.LightCount > 0 || light.IsLightTravelling);
    }

    private void Release(bool escaped)
    {
        grabbed = null;
        breakFree = false;
        cooldownTimer = releaseCooldown;
        PlayerReleased?.Invoke(this, escaped);
    }

    private Rigidbody2D FindPlayerInTentacles()
    {
        if (tentacleZone == null) return null;
        tentacleZone.OverlapCollider(everything, hits);
        foreach (Collider2D hit in hits)
        {
            if (hit.CompareTag("Player") && hit.attachedRigidbody != null) return hit.attachedRigidbody;
        }
        return null;
    }

    private void UpdateTentacleVisual(float dt)
    {
        if (tentacleVisual == null) return;
        Vector3 target = tentaclesOut ? fullTentacleScale : new Vector3(fullTentacleScale.x * 0.2f, fullTentacleScale.y * 0.2f, 1f);
        tentacleVisual.localScale = Vector3.MoveTowards(tentacleVisual.localScale, target, stretchSpeed * dt);
    }

    private void SetTentacleColour(bool calm)
    {
        Color colour = calm ? calmTentacleColor : tentacleColor;
        foreach (SpriteRenderer sprite in tentacleSprites)
        {
            if (sprite != null) sprite.color = colour;
        }
    }

    protected override void OnWake()
    {
        SetTentacleColour(lightCalmsIt);
    }

    protected override void OnSleep()
    {
        SetTentacleColour(false);
    }

    protected override void OnReset()
    {
        grabbed = null;
        breakFree = false;
        escapeCount = 0;
        cooldownTimer = 0f;
        tentaclesOut = true;
        cycleTimer = outTime;
    }
}