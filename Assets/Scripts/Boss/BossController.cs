using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class BossController : MonoBehaviour
{
    private enum BossState
    {
        Idle,
        Chase,
        Telegraph,
        Attack,
        Recovery
    }

    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private GameObject attackWarning;

    [Header("Movement")]
    [SerializeField] private float detectRange = 7f;
    [SerializeField] private float attackStartRange = 1.8f;
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float gravity = -20f;

    [Header("Attack")]
    [SerializeField] private float attackRadius = 2.4f;
    [SerializeField] private int attackDamage = 1;
    [SerializeField] private float telegraphTime = 0.8f;
    [SerializeField] private float recoveryTime = 1f;

    private CharacterController controller;
    private PlayerHealth playerHealth;

    private BossState state = BossState.Idle;

    private float stateTimer;
    private float verticalSpeed;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        if (player != null)
            playerHealth = player.GetComponent<PlayerHealth>();

        if (attackWarning != null)
            attackWarning.SetActive(false);
    }

    private void Update()
    {
        Vector3 horizontalVelocity = Vector3.zero;

        if (player == null ||
            playerHealth == null ||
            playerHealth.IsDead)
        {
            if (state != BossState.Idle)
                ChangeState(BossState.Idle);

            ApplyMovement(horizontalVelocity);
            return;
        }

        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;

        float distance = toPlayer.magnitude;

        switch (state)
        {
            case BossState.Idle:

                if (distance <= detectRange)
                    ChangeState(BossState.Chase);

                break;

            case BossState.Chase:

                if (distance <= attackStartRange)
                {
                    ChangeState(BossState.Telegraph);
                }
                else
                {
                    horizontalVelocity =
                        toPlayer.normalized * moveSpeed;
                }

                break;

            case BossState.Telegraph:

                stateTimer -= Time.deltaTime;

                if (stateTimer <= 0f)
                    ChangeState(BossState.Attack);

                break;

            case BossState.Attack:

                PerformAttack();
                ChangeState(BossState.Recovery);

                break;

            case BossState.Recovery:

                stateTimer -= Time.deltaTime;

                if (stateTimer <= 0f)
                    ChangeState(BossState.Chase);

                break;
        }

        ApplyMovement(horizontalVelocity);
    }

    private void ApplyMovement(Vector3 horizontalVelocity)
    {
        if (controller.isGrounded && verticalSpeed < 0f)
            verticalSpeed = -2f;

        verticalSpeed += gravity * Time.deltaTime;

        Vector3 velocity = horizontalVelocity;
        velocity.y = verticalSpeed;

        controller.Move(velocity * Time.deltaTime);
    }

    private void PerformAttack()
    {
        Vector3 difference =
            player.position - transform.position;

        difference.y = 0f;

        if (difference.sqrMagnitude <= attackRadius * attackRadius)
        {
            playerHealth.TakeDamage(attackDamage);
            Debug.Log("Boss Attack Hit!");
        }
        else
        {
            Debug.Log("Boss Attack Miss!");
        }
    }

    private void ChangeState(BossState next)
    {
        state = next;

        if (attackWarning != null)
        {
            attackWarning.SetActive(
                state == BossState.Telegraph
            );
        }

        switch (state)
        {
            case BossState.Telegraph:
                stateTimer = telegraphTime;
                break;

            case BossState.Recovery:
                stateTimer = recoveryTime;
                break;
        }

        Debug.Log($"Boss State: {state}");
    }
}