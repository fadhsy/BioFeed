using UnityEngine;

public static class DifficultyContext
{
    public static DifficultyPreset SelectedPreset;
    public static bool HasReturnPosition;
    public static Vector3 OverworldReturnPosition;

    public static void SetReturnPosition(Vector3 worldPos)
    {
        OverworldReturnPosition = worldPos;
        HasReturnPosition = true;
    }

    public static void ClearReturnPosition()
    {
        HasReturnPosition = false;
        OverworldReturnPosition = Vector3.zero;
    }
}
