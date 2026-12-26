using UnityEngine.Device;

internal static class MinigameInputLabels
{
    public static bool UsesTouch => Application.isMobilePlatform;
    public static string Q => UsesTouch ? "A" : "Q";
    public static string E => UsesTouch ? "B" : "E";

    public static string StartLabel => GameLanguage.IsFilipino ? "SIMULAN" : "START";
    public static string ReturnLabel => GameLanguage.IsFilipino ? "BUMALIK" : "RETURN";

    public static string StartPrompt()
    {
        string label = StartLabel;
        if (GameLanguage.IsFilipino)
            return UsesTouch ? $"Pindutin ang {label} para magsimula." : $"Pindutin ang E o {label} para magsimula.";

        return UsesTouch ? $"Tap {label} to begin." : $"Press E or {label} to begin.";
    }

    public static string ReturnPrompt()
    {
        string label = ReturnLabel;
        if (GameLanguage.IsFilipino)
            return UsesTouch ? $"Pindutin ang {label} para magpatuloy." : $"Pindutin ang E o {label} para magpatuloy.";

        return UsesTouch ? $"Tap {label} to continue." : $"Press E or {label} to continue.";
    }
}
