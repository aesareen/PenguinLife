namespace PenguinLife.IceFishing
{
    /// <summary>
    /// PlayerPrefs keys shared with the rest of Penguin Life (Market, Sled Racing, Leaderboard).
    /// BaitLevel is imported once into the Hub wallet. RodLevel remains separate.
    /// </summary>
    public static class SaveKeys
    {
        public const string Coins = "PL_Coins";
        public const string BaitLevel = "PL_BaitLevel";   // lowers miss cooldown, bait attracts from further
        public const string RodLevel = "PL_RodLevel";     // faster hook, slightly bigger catch radius
        public const string IceFishingHighScore = "PL_IceFishing_HighScore";
        public const string IceFishingWins = "PL_IceFishing_Wins";
    }
}
