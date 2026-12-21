using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Основной UI во время игры")]
    public Text scoreText;
    public Text presentText;
    public Text timerText;

    [Header("Плашка проигрыша (Game Over)")]
    public GameObject gameOverPanel;
    public Text finalTimeText;
    public Text finalPresentsText;
    public Text bestPresentsText;

    [Header("Настройки скорости по таймеру")]
    public float startSpeed = 5.0f;
    public float comfortableSpeed = 10.5f;
    public float uncappedMaxSpeed = 18.0f;

    [Header("Тайминги (в секундах)")]
    public float rampUpTime = 240f;
    public float limitReleaseTime = 600f;
    public float postLimitAccel = 0.05f;

    [Header("Эффекты")]
    public Transform cameraTransform;
    public float shakeDuration = 0.25f;
    public float shakeMagnitude = 0.2f;

    public float GameTime { get; private set; }
    public float CurrentSpeed { get; private set; }
    public int Score { get; private set; }
    public int Presents { get; private set; }
    public int BestPresents { get; private set; }
    public bool IsRunning { get; private set; }

    private float scoreAccumulator;
    private int lastDisplayedScore = -1;
    private int lastDisplayedSecond = -1;

    private const string BestPresentsKey = "BestPresentsRecord";

    void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        Application.targetFrameRate = 60;
        BestPresents = PlayerPrefs.GetInt(BestPresentsKey, 0);
    }

    void Start()
    {
        IsRunning = true;
        GameTime = 0f;
        CurrentSpeed = startSpeed;
        Presents = 0;

        if (presentText != null) presentText.text = "0";
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        UpdateTimerUI(0);
    }

    void Update()
    {
        if (!IsRunning) return;

        float dt = Mathf.Max(0f, Time.deltaTime);
        GameTime += dt;

        UpdateSpeed();
        UpdateTimerDisplay();

        scoreAccumulator += CurrentSpeed * 10f * dt;
        Score = Mathf.FloorToInt(scoreAccumulator);

        if (Score != lastDisplayedScore)
        {
            lastDisplayedScore = Score;
            if (scoreText != null)
                scoreText.text = Score.ToString();
        }
    }

    void UpdateSpeed()
    {
        if (GameTime <= rampUpTime)
        {
            float t = Mathf.SmoothStep(0f, 1f, GameTime / rampUpTime);
            CurrentSpeed = Mathf.Lerp(startSpeed, comfortableSpeed, t);
        }
        else if (GameTime <= limitReleaseTime)
        {
            CurrentSpeed = comfortableSpeed;
        }
        else
        {
            float extraTime = Mathf.Max(0f, GameTime - limitReleaseTime);
            CurrentSpeed = Mathf.Min(uncappedMaxSpeed, comfortableSpeed + extraTime * postLimitAccel);
        }
    }

    void UpdateTimerDisplay()
    {
        int totalSeconds = Mathf.Max(0, Mathf.FloorToInt(GameTime));

        if (totalSeconds != lastDisplayedSecond)
        {
            lastDisplayedSecond = totalSeconds;
            UpdateTimerUI(totalSeconds);
        }
    }

    void UpdateTimerUI(int totalSeconds)
    {
        if (timerText == null) return;

        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;
        timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
    }

    public void AddPresent(int amount)
    {
        Presents += amount;
        if (presentText != null)
            presentText.text = Presents.ToString();
    }

    public void GameOver()
    {
        if (!IsRunning) return;
        IsRunning = false;

        bool isNewRecord = false;
        if (Presents > BestPresents)
        {
            BestPresents = Presents;
            PlayerPrefs.SetInt(BestPresentsKey, BestPresents);
            PlayerPrefs.Save();
            isNewRecord = true;
        }

        if (cameraTransform != null)
            StartCoroutine(ShakeCamera());

        StartCoroutine(ShowGameOverDelayed(0.6f, isNewRecord));
    }

    IEnumerator ShowGameOverDelayed(float delay, bool isNewRecord)
    {
        yield return new WaitForSeconds(delay);

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);

            int totalSeconds = Mathf.Max(0, Mathf.FloorToInt(GameTime));
            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;

            if (finalTimeText != null)
                finalTimeText.text = string.Format("Время: {0:00}:{1:00}", minutes, seconds);

            if (finalPresentsText != null)
                finalPresentsText.text = "Подарки: " + Presents;

            if (bestPresentsText != null)
            {
                bestPresentsText.text = isNewRecord
                    ? "Рекорд подарков: " + BestPresents + " (Новый рекорд!)"
                    : "Рекорд подарков: " + BestPresents;
            }
        }
    }

    IEnumerator ShakeCamera()
    {
        Vector3 origPos = cameraTransform.localPosition;
        float elapsed = 0f;

        while (elapsed < shakeDuration)
        {
            float x = Random.Range(-1f, 1f) * shakeMagnitude;
            float y = Random.Range(-1f, 1f) * shakeMagnitude;
            cameraTransform.localPosition = origPos + new Vector3(x, y, 0f);

            elapsed += Time.deltaTime;
            yield return null;
        }

        cameraTransform.localPosition = origPos;
    }

    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
