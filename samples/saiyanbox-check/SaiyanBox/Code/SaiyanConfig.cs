namespace SaiyanBox
{
    /// <summary>
    /// Holds live configuration settings bound to default_config.json callbacks.
    /// </summary>
    public static class SaiyanConfig
    {
        public static bool AutoTransform = true;
        public static bool ShowAuras = true;
        public static bool EnableKiBlasts = true;
        public static int MuiDodgeChance = 92;

        public static void OnAutoTransformChanged(bool pVal)
        {
            AutoTransform = pVal;
        }

        public static void OnShowAurasChanged(bool pVal)
        {
            ShowAuras = pVal;
        }

        public static void OnKiBlastsChanged(bool pVal)
        {
            EnableKiBlasts = pVal;
        }

        public static void OnMuiDodgeChanged(int pVal)
        {
            if (pVal < 10) pVal = 10;
            if (pVal > 99) pVal = 99;
            MuiDodgeChance = pVal;
        }
    }
}
