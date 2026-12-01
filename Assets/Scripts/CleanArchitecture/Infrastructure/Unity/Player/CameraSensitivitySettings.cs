using UnityEngine;

namespace ShoulderDelivery.Infrastructure
{
    internal static class CameraSensitivitySettings
    {
        const string MouseKey = "CameraSensitivity.Mouse";
        const string GamepadKey = "CameraSensitivity.Gamepad";

        internal const int DefaultValue = 50;
        internal const int MaxValue = 100;

        internal static int GetValue(bool gamepad) =>
            Mathf.Clamp(PlayerPrefs.GetInt(gamepad ? GamepadKey : MouseKey, DefaultValue), 0, MaxValue);

        internal static void SetValue(bool gamepad, int value) =>
            PlayerPrefs.SetInt(gamepad ? GamepadKey : MouseKey, value);

        internal static float GetMultiplier(bool gamepad) =>
            Mathf.Pow(4f, (GetValue(gamepad) - DefaultValue) / (float)DefaultValue);
    }
}
