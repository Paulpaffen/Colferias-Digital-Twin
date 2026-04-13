using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class FixedTeleportKeyboardTester : MonoBehaviour
{
    [SerializeField] private FixedTeleportOffsetTracker tracker;
    [SerializeField] private List<string> anchorIds = new List<string>();

    private void Update()
    {
        if (!tracker)
        {
            return;
        }

        for (var i = 0; i < 9; i++)
        {
            if (!IsTeleportKeyPressed(i))
            {
                continue;
            }

            if (i >= anchorIds.Count)
            {
                continue;
            }

            var id = anchorIds[i];
            if (tracker.TeleportToAnchor(id))
            {
                Debug.Log($"[FixedTeleportKeyboardTester] Teleport -> '{id}'. Offset: {tracker.CurrentOffset}", this);
            }

            return;
        }
    }

    private static bool IsTeleportKeyPressed(int index)
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return false;
        }

        return index switch
        {
            0 => keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame,
            1 => keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame,
            2 => keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame,
            3 => keyboard.digit4Key.wasPressedThisFrame || keyboard.numpad4Key.wasPressedThisFrame,
            4 => keyboard.digit5Key.wasPressedThisFrame || keyboard.numpad5Key.wasPressedThisFrame,
            5 => keyboard.digit6Key.wasPressedThisFrame || keyboard.numpad6Key.wasPressedThisFrame,
            6 => keyboard.digit7Key.wasPressedThisFrame || keyboard.numpad7Key.wasPressedThisFrame,
            7 => keyboard.digit8Key.wasPressedThisFrame || keyboard.numpad8Key.wasPressedThisFrame,
            8 => keyboard.digit9Key.wasPressedThisFrame || keyboard.numpad9Key.wasPressedThisFrame,
            _ => false,
        };
#else
        var alphaKey = (KeyCode)((int)KeyCode.Alpha1 + index);
        var keypadKey = (KeyCode)((int)KeyCode.Keypad1 + index);
        return Input.GetKeyDown(alphaKey) || Input.GetKeyDown(keypadKey);
#endif
    }
}
