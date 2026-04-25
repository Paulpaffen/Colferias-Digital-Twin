using UnityEngine;

public static class CalibrationData
{
    private const string PrefsKey = "calibration_yaw_deg";

    public static float YawDegrees { get; private set; }
    public static bool HasCalibration => PlayerPrefs.HasKey(PrefsKey);

    static CalibrationData()
    {
        YawDegrees = PlayerPrefs.GetFloat(PrefsKey, 0f);
    }

    public static void Save(float yawDegrees)
    {
        YawDegrees = yawDegrees;
        PlayerPrefs.SetFloat(PrefsKey, yawDegrees);
        PlayerPrefs.Save();
    }
}
