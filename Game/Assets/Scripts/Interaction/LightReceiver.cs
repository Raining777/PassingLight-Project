using System;
using System.Collections;
using UnityEngine;

public class LightReceiver : MonoBehaviour
{
    [Header("Placeholder colours (E will replace these with final art)")]
    [SerializeField] private Color sleepColor = Color.gray;
    [SerializeField] private Color awakeColor = Color.yellow;
    [SerializeField] private Color witheredSleepColor = new Color(0.45f, 0.35f, 0.25f);
    [SerializeField] private SpriteRenderer visual;
    [Tooltip("E's Animator. Left empty, it is found on the Visual (or its children) automatically.")]
    [SerializeField] private Animator animator;
    [Tooltip("Tint the visual with the colours above. Turn off once E's final art is in.")]
    [SerializeField] private bool tintVisual = true;
    [Tooltip("Seconds for the colour to change when woken or put to sleep.")]
    [SerializeField] private float colourFadeTime = 0.25f;

    [Header("Feedback animation (only moves the Visual child, never the collider)")]
    [Tooltip("Turn off if E's Animator already animates the Visual's scale.")]
    [SerializeField] private bool animateVisual = true;
    [SerializeField] private float wakePop = 0.2f;
    [SerializeField] private float sleepDip = 0.1f;
    [SerializeField] private float popDuration = 0.35f;

    [Header("Always awake (environment object)")]
    [Tooltip("Awake from the start, never uses the player's light (E ignores it), and stays awake after a checkpoint.")]
    [SerializeField] private bool alwaysAwake = false;

    [Header("Withered (Level 3): wakes only briefly, then returns the light on its own")]
    [SerializeField] private bool isWithered = false;
    [SerializeField] private float awakeDuration = 4f;

    public bool IsAwake { get; private set; }
    public bool IsWithered => isWithered;
    public float AwakeDuration => awakeDuration;
    
    public Vector3 LightPoint => visual != null ? visual.bounds.center : transform.position;

    public virtual bool CanTakeBack => !alwaysAwake;
    public virtual bool CanReceiveLight => !alwaysAwake;
    public bool AlwaysAwake => alwaysAwake;

    public virtual bool UsesPlayerLight => !alwaysAwake;

    public virtual float OrbTimeScale => 1f;

    public event Action<LightReceiver> Woke;
    public event Action<LightReceiver> Slept;

    public event Action<LightReceiver> LightRefused;

    public static event Action<LightReceiver> LightAutoReturned;

    private Coroutine witherTimer;

    private Color fadeFrom;
    private Color fadeTo;
    private float fadeTimer;

    private bool canAnimate;
    private Vector3 visualBaseScale;
    private Vector3 visualBasePosition;
    private float visualBottom;
    private Vector2 punchAmount;
    private float punchDuration;
    private float punchTimer;

    protected virtual void Awake()
    {
        if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
        if (animator == null && visual != null) animator = visual.GetComponentInChildren<Animator>();
        AnimatorParams.SetBool(animator, AnimatorParams.Withered, isWithered);

        if (visual != null)
        {
            canAnimate = visual.transform != transform && visual.GetComponent<Collider2D>() == null;
            visualBaseScale = visual.transform.localScale;
            visualBasePosition = visual.transform.localPosition;
            visualBottom = visual.sprite != null ? visual.sprite.bounds.min.y : 0f;
        }

        SetAwake(alwaysAwake, false);
        SnapColour();
    }

    protected virtual void Update()
    {
        UpdateColourFade();
        UpdatePunch();
    }

    public void Wake()
    {
        if (IsAwake) return;
        SetAwake(true, true);
        if (isWithered) witherTimer = StartCoroutine(WitherCountdown());
    }

    protected void WakeWithoutLight()
    {
        if (IsAwake) return;
        SetAwake(true, true);
    }

    protected void ReturnLightToPlayer()
    {
        if (!IsAwake) return;
        StopWitherTimer();
        SetAwake(false, true);
        LightAutoReturned?.Invoke(this);
    }

    public void Sleep()
    {
        if (!IsAwake || alwaysAwake) return;
        StopWitherTimer();
        SetAwake(false, true);
    }

    public void ResetToSleep()
    {
        StopWitherTimer();
        SetAwake(alwaysAwake, false);
        SnapColour();
        StopPunch();
        OnReset();
    }

    public void RefuseLight()
    {
        OnLightRefused();
        PunchVisual(new Vector2(0.08f, -0.08f), 0.25f);
        LightRefused?.Invoke(this);
    }

    protected void SetAnimatorTrigger(string name)
    {
        AnimatorParams.SetTrigger(animator, name);
    }

    protected void PunchVisual(Vector2 amount, float duration)
    {
        if (!animateVisual || !canAnimate || duration <= 0f) return;
        punchAmount = amount;
        punchDuration = duration;
        punchTimer = duration;
    }

    private IEnumerator WitherCountdown()
    {
        yield return new WaitForSeconds(awakeDuration);
        witherTimer = null;
        SetAwake(false, true);
        LightAutoReturned?.Invoke(this);
    }

    private void StopWitherTimer()
    {
        if (witherTimer == null) return;
        StopCoroutine(witherTimer);
        witherTimer = null;
    }

    private void SetAwake(bool awake, bool notify)
    {
        IsAwake = awake;
        StartColourFade();
        AnimatorParams.SetBool(animator, AnimatorParams.Awake, awake);

        if (awake) OnWake();
        else OnSleep();

        if (notify)
        {
            if (awake) PunchVisual(new Vector2(wakePop, wakePop), popDuration);
            else PunchVisual(new Vector2(-sleepDip, -sleepDip), popDuration);

            if (awake) Woke?.Invoke(this);
            else Slept?.Invoke(this);
        }
    }


    private Color TargetColour()
    {
        if (IsAwake) return awakeColor;
        return isWithered ? witheredSleepColor : sleepColor;
    }

    private void StartColourFade()
    {
        if (visual == null || !tintVisual) return;
        fadeFrom = visual.color;
        fadeTo = TargetColour();
        fadeTimer = colourFadeTime;
        if (colourFadeTime <= 0f) visual.color = fadeTo;
    }

    private void SnapColour()
    {
        fadeTimer = 0f;
        if (visual != null && tintVisual) visual.color = TargetColour();
    }

    private void UpdateColourFade()
    {
        if (fadeTimer <= 0f || visual == null) return;
        fadeTimer -= Time.deltaTime;
        float t = 1f - Mathf.Clamp01(fadeTimer / colourFadeTime);
        visual.color = Color.Lerp(fadeFrom, fadeTo, t);
    }


    private void UpdatePunch()
    {
        if (punchTimer <= 0f) return;
        punchTimer -= Time.deltaTime;

        float t = 1f - Mathf.Clamp01(punchTimer / punchDuration);
        float wobble = Mathf.Sin(t * Mathf.PI * 2.5f) * (1f - t);

        Vector3 scale = visualBaseScale;
        scale.x *= 1f + punchAmount.x * wobble;
        scale.y *= 1f + punchAmount.y * wobble;
        ApplyVisualScale(scale);

        if (punchTimer <= 0f) StopPunch();
    }

    private void StopPunch()
    {
        punchTimer = 0f;
        if (canAnimate && visual != null) ApplyVisualScale(visualBaseScale);
    }

    private void ApplyVisualScale(Vector3 scale)
    {
        Transform v = visual.transform;
        v.localScale = scale;
        Vector3 pos = visualBasePosition;
        pos.y += visualBottom * (visualBaseScale.y - scale.y);
        v.localPosition = pos;
    }

    protected virtual void OnWake() { }
    protected virtual void OnSleep() { }
    protected virtual void OnReset() { }
    protected virtual void OnLightRefused() { }
}
