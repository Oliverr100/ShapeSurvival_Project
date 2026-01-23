using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class GameManager : MonoBehaviour
{
    [Header("UI References")]
    public TMP_Text scoreText;
    public TMP_Text bestTimeText;
    public TMP_Text gameOverText;
    public GameObject restartButton;
    public GameObject homeButton;

    [Header("Game Settings")]
    public bool isGameOver = false;
    private float score;

    void Start()
    {
        score = 0;
        isGameOver = false;

        if (gameOverText != null) gameOverText.gameObject.SetActive(false);
        if (restartButton != null) restartButton.SetActive(false);

        UpdateBestTimeUI();

        if (homeButton != null) homeButton.SetActive(false);
    }

    void Update()
    {
        if (!isGameOver)
        {
            score += Time.deltaTime;
            if (scoreText != null)
                scoreText.text = "Time: " + score.ToString("F1");
        }
    }

    public void GameOver()
    {
        isGameOver = true;

        float currentBest = PlayerPrefs.GetFloat("BestTime", 0);
        bool isNewRecord = score > currentBest;

        if (isNewRecord)
        {
            PlayerPrefs.SetFloat("BestTime", score);
            PlayerPrefs.Save();
        }

        if (restartButton != null) restartButton.SetActive(true);
        if (homeButton != null) homeButton.SetActive(true);
        if (gameOverText != null) gameOverText.gameObject.SetActive(true);

        if (isNewRecord)
        {
            gameOverText.text = "<color=yellow>Congrats!\nNew RECORD YAY</color>\n<color=white>Survived: " + score.ToString("F1") + "s</color>";
        }
        else
        {
            gameOverText.text = "GAME OVER\n<color=white>Survived: " + score.ToString("F1") + "s</color>";
        }

        UpdateBestTimeUI();
    }

    void UpdateBestTimeUI()
    {
        if (bestTimeText != null)
        {
            float best = PlayerPrefs.GetFloat("BestTime", 0);
            bestTimeText.text = "Best: " + best.ToString("F1");
        }
    }

    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
    public void GoToMainMenu()
    {
        SceneManager.LoadScene(0);
    }
}