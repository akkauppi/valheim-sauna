using System;

namespace ValheimSauna
{
    internal enum SaunaKind { Wood, Rough, Smoke, Mist }

    internal enum StovePhase { Cold, Heating, NeedsAir, Airing, Ready }

    internal static class SaunaRules
    {
        internal const float SessionSeconds = 20f;
        internal const int MaxMinutes = 22;
        internal const int AiringSeconds = 12;
        internal const int StoredHeatSeconds = 180;

        internal static int HeatSeconds(SaunaKind kind)
        {
            switch (kind)
            {
                case SaunaKind.Rough: return 5;
                case SaunaKind.Smoke: return 24;
                case SaunaKind.Mist: return 12;
                default: return 15;
            }
        }

        internal static int WindowSeconds(SaunaKind kind)
        {
            switch (kind)
            {
                case SaunaKind.Rough: return 30;
                case SaunaKind.Mist: return 90;
                default: return 45;
            }
        }

        internal static StovePhase Phase(SaunaKind kind, bool burning, bool hasFuel, long now, long heatStarted,
            long hotUntil, long airingUntil)
        {
            if (burning)
            {
                if (kind == SaunaKind.Smoke || !Heated(kind, now, heatStarted))
                    return StovePhase.Heating;
                return StovePhase.Ready;
            }

            if (kind == SaunaKind.Smoke && hasFuel) return StovePhase.Heating;
            if (kind != SaunaKind.Smoke || hotUntil <= now) return StovePhase.Cold;
            if (airingUntil == 0) return StovePhase.NeedsAir;
            return airingUntil > now ? StovePhase.Airing : StovePhase.Ready;
        }

        internal static bool Heated(SaunaKind kind, long now, long heatStarted)
        {
            return heatStarted > 0 && now - heatStarted >= HeatSeconds(kind) * TimeSpan.TicksPerSecond;
        }

        internal static int RestedMinutes(SaunaKind kind, float feetAboveStones, float seatToCeiling)
        {
            int layout = (feetAboveStones >= 0f ? 5 : 0) +
                (seatToCeiling >= 1f && seatToCeiling <= 1.2f ? 3 : 0);
            switch (kind)
            {
                case SaunaKind.Rough: return 9 + Math.Min(layout, 3);
                case SaunaKind.Smoke: return 11 + layout + (layout == 8 ? 3 : 0);
                case SaunaKind.Mist: return 12 + layout;
                default: return 10 + layout;
            }
        }
    }
}
