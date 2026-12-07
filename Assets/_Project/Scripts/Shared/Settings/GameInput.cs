using UnityEngine.InputSystem;

public static class GameInput
{
    public static string KeyboardMouseGroup = "Keyboard&Mouse";

    public static InputAction Get(string actionName)
    {
        return InputSystem.actions.FindAction(actionName, true);
    }

    public static string KeyLabel(string actionName)
    {
        InputAction action = Get(actionName);
        string key = action.GetBindingDisplayString(InputBinding.MaskByGroup(KeyboardMouseGroup));
        return "[" + key + "]";
    }
}
