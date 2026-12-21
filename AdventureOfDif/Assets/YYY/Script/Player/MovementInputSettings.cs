using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

public static class MovementInputSettings
{
    private static InputAction gamepadButton;

    public static MovementInputMode Mode { get; private set; }
    public static bool KeyboardOnly => Mode != MovementInputMode.GamepadEnabled;
    public static event Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        InputSystem.onAfterUpdate -= EnableGamepad;
        gamepadButton?.Dispose();
        Changed = null;
        Mode = MovementInputPreferences.Mode;
        gamepadButton = new InputAction(type: InputActionType.Button);
        foreach (string button in new[]
        {
            "buttonSouth", "buttonNorth", "buttonEast", "buttonWest", "start", "select",
            "leftShoulder", "rightShoulder", "leftTrigger", "rightTrigger",
            "leftStickPress", "rightStickPress"
        })
        {
            gamepadButton.AddBinding("<Gamepad>/" + button);
        }
        gamepadButton.AddBinding("<Joystick>/trigger");
        gamepadButton.performed += OnFirstGamepadButton;
        UpdateGamepadDetection();

        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnFirstGamepadButton(InputAction.CallbackContext context)
    {
        // 先让同一按键的装备/暂停动作执行完，再修改方向绑定，避免吞掉首次肩键输入。
        InputSystem.onAfterUpdate -= EnableGamepad;
        InputSystem.onAfterUpdate += EnableGamepad;
    }

    private static void EnableGamepad()
    {
        InputSystem.onAfterUpdate -= EnableGamepad;
        if (Mode == MovementInputMode.KeyboardUntilGamepadUsed)
            SetMode(MovementInputMode.GamepadEnabled);
    }

    public static void SetMode(MovementInputMode mode)
    {
        if (mode == Mode)
            return;

        MovementInputPreferences.Mode = mode;
        ApplyMode(mode);
    }

    public static void ReloadFromPreferences()
    {
        ApplyMode(MovementInputPreferences.Mode);
    }

    private static void ApplyMode(MovementInputMode mode)
    {
        Mode = mode;
        UpdateGamepadDetection();
        RefreshMenuNavigation();
        Changed?.Invoke();
    }

    private static void UpdateGamepadDetection()
    {
        if (Mode == MovementInputMode.KeyboardUntilGamepadUsed)
            gamepadButton.Enable();
        else
            gamepadButton.Disable();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RefreshMenuNavigation();
    }

    private static void RefreshMenuNavigation()
    {
        foreach (var module in UnityEngine.Object.FindObjectsByType<InputSystemUIInputModule>(
            FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            FilterDirectionBindings(module.move?.action);
        }
    }

    public static void FilterDirectionBindings(InputAction action)
    {
        if (action == null)
            return;

        for (int i = 0; i < action.bindings.Count; i++)
        {
            InputBinding binding = action.bindings[i];
            if (binding.isComposite || binding.path.StartsWith("<Keyboard>/", StringComparison.OrdinalIgnoreCase))
                continue;

            // An empty override disables this binding before Input System chooses the active control.
            if (KeyboardOnly && binding.overridePath != string.Empty)
                action.ApplyBindingOverride(i, string.Empty);
            else if (!KeyboardOnly && binding.overridePath == string.Empty)
                action.RemoveBindingOverride(i);
        }
    }
}
