using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class WaterCurrent : MonoBehaviour
{
    [SerializeField] private Vector2 direction = Vector2.left;
    [SerializeField] private float strength = 3f;

    private readonly HashSet<Rigidbody2D> inside = new HashSet<Rigidbody2D>();

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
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

        Vector2 step = direction.normalized * strength * Time.fixedDeltaTime;
        foreach (Rigidbody2D body in inside)
        {
            if (body != null) body.position += step;
        }
    }

    private void OnDrawGizmos()
    {
        Vector3 center = transform.position;
        Vector3 end = center + (Vector3)direction.normalized * 1.5f;
        Gizmos.color = new Color(0.3f, 0.8f, 1f);
        Gizmos.DrawLine(center, end);
        Gizmos.DrawWireSphere(end, 0.15f);
    }
}