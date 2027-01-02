using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerMovement3D))]
public class PlayerCombat : MonoBehaviour
{
    [SerializeField] private InputActionReference attackAction;

    [SerializeField] private float attackDistance = 1f;
    [SerializeField] private float attackRadius = 0.9f;
    [SerializeField] private float attackHeight = 1f;
    [SerializeField] private float attackCooldown = 0.5f;
    [SerializeField] private int attackDamage = 1;

    private PlayerMovement3D movement;
    public float LastSwing { get; private set; } = -10f;
    private float nextAttackTime;

    private void Awake()
    {
        movement = GetComponent<PlayerMovement3D>();
    }

    private void OnEnable()
    {
        if (attackAction != null && attackAction.action != null)
            attackAction.action.Enable();
    }

    private void OnDisable()
    {
        if (attackAction != null && attackAction.action != null)
            attackAction.action.Disable();
    }

    private void Update()
    {
        if (attackAction == null || attackAction.action == null)
            return;

        if (attackAction.action.WasPressedThisFrame()
            && Time.time >= nextAttackTime)
        {
            Attack();
            LastSwing = Time.time;
            nextAttackTime = Time.time + attackCooldown;
        }
    }

    private void Attack()
    {
        Vector3 facing = movement.FacingDirection;

        Vector3 center =
            transform.position
            + Vector3.up * attackHeight
            + facing * attackDistance;

        Collider[] hits =
            Physics.OverlapSphere(center, attackRadius);

        HashSet<BossHealth> damaged = new HashSet<BossHealth>();

        foreach (Collider hit in hits)
        {
            BossHealth boss = hit.GetComponentInParent<BossHealth>();

            if (boss == null || !damaged.Add(boss))
                continue;

            Vector3 toBoss = boss.transform.position - transform.position;
            toBoss.y = 0f;

            if (toBoss.sqrMagnitude > 0.001f &&
                Vector3.Dot(facing, toBoss.normalized) <= 0f)
                continue;

            boss.TakeDamage(attackDamage);
        }

        Debug.Log("Player Attack");
    }

    private void OnDrawGizmosSelected()
    {
        PlayerMovement3D m = GetComponent<PlayerMovement3D>();
        Vector3 facing = m != null ? m.FacingDirection : Vector3.back;

        Vector3 center =
            transform.position
            + Vector3.up * attackHeight
            + facing * attackDistance;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(center, attackRadius);
    }
}