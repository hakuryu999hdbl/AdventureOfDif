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
        gamepadButton?.Dispose();
        Changed = null;
        Mode = GlobalSaveManager.Load().movementInputMode;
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
        gamepadButton.performed += _ => SetMode(MovementInputMode.GamepadEnabled);
        UpdateGamepadDetection();

        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    public static void SetMode(MovementInputMode mode)
    {
        if (mode == Mode)
            return;

        GlobalSaveManager.SetMovementInputMode(mode);
        ApplyMode(mode);
    }

    public static void DeleteGlobalSave()
    {
        GlobalSaveManager.DeleteGlobalSave();
        ApplyMode(MovementInputMode.KeyboardUntilGamepadUsed);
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
