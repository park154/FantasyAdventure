using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private int maxHP = 3;

    private int currentHP;

    public bool IsDead { get; private set; }

    private void Awake()
    {
        currentHP = maxHP;
    }

    public void TakeDamage(int damage)
    {
        if (IsDead || damage <= 0)
            return;

        currentHP = Mathf.Max(0, currentHP - damage);

        Debug.Log($"Player HP: {currentHP}/{maxHP}");

        if (currentHP == 0)
        {
            IsDead = true;

            GetComponent<PlayerMovement3D>().enabled = false;
            GetComponent<PlayerCombat>().enabled = false;

            Debug.Log("Player Defeated");
        }
    }
}