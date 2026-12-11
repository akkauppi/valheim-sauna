namespace ValheimSauna
{
    internal static class SaunaRules
    {
        internal const float SessionSeconds = 20f;
        internal const int MaxMinutes = 18;

        internal static int RestedMinutes(float feetAboveStones, float seatToCeiling)
        {
            bool toesInLoyly = feetAboveStones >= 0f;
            bool compactCeiling = seatToCeiling >= 1f && seatToCeiling <= 1.2f;
            return 10 + (toesInLoyly ? 5 : 0) + (compactCeiling ? 3 : 0);
        }
    }
}
