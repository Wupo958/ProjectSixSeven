using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class KeybindRow : MonoBehaviour
{
    [SerializeField] private string actionName;
    [SerializeField] private string compositePart;

    [SerializeField] private Button rebindButton;
    [SerializeField] private TMP_Text keyLabel;

    private InputActionRebindingExtensions.RebindingOperation rebinding;

    public static int LastFinishedFrame { get; private set; } = -1;

    public bool IsRebinding
    {
        get
        {
            return rebinding != null;
        }
    }

    private void Awake()
    {
        rebindButton.onClick.AddListener(StartRebinding);
    }

    private void OnEnable()
    {
        Refresh();
    }

    private void OnDisable()
    {
        if (rebinding != null)
        {
            rebinding.Cancel();
        }
    }

    public void Refresh()
    {
        InputAction action = GameInput.Get(actionName);
        keyLabel.text = action.GetBindingDisplayString(FindBindingIndex(action));
    }

    private void StartRebinding()
    {
        if (rebinding != null)
        {
            return;
        }

        InputAction action = GameInput.Get(actionName);
        int bindingIndex = FindBindingIndex(action);

        action.Disable();
        keyLabel.text = "Press a key...";

        rebinding = action.PerformInteractiveRebinding(bindingIndex)
            .WithControlsExcluding("<Mouse>/position")
            .WithControlsExcluding("<Mouse>/delta")
            .WithControlsExcluding("<Mouse>/scroll")
            .WithControlsExcluding("<Gamepad>")
            .WithCancelingThrough("<Keyboard>/escape")
            .OnMatchWaitForAnother(0.1f)
            .OnComplete(operation => FinishRebinding(action))
            .OnCancel(operation => FinishRebinding(action))
            .Start();
    }

    private void FinishRebinding(InputAction action)
    {
        rebinding.Dispose();
        rebinding = null;
        LastFinishedFrame = Time.frameCount;

        action.Enable();
        GameSettings.Save();
        Refresh();
    }

    private int FindBindingIndex(InputAction action)
    {
        for (int i = 0; i < action.bindings.Count; i++)
        {
            InputBinding binding = action.bindings[i];
            if (binding.groups == null || !binding.groups.Contains(GameInput.KeyboardMouseGroup))
            {
                continue;
            }

            bool isWantedPart = binding.isPartOfComposite && binding.name == compositePart;
            bool isWantedPlainBinding = compositePart.Length == 0 && !binding.isPartOfComposite;
            if (isWantedPart || isWantedPlainBinding)
            {
                return i;
            }
        }

        throw new MissingReferenceException("No Keyboard&Mouse binding for " + actionName + " " + compositePart);
    }
}
