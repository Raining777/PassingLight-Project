using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Crab : LightReceiver
{
    [SerializeField] private float travelDistance = 4f;
    [SerializeField] private float speed = 2f;
    [Tooltip("Collider width in world units, set when the game starts. 0 = keep the collider as drawn in the editor.")]
    [SerializeField] private float colliderWidth = 2.12f;

    private Rigidbody2D body;
    private Collider2D crabCollider;
    private Vector2 startPoint;
    private Vector2 endPoint;
    private bool movingToEnd = true;

    private readonly HashSet<Rigidbody2D> riders = new HashSet<Rigidbody2D>();

    protected override void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;

        crabCollider = GetComponent<Collider2D>();
        if (colliderWidth > 0f) LandingContact.Width(crabCollider, colliderWidth);
        crabCollider.sharedMaterial = new PhysicsMaterial2D("CrabNoFriction") { friction = 0f };

        startPoint = transform.position;
        endPoint = startPoint + Vector2.right * travelDistance;

        base.Awake();
    }

    private void FixedUpdate()
    {
        if (!IsAwake) return;

        Vector2 target = movingToEnd ? endPoint : startPoint;
        Vector2 next = Vector2.MoveTowards(body.position, target, speed * Time.fixedDeltaTime);
        Vector2 step = next - body.position;

        body.MovePosition(next);

        foreach (Rigidbody2D rider in riders)
        {
            if (rider != null) rider.position += step;
        }

        if ((next - target).sqrMagnitude < 0.0001f) movingToEnd = !movingToEnd;
    }

    private void OnCollisionEnter2D(Collision2D collision) => TrackRider(collision);
    private void OnCollisionStay2D(Collision2D collision) => TrackRider(collision);

    private void TrackRider(Collision2D collision)
    {
        Rigidbody2D other = collision.rigidbody;
        if (other == null || other.bodyType != RigidbodyType2D.Dynamic) return;

        bool onTop = LandingContact.FromAbove(collision);
        if (onTop) riders.Add(other);
        else riders.Remove(other);
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.rigidbody != null) riders.Remove(collision.rigidbody);
    }

    protected override void OnReset()
    {
        body.position = startPoint;
        transform.position = startPoint;
        movingToEnd = true;
        riders.Clear();
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 from = Application.isPlaying ? (Vector3)startPoint : transform.position;
        Vector3 to = from + Vector3.right * travelDistance;
        Gizmos.color = new Color(1f, 0.5f, 0.2f);
        Gizmos.DrawLine(from, to);
        Gizmos.DrawWireSphere(to, 0.2f);
    }
}