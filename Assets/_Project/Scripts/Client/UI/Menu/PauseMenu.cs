using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PauseMenu : MonoBehaviour
{
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button optionsButton;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private Button rageQuitButton;

    [SerializeField] private Button menuOptionsButton;
    [SerializeField] private OptionsMenu optionsMenu;

    private InputAction pauseAction;

    public static bool IsOpen { get; private set; }

    private bool IsInGameplay
    {
        get
        {
            return TrainHealth.Instance != null;
        }
    }

    private void Awake()
    {
        pauseAction = GameInput.Get("Pause");
        pausePanel.SetActive(false);
        IsOpen = false;

        resumeButton.onClick.AddListener(Close);
        optionsButton.onClick.AddListener(optionsMenu.Open);
        rageQuitButton.onClick.AddListener(QuitGame);
        mainMenuButton.onClick.AddListener(ReturnToMainMenu);
        menuOptionsButton.onClick.AddListener(optionsMenu.Open);
    }

    private void Update()
    {
        menuOptionsButton.gameObject.SetActive(!IsInGameplay && !optionsMenu.IsOpen);

        if (IsOpen && !IsInGameplay)
        {
            Close();
        }

        if (!pauseAction.WasPressedThisFrame() || optionsMenu.IsRebinding || KeybindRow.LastFinishedFrame == Time.frameCount)
        {
            return;
        }

        if (optionsMenu.IsOpen)
        {
            optionsMenu.Close();
            return;
        }

        if (IsOpen)
        {
            Close();
        }
        else if (CanOpen())
        {
            Open();
        }
    }

    private bool CanOpen()
    {
        if (!IsInGameplay || CutsceneDirector.IsPlaying || TrainBuilderUI.IsOpenInGame || TrainBuilderUI.ClosedFrame == Time.frameCount)
        {
            return false;
        }

        MinigameHost minigames = MinigameHost.Instance;
        if (minigames != null && (minigames.IsRunning || minigames.FinishedThisFrame))
        {
            return false;
        }

        return true;
    }

    private void Open()
    {
        IsOpen = true;
        pausePanel.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Close()
    {
        IsOpen = false;
        optionsMenu.Close();
        pausePanel.SetActive(false);

        if (IsInGameplay)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void ReturnToMainMenu()
    {
        Close();
        NetworkManager.Singleton.Shutdown();
    }
}
