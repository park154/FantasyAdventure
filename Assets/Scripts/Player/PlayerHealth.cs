using System;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private int maxHP = 3;

    private int currentHP;

    public int CurrentHP => currentHP;
    public int MaxHP => maxHP;
    public bool IsDead { get; private set; }

    public event Action<int, int> HealthChanged;
    public event Action Died;

    private void Awake()
    {
        maxHP = Mathf.Max(1, maxHP);
        currentHP = maxHP;
    }

    public void TakeDamage(int damage)
    {
        if (IsDead || damage <= 0)
            return;

        currentHP = Mathf.Max(0, currentHP - damage);

        HealthChanged?.Invoke(currentHP, maxHP);

        if (currentHP == 0)
        {
            IsDead = true;
            Died?.Invoke();

            GetComponent<PlayerMovement3D>().enabled = false;
            GetComponent<PlayerCombat>().enabled = false;
        }
    }
}