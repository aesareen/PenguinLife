
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuManager : MonoBehaviour
{
    [SerializeField] private PenguinLife.SettingsMenu settings = new PenguinLife.SettingsMenu();

    private void Update()
    {
        if (settings.IsOpen && UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            settings.Back();
    }

    public void PlayGame()
    {
        SceneManager.LoadScene("Hub");
    }

    public void OpenSettings()
    {
        settings.Open(null);
    }

    public void QuitGame()
    {
    #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
    #else
        Application.Quit();
    #endif
    }   
}
