using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WindChime : LightReceiver
{
    [Header("Parts")]
    [SerializeField] private Transform pivot;
    [SerializeField] private Transform rope;
    [SerializeField] private Transform bell;

    [Header("Light")]
    [Tooltip("First chime of a row: lit from the start and never needs the player's light.")]
    [SerializeField] private bool startsLit = false;
    [Tooltip("Lent light returns once the player is this far from the bell (tiles). Keep it above PlayerLight's Interact Range.")]
    [SerializeField] private float returnDistance = 2.5f;
    [Tooltip("If the player never comes close after lending the light, it still returns after this many seconds.")]
    [SerializeField] private float unusedReturnTime = 4f;

    [Header("Willow: grab anywhere along the rope")]
    [Tooltip("0 = only the hook at the bottom (wind chime). 0.5 = anywhere on the lower half of the rope (willow).")]
    [Range(0f, 1f)]
    [SerializeField] private float grabAlongRope = 0f;
    [Tooltip(">= 0: lent light flies back this many seconds after the player lets go (willow: 0.6). Below 0: it returns once the player has moved away.")]
    [SerializeField] private float returnLightAfterRelease = -1f;
    [Tooltip("Top speed when letting go (tiles per second). 0 = no limit.")]
    [SerializeField] private float maxReleaseSpeed = 0f;

    [Header("Catching")]
    [SerializeField] private float grabRadius = 0.7f;
    [SerializeField] private float hangBelowBell = 0.6f;
    [SerializeField] private float regrabDelay = 0.4f;
    [Tooltip("Light flies to a chime this much faster than usual (0.3 = 3 times faster), so it is lit before the player falls past.")]
    [SerializeField] private float lightArrivalScale = 0.3f;
    [Tooltip("Right after being lit, the chime catches the player from further away and pulls them in.")]
    [SerializeField] private float arrivalGrabRadius = 1.8f;
    [SerializeField] private float arrivalGrabTime = 0.6f;
    [SerializeField] private float pullInSpeed = 18f;

    [Header("Swing")]
    [SerializeField] private float swingGravity = 20f;
    [SerializeField] private float pumpStrength = 12f;
    [SerializeField] private float damping = 0.6f;
    [SerializeField] private float maxAngle = 70f;
    [SerializeField] private float windSway = 3f;

    [Header("Weight of the player")]
    [Tooltip("Degrees the chime leans towards the side the player grabbed from, while the player hangs on it.")]
    [SerializeField] private float weightLean = 12f;
    [Tooltip("Extra swing when the player grabs it, towards the side they came from.")]
    [SerializeField] private float catchKick = 1.5f;
    [Tooltip("How far the chime dips down for a moment when caught (tiles).")]
    [SerializeField] private float catchDip = 0.3f;
    [Tooltip("How far it stays stretched down while the player hangs (tiles).")]
    [SerializeField] private float hangingSag = 0.1f;
    [SerializeField] private float sagSpring = 60f;
    [SerializeField] private float sagDamping = 7f;

    [Header("Falling sparkles while swinging")]
    [Tooltip("Particle System under the Pivot. Emits more the faster the chime swings with the player on it.")]
    [SerializeField] private ParticleSystem sparkles;
    [SerializeField] private float sparklesPerSwing = 30f;
    [SerializeField] private float maxSparkles = 45f;
    [SerializeField] private float minSwingSpeed = 0.2f;
    [SerializeField] private int catchBurst = 10;
    [SerializeField] private int jumpOffBurst = 6;

    [Header("Jumping off")]
    [SerializeField] private float jumpOffVelocity = 9f;
    [SerializeField] private float swingCarry = 1.2f;
    [Tooltip("Sideways speed when jumping off while holding left / right (tiles per second).")]
    [SerializeField] private float jumpOffSideSpeed = 7f;
    [Tooltip("Seconds after jumping off before the player's own movement takes over again, so the launch is not cancelled.")]
    [SerializeField] private float launchTime = 0.3f;

    [Header("Player scripts paused while hanging")]
    [Tooltip("Movement scripts on the player, turned off while hanging. PlayerLight stays on so E still works.")]
    [SerializeField] private string[] movementScripts = { "PlayerController", "TempTestPlayer" };

    public override bool UsesPlayerLight => base.UsesPlayerLight && !startsLit;
    public override bool CanTakeBack => base.CanTakeBack && !startsLit;
    private bool PermanentlyLit => startsLit || AlwaysAwake;
    public override float OrbTimeScale => lightArrivalScale;
    public bool IsHolding => player != null && hanging;

    private float ropeLength;
    private float angle;
    private float angularVelocity;
    private float regrabTimer;
    private bool mustLeaveFirst;
    private float holdDistance;
    private float releaseReturnTimer;
    private float arrivalTimer;
    private bool playerCameClose;
    private float lentTimer;
    private float leanSide;
    private float sag;
    private float sagVelocity;
    private float bellLocalX;
    private float bellLocalZ;

    private Rigidbody2D player;
    private Collider2D playerCollider;
    private bool hanging;
    private RigidbodyType2D playerBodyType;
    private readonly List<MonoBehaviour> pausedScripts = new List<MonoBehaviour>();
    private Transform playerTransform;

    protected override void Awake()
    {
        if (pivot == null) pivot = transform;
        ropeLength = bell != null ? Mathf.Max(0.5f, -pivot.InverseTransformPoint(bell.position).y) : 2f;
        if (bell != null)
        {
            bellLocalX = bell.localPosition.x;
            bellLocalZ = bell.localPosition.z;
        }
        FitRope(ropeLength);
        base.Awake();
    }

    private void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null)
        {
            playerTransform = p.transform;
            playerCollider = p.GetComponent<Collider2D>();
        }
        if (startsLit) WakeWithoutLight();
    }

    protected override void Update()
    {
        base.Update();

        if (hanging && Time.timeScale > 0f &&
            (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)))
        {
            Release(true);
        }
    }

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        if (regrabTimer > 0f) regrabTimer -= dt;
        if (arrivalTimer > 0f) arrivalTimer -= dt;

        Swing(dt);
        Sag(dt);
        UpdateSparkles();
        if (hanging) HoldPlayer();
        else
        {
            TryCatchPlayer();
            TryReturnLight(dt);
        }
    }


    private void Swing(float dt)
    {
        float restAngle = hanging ? leanSide * weightLean * Mathf.Deg2Rad : 0f;
        float length = SwingLength();
        float accel = -(swingGravity / length) * Mathf.Sin(angle - restAngle) - damping * angularVelocity;

        if (hanging)
        {
            float input = Input.GetAxisRaw("Horizontal");
            accel += input * pumpStrength / length;
        }
        else
        {
            float target = Mathf.Sin(Time.time * 1.3f + transform.position.x) * windSway * Mathf.Deg2Rad;
            accel += (target - angle) * 2f;
        }

        angularVelocity += accel * dt;
        angle += angularVelocity * dt;

        float limit = maxAngle * Mathf.Deg2Rad;
        if (Mathf.Abs(angle) > limit)
        {
            angle = Mathf.Sign(angle) * limit;
            angularVelocity = 0f;
        }

        pivot.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg);
    }

    private void UpdateSparkles()
    {
        if (sparkles == null) return;

        float speed = Mathf.Abs(angularVelocity);
        float rate = hanging && IsAwake && speed > minSwingSpeed
            ? Mathf.Min(maxSparkles, speed * sparklesPerSwing)
            : 0f;

        ParticleSystem.EmissionModule emission = sparkles.emission;
        emission.rateOverTime = rate;
        if (rate > 0f && !sparkles.isPlaying) sparkles.Play();
    }

    private void BurstSparkles(int count)
    {
        if (sparkles != null && count > 0) sparkles.Emit(count);
    }

    private void Sag(float dt)
    {
        float target = hanging ? hangingSag : 0f;
        float accel = (target - sag) * sagSpring - sagVelocity * sagDamping;
        sagVelocity += accel * dt;
        sag += sagVelocity * dt;

        if (bell != null) bell.localPosition = new Vector3(bellLocalX, -(ropeLength + sag), bellLocalZ);
        FitRope(ropeLength + sag);
    }

    private Vector2 BellPoint() => bell != null ? (Vector2)bell.position : (Vector2)transform.position;
    private Vector2 Anchor() => pivot != null ? (Vector2)pivot.position : (Vector2)transform.position;
    private Vector2 RopeDirection() => new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle));
    private bool RopeMode => grabAlongRope > 0f;

    private float SwingLength() => hanging && RopeMode ? Mathf.Max(0.5f, holdDistance) : ropeLength;

    private Vector2 GrabPointFor(Vector2 playerCentre)
    {
        if (!RopeMode) return BellPoint();
        Vector2 a = Anchor();
        Vector2 dir = RopeDirection();
        float full = ropeLength + sag;
        float along = Mathf.Clamp(Vector2.Dot(playerCentre - a, dir), full * (1f - grabAlongRope), full);
        return a + dir * along;
    }


    private void TryCatchPlayer()
    {
        if (!IsAwake || regrabTimer > 0f || playerCollider == null || !playerCollider.enabled) return;

        Vector2 bellPoint = GrabPointFor(playerCollider.bounds.center);
        float radius = arrivalTimer > 0f ? Mathf.Max(grabRadius, arrivalGrabRadius) : grabRadius;
        float distance = Vector2.Distance(bellPoint, playerCollider.ClosestPoint(bellPoint));

        if (mustLeaveFirst)
        {
            if (distance > grabRadius + 0.3f) mustLeaveFirst = false;
            return;
        }
        if (distance > radius) return;

        player = playerCollider.attachedRigidbody;
        if (player == null) return;

        holdDistance = Vector2.Distance(Anchor(), bellPoint);
        hanging = true;

        Vector2 tangent = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        angularVelocity = Vector2.Dot(player.velocity, tangent) / SwingLength();
        leanSide = player.position.x < bellPoint.x ? -1f : 1f;
        angularVelocity += leanSide * catchKick;
        sagVelocity -= catchDip * sagSpring * 0.25f;

        pausedScripts.Clear();
        foreach (MonoBehaviour script in player.GetComponents<MonoBehaviour>())
        {
            if (script.enabled && System.Array.IndexOf(movementScripts, script.GetType().Name) >= 0)
            {
                script.enabled = false;
                pausedScripts.Add(script);
            }
        }
        playerBodyType = player.bodyType;
        player.bodyType = RigidbodyType2D.Kinematic;
        player.velocity = Vector2.zero;
        hanging = true;
        playerCameClose = true;
        PunchVisual(new Vector2(0.15f, -0.15f), 0.3f);
        BurstSparkles(catchBurst);
    }

    private void HoldPlayer()
    {
        if (player == null) { hanging = false; return; }

        Vector2 target = RopeMode
            ? Anchor() + RopeDirection() * holdDistance
            : BellPoint() + Vector2.down * hangBelowBell;

        if (Vector2.Distance(player.position, target) > 3f) { Release(false); return; }

        player.velocity = Vector2.zero;
        player.MovePosition(Vector2.MoveTowards(player.position, target, pullInSpeed * Time.fixedDeltaTime));
    }

    private void Release(bool jumped)
    {
        if (!hanging) return;
        hanging = false;
        regrabTimer = regrabDelay;
        mustLeaveFirst = true;
        if (jumped) BurstSparkles(jumpOffBurst);
        if (!PermanentlyLit && returnLightAfterRelease >= 0f) releaseReturnTimer = Mathf.Max(0.0001f, returnLightAfterRelease);

        if (player != null)
        {
            player.bodyType = playerBodyType;
            Vector2 swingVelocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (angularVelocity * SwingLength());
            if (jumped)
            {
                float vx = swingVelocity.x * swingCarry;

                float input = Input.GetAxisRaw("Horizontal");
                if (input != 0f)
                {
                    float sameWay = Mathf.Sign(vx) == Mathf.Sign(input) ? Mathf.Abs(vx) : 0f;
                    vx = Mathf.Sign(input) * Mathf.Max(sameWay, jumpOffSideSpeed);
                }
                else if (Mathf.Abs(vx) > 1f)
                {
                    vx = Mathf.Sign(vx) * Mathf.Max(Mathf.Abs(vx), jumpOffSideSpeed);
                }

                float vy = Mathf.Max(swingVelocity.y * swingCarry, 0f) + jumpOffVelocity;
                Vector2 launch = new Vector2(vx, vy);
                if (maxReleaseSpeed > 0f) launch = Vector2.ClampMagnitude(launch, maxReleaseSpeed);
                player.velocity = launch;
            }
            else
            {
                player.velocity = Vector2.zero;
            }
            StartCoroutine(ResumeScripts(player.gameObject, jumped ? launchTime : 0f));
        }
        player = null;
    }

    private IEnumerator ResumeScripts(GameObject playerObject, float delay)
    {
        List<MonoBehaviour> scripts = new List<MonoBehaviour>(pausedScripts);
        pausedScripts.Clear();
        if (delay > 0f) yield return new WaitForSeconds(delay);
        else yield return null;
        foreach (MonoBehaviour script in scripts)
        {
            if (script != null) script.enabled = true;
        }
        if (playerObject != null) playerObject.SendMessage("ResetJumps", SendMessageOptions.DontRequireReceiver);
    }


    private void TryReturnLight(float dt)
    {
        if (PermanentlyLit || !IsAwake || playerTransform == null) return;

        lentTimer += dt;

        if (releaseReturnTimer > 0f)
        {
            releaseReturnTimer -= dt;
            if (releaseReturnTimer <= 0f) ReturnLightToPlayer();
            return;
        }

        Vector2 bellPoint = BellPoint();
        Vector2 playerPoint = playerCollider != null ? (Vector2)playerCollider.ClosestPoint(bellPoint) : (Vector2)playerTransform.position;
        bool near = Vector2.Distance(bellPoint, playerPoint) <= returnDistance;
        if (near) playerCameClose = true;

        bool leftAfterUse = returnLightAfterRelease < 0f && playerCameClose && !near;
        bool neverUsed = !playerCameClose && lentTimer > unusedReturnTime;
        if (leftAfterUse || neverUsed) ReturnLightToPlayer();
    }

    protected override void OnWake()
    {
        playerCameClose = false;
        lentTimer = 0f;
        releaseReturnTimer = 0f;
        if (!PermanentlyLit) arrivalTimer = arrivalGrabTime;
    }

    protected override void OnSleep()
    {
        if (hanging) Release(false);
    }

    protected override void OnReset()
    {
        Release(false);
        angle = 0f;
        angularVelocity = 0f;
        mustLeaveFirst = false;
        sag = 0f;
        sagVelocity = 0f;
        if (startsLit) WakeWithoutLight();
    }


    private void FitRope(float length)
    {
        if (rope == null) return;
        rope.localPosition = new Vector3(0f, -length * 0.5f, 0f);
        Vector3 s = rope.localScale;
        rope.localScale = new Vector3(s.x, length, s.z);
    }

    private void OnValidate()
    {
        if (bell == null || pivot == null) return;
        ropeLength = Mathf.Max(0.5f, -pivot.InverseTransformPoint(bell.position).y);
        FitRope(ropeLength);
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 b = bell != null ? bell.position : transform.position;
        Gizmos.color = Color.yellow;
        if (grabAlongRope > 0f)
        {
            Vector3 top = pivot != null ? pivot.position : transform.position;
            Vector3 from = Vector3.Lerp(top, b, 1f - grabAlongRope);
            Gizmos.DrawLine(from + Vector3.left * grabRadius, b + Vector3.left * grabRadius);
            Gizmos.DrawLine(from + Vector3.right * grabRadius, b + Vector3.right * grabRadius);
            Gizmos.DrawWireSphere(from, grabRadius);
        }
        Gizmos.DrawWireSphere(b, grabRadius);
        if (!startsLit && !AlwaysAwake && returnLightAfterRelease < 0f)
        {
            Gizmos.color = new Color(1f, 0.9f, 0.3f, 0.35f);
            Gizmos.DrawWireSphere(b, returnDistance);
        }
    }
}
