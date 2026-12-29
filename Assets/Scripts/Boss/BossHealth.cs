using UnityEngine;

public class BossHealth : MonoBehaviour
{
    [SerializeField] private int maxHP = 5;

    private int currentHP;

    private void Awake()
    {
        currentHP = maxHP;
    }

    public void TakeDamage(int damage)
    {
        if (currentHP <= 0 || damage <= 0)
            return;

        currentHP = Mathf.Max(0, currentHP - damage);

        Debug.Log($"Boss HP: {currentHP}/{maxHP}");

        if (currentHP == 0)
        {
            Debug.Log("Boss Defeated");
            Destroy(gameObject);
        }
    }
}