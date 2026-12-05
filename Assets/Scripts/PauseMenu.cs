using UnityEngine;
using UnityEngine.SceneManagement;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PauseMenu : MonoBehaviour
{
    [Header("UI Elements")]
    [SerializeField] private GameObject pauseButton;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private PenguinLife.SettingsMenu settings = new PenguinLife.SettingsMenu();

    [Header("Scenes")]
    [SerializeField] private string mainMenuScene = "MainMenu";

    public bool IsPaused { get; private set; }

    void Start()
    {
        ResumeGame();
    }

    void Update()
    {
#if ENABLE_INPUT_SYSTEM
        bool escapePressed = Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        bool escapePressed = Input.GetKeyDown(KeyCode.Escape);
#endif

        if (escapePressed)
        {
            if (settings.IsOpen)
                settings.Back();
            else if (IsPaused)
                ResumeGame();
            else
                PauseGame();
        }
    }

    public void PauseGame()
    {
        settings.Hide();
        IsPaused = true;
        Time.timeScale = 0f;
        pauseButton.SetActive(false);
        pausePanel.SetActive(true);
    }

    public void ResumeGame()
    {
        settings.Hide();
        IsPaused = false;
        Time.timeScale = 1f;
        pauseButton.SetActive(true);
        pausePanel.SetActive(false);
    }

    public void OpenSettings()
    {
        settings.Open(() => pausePanel.SetActive(true));
        pausePanel.SetActive(false);
    }

    public void CloseSettings() => settings.Hide();

    public void ReturnToMainMenu()
    {
        ResumeGame();
        SceneManager.LoadScene(mainMenuScene);
    }
}