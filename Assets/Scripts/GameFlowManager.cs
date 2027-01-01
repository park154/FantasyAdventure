using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class GameFlowManager : MonoBehaviour
{
    [SerializeField] private PlayerHealth player;
    [SerializeField] private BossHealth boss;
    [SerializeField] private Image playerHPFill;
    [SerializeField] private Image bossHPFill;
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private TMP_Text victoryText;
    [SerializeField] private TMP_Text defeatText;
    [SerializeField] private Button restartButton;

    private bool finished;

    private void Awake()
    {
        resultPanel.SetActive(false);
        player.HealthChanged += UpdatePlayer;
        boss.HealthChanged += UpdateBoss;
        player.Died += Defeat;
        boss.Died += Victory;
        restartButton.onClick.AddListener(Restart);
    }

    private void Start()
    {
        UpdatePlayer(player.CurrentHP, player.MaxHP);
        UpdateBoss(boss.CurrentHP, boss.MaxHP);
    }

    private void UpdatePlayer(int hp, int max) => playerHPFill.fillAmount = (float)hp / max;
    private void UpdateBoss(int hp, int max) => bossHPFill.fillAmount = (float)hp / max;
    private void Victory() => Finish(true);
    private void Defeat() => Finish(false);

    private void Finish(bool won)
    {
        if (finished) return;
        finished = true;
        victoryText.gameObject.SetActive(won);
        defeatText.gameObject.SetActive(!won);
        resultPanel.SetActive(true);
        Time.timeScale = 0f;
    }

    private void Restart()
    {
        restartButton.interactable = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameObject.scene.path);
    }

    private void OnDestroy()
    {
        if (player)
        {
            player.HealthChanged -= UpdatePlayer;
            player.Died -= Defeat;
        }
        if (boss)
        {
            boss.HealthChanged -= UpdateBoss;
            boss.Died -= Victory;
        }
        if (restartButton) restartButton.onClick.RemoveListener(Restart);
    }
}
