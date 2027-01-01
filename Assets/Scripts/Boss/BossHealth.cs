using System;
using UnityEngine;

public class BossHealth : MonoBehaviour
{
    [SerializeField] private int maxHP = 5;

    private int currentHP;

    public int CurrentHP => currentHP;
    public int MaxHP => maxHP;

    public event Action<int, int> HealthChanged;
    public event Action Died;

    private void Awake()
    {
        maxHP = Mathf.Max(1, maxHP);
        currentHP = maxHP;
    }

    public void TakeDamage(int damage)
    {
        if (currentHP <= 0 || damage <= 0)
            return;

        currentHP = Mathf.Max(0, currentHP - damage);

        HealthChanged?.Invoke(currentHP, maxHP);

        if (currentHP == 0)
        {
            Died?.Invoke();
            Destroy(gameObject);
        }
    }
}