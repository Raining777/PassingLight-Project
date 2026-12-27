using System;
using UnityEngine;

public static class HazardEvents
{
    public static event Action<GameObject> PlayerHit;

    public static event Action<Vector2, float, float> PlayerStunned;

    public static void HitPlayer(GameObject source)
    {
        PlayerHit?.Invoke(source);
    }

    public static void StunPlayer(Vector2 sourcePosition, float duration, float strength = 1f)
    {
        PlayerStunned?.Invoke(sourcePosition, duration, Mathf.Clamp01(strength));
    }
}