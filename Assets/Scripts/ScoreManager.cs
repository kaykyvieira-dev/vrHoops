using UnityEngine;
using TMPro;

public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance { get; private set; }

    [Header("Placar (World Space UI)")]
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private string prefix = "Pontos: ";

    [Header("Som de Cesta (Opcional)")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip scoreClip;

    private int score;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        UpdateUI();
    }

    public void AddPoint(int amount = 1)
    {
        score += amount;
        UpdateUI();

        if (audioSource != null && scoreClip != null)
            audioSource.PlayOneShot(scoreClip);
    }

    public void ResetScore()
    {
        score = 0;
        UpdateUI();
    }

    private void UpdateUI()
    {
        if (scoreText != null)
            scoreText.text = prefix + score;
    }
}