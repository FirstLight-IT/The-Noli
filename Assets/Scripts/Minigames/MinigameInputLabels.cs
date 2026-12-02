using UnityEngine.Device;

internal static class MinigameInputLabels
{
    public static bool UsesTouch => Application.isMobilePlatform;
    public static string Q => UsesTouch ? "A" : "Q";
    public static string E => UsesTouch ? "B" : "E";

    public static string StartPrompt(bool filipino = false)
    {
        if (filipino)
            return UsesTouch ? "Pindutin ang START upang magsimula." : "Pindutin ang E o START upang magsimula.";

        return UsesTouch ? "Tap START to begin." : "Press E or START to begin.";
    }

    public static string ReturnPrompt(bool filipino = false)
    {
        if (filipino)
            return UsesTouch ? "Pindutin ang RETURN upang magpatuloy." : "Pindutin ang E o RETURN upang magpatuloy.";

        return UsesTouch ? "Tap RETURN to continue." : "Press E or RETURN to continue.";
    }
}
