using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    // ==========================================
    // 1. PLAYER LIVES & CHECKPOINT SETTINGS
    // ==========================================
    [Header("Player Lives & Checkpoint")]
    [SerializeField] private int startLives = 3;
    private int life;
    public int Life => life;

    private Vector3 checkPoint;

    [Header("References")]
    public Player player;

    // ==========================================
    // 2. PAUSE & SETTINGS SYSTEM (ระบบหยุดเกม)
    // ==========================================
    [Header("Pause UI Reference")]
    [SerializeField] private GameObject pauseMenuUI;
    private bool isPaused = false;

    // ==========================================
    // 3. WIN & LOSE SFX SETTINGS (เสียงชนะ/แพ้)
    // ==========================================
    [Header("Win & Lose Audio")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip winClip;
    [SerializeField] private AudioClip loseClip;

    // ==========================================
    // UNITY LIFECYCLE METHODS
    // ==========================================
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (sfxSource == null)
        {
            sfxSource = GetComponent<AudioSource>();
        }
    }

    private void Start()
    {
        life = startLives;

        if (player == null)
        {
            player = FindAnyObjectByType<Player>();
        }

        if (player != null)
        {
            checkPoint = player.transform.position;
        }

        UpdateLifeUI();

        if (pauseMenuUI != null)
        {
            pauseMenuUI.SetActive(false);
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (isPaused)
            {
                ResumeGame();
            }
            else
            {
                PauseGame();
            }
        }
    }

    // ==========================================
    // CHECKPOINT & RESPAWN METHODS
    // ==========================================
    public void SetCheckPoint(Vector3 pos)
    {
        checkPoint = pos;
        Debug.Log("Checkpoint Updated at: " + pos);
    }

    public void OnPlayerTakeDamage()
    {
        life--;
        life = Mathf.Max(life, 0);

        UpdateLifeUI();

        if (life <= 0)
        {
            ShowLoseScreen();
            Debug.Log("Game Over! Out of lives.");
        }
        else
        {
            RespawnInstantly();
        }
    }

    private void RespawnInstantly()
    {
        if (player != null)
        {
            player.RespawnAt(checkPoint);
            Debug.Log("Player respawned instantly at checkpoint!");
        }
    }

    // ==========================================
    // PAUSE & MOUSE CURSOR CONTROL METHODS
    // ==========================================
    public void ResumeGame()
    {
        if (pauseMenuUI != null)
        {
            pauseMenuUI.SetActive(false);
        }

        Time.timeScale = 1f;
        isPaused = false;

        // ซ่อนและล็อกเมาส์กลับสำหรับควบคุมมุมกล้อง 3D (เปิดใช้ตามต้องการ)
        // Cursor.lockState = CursorLockMode.Locked;
        // Cursor.visible = false;
    }

    public void PauseGame()
    {
        if (pauseMenuUI != null)
        {
            pauseMenuUI.SetActive(true);
        }

        Time.timeScale = 0f;
        isPaused = true;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // ==========================================
    // WIN, LOSE & SCENE FLOW METHODS
    // ==========================================
    public void OnEnterWinZone()
    {
        ShowWinScreen();
    }

    public void ShowWinScreen()
    {
        PlaySFX(winClip);

        Time.timeScale = 0f;
        SetEnablePlayer(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (UIManager.Instance != null)
        {
            UIManager.Instance.SetVisibleWinPanel(true);
        }
    }

    public void ShowLoseScreen()
    {
        PlaySFX(loseClip);

        Time.timeScale = 0f;
        SetEnablePlayer(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (UIManager.Instance != null)
        {
            UIManager.Instance.SetVisibleLosePanel(true);
        }
    }

    public void RestartLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void LoadLevelByIndex(int buildIndex)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(buildIndex);
    }

    public void QuitToMainMenu(string menuSceneName)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(menuSceneName);
    }

    // ==========================================
    // UTILITY METHODS
    // ==========================================
    public void SetEnablePlayer(bool enable)
    {
        if (player != null)
        {
            player.enabled = enable;
        }
    }

    private void UpdateLifeUI()
    {
        if (UIManager.Instance != null)
        {
            UIManager.Instance.UpdateLifeUI(life);
        }
    }

    private void PlaySFX(AudioClip clip)
    {
        if (sfxSource != null && clip != null)
        {
            sfxSource.PlayOneShot(clip);
        }
    }
}