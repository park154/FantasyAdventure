using UnityEngine;

[RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
public class MoonFighter : MonoBehaviour
{
    public Sprite[] frames;
    public Transform target;
    public GameObject circle, line;
    public float frame;
    Animator anim;
    SpriteRenderer art;
    PlayerMovement3D movement;
    PlayerCombat combat;
    Vector3 previous;
    int facing, action = -1;
    float holdUntil, lastSwing = -10;
    bool warning;
    static readonly string[] States = {"Idle", "Move", "Attack_01", "Attack_02"};

    void Awake()
    {
        anim = GetComponent<Animator>();
        art = GetComponent<SpriteRenderer>();
        movement = GetComponentInParent<PlayerMovement3D>();
        combat = GetComponentInParent<PlayerCombat>();
        previous = transform.parent.position;
        if (!movement) GetComponentInParent<BossHealth>().HealthChanged += Flash;
    }

    float flashUntil;
    void Flash(int hp, int max) => flashUntil = Time.time + .12f;

    void Update()
    {
        if (Time.timeScale == 0) return;
        var pos = transform.parent.position;
        var step = pos - previous;
        previous = pos;
        step.y = 0;
        int next = step.sqrMagnitude > .000001f ? 1 : 0;
        var dir = movement ? movement.FacingDirection : target.position - pos;
        bool start = false;
        if (combat && combat.LastSwing != lastSwing)
        {
            lastSwing = combat.LastSwing;
            holdUntil = lastSwing + .4f;
            next = 2;
            start = true;
        }
        if (!combat)
        {
            bool active = circle.activeSelf || line.activeSelf;
            if (active && !warning)
            {
                next = line.activeSelf ? 3 : 2;
                if (next == 3) dir = line.transform.forward;
                start = true;
            }
            if (active) holdUntil = Time.time + .22f;
            warning = active;
        }
        if (!start && Time.time < holdUntil) return;
        if (combat && start)
        {
            resumeStride = action == 1 || step.sqrMagnitude > .000001f;
            lead = action == 1 ? frame : 0;
        }
        facing = Direction(dir);
        if (next == action && !start) return;
        bool resume = combat && action == 2 && resumeStride && next == 1;
        transition = next == 1 && !resume ? 1 : next == 0 && action == 1 ? 2 : 0;
        changedAt = Time.time;
        action = next;
        string state = movement && next != 0 ? (next == 1 ? "Run" : "Attack") : States[next];
        anim.Play(state, 0, resume ? GaitPhase() : 0);
    }
    public Sprite[] runFrames;
    public Sprite[] stepAttacks;
    public Sprite[] dashCuts = new Sprite[0];
    public Sprite[] stops = new Sprite[0];
    bool resumeStride;
    int transition;
    float changedAt, lead;

    static int Direction(Vector3 dir) => Mathf.Abs(dir.x) > Mathf.Abs(dir.z)
        ? (dir.x > 0 ? 1 : 3) : (dir.z > 0 ? 2 : 0);

    // Preserve the fractional stride through both animation state changes.
    float GaitPhase() => Mathf.Repeat(lead / 8f + (Time.time - lastSwing) / .48f, 1f);

    void LateUpdate()
    {
        if (action < 0) return;
        art.flipX = facing == 3;
        int direction = facing == 3 ? 1 : facing;
        float elapsed = Time.time - changedAt;
        if (combat && transition != 0 && stops.Length == 12 && elapsed < .10f)
            art.sprite = stops[direction * 4 + (transition - 1) * 2 + (elapsed < .05f ? 0 : 1)];
        else if (combat && action == 2 && stepAttacks != null && stepAttacks.Length > 0)
        {
            int count = stepAttacks.Length / 15;
            art.sprite = stepAttacks[(12 + direction) * count + Mathf.Clamp((int)frame, 0, count - 1)];
        }
        else if (action == 1 && runFrames != null && runFrames.Length > 0)
        {
            int count = runFrames.Length / 3;
            art.sprite = runFrames[direction * count + Mathf.Clamp((int)frame, 0, count - 1)];
        }
        else
        {
            int stride = !combat && action >= 2 ? (frames.Length - 48) / 6 : 8;
            int offset = action < 2 ? action * 24 : 48 + (action - 2) * 3 * stride;
            art.sprite = frames[offset + direction * stride + Mathf.Clamp((int)frame, 0, stride - 1)];
        }
        art.color = Time.time < flashUntil ? new Color(1,.45f,.45f) : Color.white;
        art.sortingOrder = 500 - Mathf.RoundToInt(transform.position.z * 20);
    }
}