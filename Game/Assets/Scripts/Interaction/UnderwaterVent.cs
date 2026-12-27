using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class UnderwaterVent : MonoBehaviour
{
    [SerializeField] private float liftSpeed = 8f;
    [SerializeField] private float hoverDepth = 0.6f;
    [SerializeField] private float bobAmount = 0.25f;
    [SerializeField] private float bobSpeed = 2f;
    [SerializeField] private float followStrength = 5f;

    private Collider2D column;
    private readonly HashSet<Rigidbody2D> inside = new HashSet<Rigidbody2D>();

    private void Awake()
    {
        column = GetComponent<Collider2D>();
        column.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player") && other.attachedRigidbody != null)
        {
            inside.Add(other.attachedRigidbody);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.attachedRigidbody != null) inside.Remove(other.attachedRigidbody);
    }

    private void FixedUpdate()
    {
        if (inside.Count == 0) return;

        float floatHeight = column.bounds.max.y - hoverDepth + Mathf.Sin(Time.time * bobSpeed) * bobAmount;

        foreach (Rigidbody2D body in inside)
        {
            if (body == null) continue;

            if (body.velocity.y > liftSpeed) continue;

            float verticalSpeed = (floatHeight - body.position.y) * followStrength;
            verticalSpeed = Mathf.Clamp(verticalSpeed, -liftSpeed, liftSpeed);
            body.velocity = new Vector2(body.velocity.x, verticalSpeed);
        }
    }

    private void OnDrawGizmos()
    {
        Vector3 center = transform.position;
        Gizmos.color = new Color(0.6f, 0.9f, 1f);
        Gizmos.DrawLine(center, center + Vector3.up * 1.5f);
        Gizmos.DrawWireSphere(center + Vector3.up * 1.5f, 0.15f);
    }
}