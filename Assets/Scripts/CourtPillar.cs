using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(CapsuleCollider))]
public sealed class CourtPillar : MonoBehaviour
{
    static readonly List<CourtPillar> active = new List<CourtPillar>();
    CapsuleCollider body;

    void OnEnable()
    {
        body = GetComponent<CapsuleCollider>();
        active.Add(this);
    }

    void OnDisable() => active.Remove(this);

    // Steer around the nearest column crossing the chase segment.
    public static Vector3 ChaseDirection(CharacterController agent, Vector3 delta)
    {
        Vector3 forward = delta.normalized;
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        Vector3 result = forward;
        float nearest = delta.magnitude;
        foreach (var column in active)
        {
            Vector3 offset = column.transform.position - agent.transform.position;
            float along = Vector3.Dot(offset, forward);
            if (along <= 0 || along >= nearest) continue;
            float side = Vector3.Dot(offset, right);
            float radius = column.body.radius + agent.radius + .1f;
            if (Mathf.Abs(side) >= radius || along > radius + 1.2f) continue;
            nearest = along;
            float turn = (radius - Mathf.Abs(side)) / Mathf.Max(.12f, along - radius);
            result = (forward - right * Mathf.Sign(side) * turn).normalized;
        }
        return result;
    }
}