using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Jellyfish : BounceFlower
{
    [SerializeField] private float riseHeight = 1f;
    [SerializeField] private float riseSpeed = 1.5f;
    [SerializeField] private float bobAmount = 0.15f;
    [SerializeField] private float bobSpeed = 2f;

    private Rigidbody2D body;
    private Vector2 restPoint;
    private float currentLift;

    protected override void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        restPoint = transform.position;
        base.Awake();
    }

    private void FixedUpdate()
    {
        float targetLift = IsAwake ? riseHeight : 0f;
        currentLift = Mathf.MoveTowards(currentLift, targetLift, riseSpeed * Time.fixedDeltaTime);

        float bob = IsAwake ? Mathf.Sin(Time.time * bobSpeed) * bobAmount : 0f;
        body.MovePosition(restPoint + Vector2.up * (currentLift + bob));
    }

    protected override void OnReset()
    {
        base.OnReset();
        currentLift = 0f;
        body.position = restPoint;
        transform.position = restPoint;
    }
}