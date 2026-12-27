using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class BellVineBend : MonoBehaviour
{
    [SerializeField] private Sprite[] idleFrames;
    [SerializeField] private Sprite[] swingLeftFrames;
    [SerializeField] private Sprite[] swingRightFrames;
    [SerializeField] private Sprite holdFrame;
    [SerializeField] private float idleFps = 8f;
    [SerializeField] private float maxBendSpeed = 110f;
    [SerializeField] private float speedSmoothing = 10f;
    [SerializeField] private Transform pivot;

    private SpriteRenderer spriteRenderer;
    private WindChime chime;
    private float lastAngle;
    private float rawSpeed;
    private float speed;
    private float idleTime;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (pivot == null) pivot = transform.parent;
        chime = GetComponentInParent<WindChime>();
        lastAngle = CurrentAngle();
    }

    private float CurrentAngle()
    {
        return pivot != null ? pivot.localEulerAngles.z : 0f;
    }

    private void FixedUpdate()
    {
        float angle = CurrentAngle();
        rawSpeed = Mathf.DeltaAngle(lastAngle, angle) / Time.fixedDeltaTime;
        lastAngle = angle;
    }

    private void LateUpdate()
    {
        speed = Mathf.Lerp(speed, rawSpeed, 1f - Mathf.Exp(-speedSmoothing * Time.deltaTime));
        bool holding = chime != null && chime.IsHolding;

        if (!holding)
        {
            if (idleFrames == null || idleFrames.Length == 0) return;
            idleTime += Time.deltaTime;
            spriteRenderer.sprite = idleFrames[(int)(idleTime * idleFps) % idleFrames.Length];
            return;
        }

        Sprite[] frames = speed > 0f ? swingRightFrames : swingLeftFrames;
        int count = frames != null ? frames.Length : 0;
        int step = count > 0 ? Mathf.RoundToInt(Mathf.Clamp01(Mathf.Abs(speed) / maxBendSpeed) * count) : 0;

        if (step == 0)
        {
            if (holdFrame != null) spriteRenderer.sprite = holdFrame;
            return;
        }
        spriteRenderer.sprite = frames[step - 1];
    }
}
