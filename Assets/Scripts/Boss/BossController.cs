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

    private enum AttackPattern
    {
        CircleSlam,
        ForwardStrike
    }

    [Header("Second Attack")]
    [SerializeField] private GameObject lineWarning;
    [SerializeField] private float lineAttackWidth = 2f;
    [SerializeField] private float lineAttackLength = 3.5f;

    private AttackPattern selectedPattern;
    private Vector3 lockedAttackDirection = Vector3.forward;
    private bool nextAttackIsLine = false;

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

        if (lineWarning != null)
        {
            lineWarning.SetActive(false);
        }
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
                        CourtPillar.ChaseDirection(controller, toPlayer) * moveSpeed;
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

        bool isHit = false;

        if (selectedPattern == AttackPattern.CircleSlam)
        {
            isHit =
                difference.sqrMagnitude
                <= attackRadius * attackRadius;
        }
        else
        {
            float forwardDistance =
                Vector3.Dot(difference, lockedAttackDirection);

            Vector3 rightDirection =
                Vector3.Cross(Vector3.up, lockedAttackDirection);

            float sideDistance = Mathf.Abs(
                Vector3.Dot(difference, rightDirection)
            );

            isHit =
                forwardDistance >= 0f &&
                forwardDistance <= lineAttackLength &&
                sideDistance <= lineAttackWidth * 0.5f;
        }

        if (isHit)
        {
            playerHealth.TakeDamage(attackDamage);
            Debug.Log($"Boss {selectedPattern}: Hit!");
        }
        else
        {
            Debug.Log($"Boss {selectedPattern}: Miss!");
        }
    }

    private void ChangeState(BossState next)
    {
        state = next;

        if (attackWarning != null)
            attackWarning.SetActive(false);

        if (lineWarning != null)
            lineWarning.SetActive(false);

        switch (state)
        {
            case BossState.Telegraph:

                stateTimer = telegraphTime;

                selectedPattern = nextAttackIsLine
                    ? AttackPattern.ForwardStrike
                    : AttackPattern.CircleSlam;

                nextAttackIsLine = !nextAttackIsLine;

                Vector3 toPlayer =
                    player.position - transform.position;

                toPlayer.y = 0f;

                if (toPlayer.sqrMagnitude > 0.001f)
                    lockedAttackDirection = toPlayer.normalized;

                if (selectedPattern == AttackPattern.CircleSlam)
                {
                    if (attackWarning != null)
                        attackWarning.SetActive(true);
                }
                else
                {
                    if (lineWarning != null)
                    {
                        Vector3 center =
                            transform.position
                            + lockedAttackDirection
                            * (lineAttackLength * 0.5f);

                        center.y = transform.position.y + 0.04f;

                        lineWarning.transform.SetPositionAndRotation(
                            center,
                            Quaternion.LookRotation(lockedAttackDirection)
                        );

                        lineWarning.transform.localScale =
                            new Vector3(
                                lineAttackWidth,
                                0.02f,
                                lineAttackLength
                            );

                        lineWarning.SetActive(true);
                    }
                }

                break;

            case BossState.Recovery:
                stateTimer = recoveryTime;
                break;
        }

        Debug.Log($"Boss State: {state}, Pattern: {selectedPattern}");
    }
}