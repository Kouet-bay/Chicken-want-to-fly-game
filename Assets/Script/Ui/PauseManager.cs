using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseManager : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject pauseMenuUI;
    [SerializeField] private GameObject settingsUi;
    [SerializeField] private GameObject pauseSideGuideUI; // รูป + Text ที่วางข้างๆ ตอน Pause

    private bool isPaused = false;

    private void Start()
    {
        if (pauseMenuUI != null) pauseMenuUI.SetActive(false);
        if (settingsUi != null) settingsUi.SetActive(false);
        if (pauseSideGuideUI != null) pauseSideGuideUI.SetActive(false);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (isPaused)
            {
                if (settingsUi != null && settingsUi.activeSelf)
                {
                    CloseSettings();
                }
                else
                {
                    ResumeGame();
                }
            }
            else
            {
                PauseGame();
            }
        }
    }

    public void PauseGame()
    {
        if (pauseMenuUI != null) pauseMenuUI.SetActive(true);
        if (settingsUi != null) settingsUi.SetActive(false);
        if (pauseSideGuideUI != null) pauseSideGuideUI.SetActive(true);

        Time.timeScale = 0f;
        isPaused = true;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ResumeGame()
    {
        if (pauseMenuUI != null) pauseMenuUI.SetActive(false);
        if (settingsUi != null) settingsUi.SetActive(false);
        if (pauseSideGuideUI != null) pauseSideGuideUI.SetActive(false);

        Time.timeScale = 1f;
        isPaused = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void OpenSettings()
    {
        if (settingsUi != null) settingsUi.SetActive(true);
    }

    public void CloseSettings()
    {
        if (settingsUi != null) settingsUi.SetActive(false);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void QuitToMainMenu(string menuSceneName)
    {
        if (pauseSideGuideUI != null) pauseSideGuideUI.SetActive(false);
        Time.timeScale = 1f;
        SceneManager.LoadScene(menuSceneName);
    }
}