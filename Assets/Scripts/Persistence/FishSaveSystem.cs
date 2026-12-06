using System;
using System.IO;
using UnityEngine;

namespace PenguinLife.Persistence
{
    // Called by GameManager and the round controllers; no Inspector wiring needed.
    public static class FishSaveSystem
    {
        private static FishDatabase database;
        public static event Action<FishWallet> WalletChanged;

        public static string DatabasePath => Path.Combine(Application.persistentDataPath, "penguinlife-fish.sqlite3");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlay()
        {
            database = null;
            WalletChanged = null;
        }

        public static FishWallet Initialize(int startingFish = 150, int sledLevel = 0, int baitLevel = 0)
        {
            if (database == null)
            {
                // Import the old, separate fishing coin purse once, when the wallet is first created.
                // A pre-existing SQLite wallet always wins over PlayerPrefs and starting values.
                database = new FishDatabase(DatabasePath, startingFish,
                    Math.Max(0, PlayerPrefs.GetInt("PL_Coins", 0)), sledLevel, baitLevel,
                    PlayerPrefs.GetInt(PenguinLife.IceFishing.SaveKeys.BaitLevel, 0));
                Debug.Log("Fish save database: " + DatabasePath);
            }
            return database.GetWallet();
        }

        private static FishDatabase Database
        {
            get
            {
                if (database == null) Initialize();
                return database;
            }
        }

        public static FishWallet GetWallet() => Database.GetWallet();

        public static void ResetUpgrades()
        {
            Database.ResetUpgrades();
            PublishWallet();
        }

        public static bool RecordReward(string roundId, string minigame, int fishEarned, int placement, string outcome)
        {
            bool inserted = Database.RecordReward(roundId, minigame, fishEarned, placement, outcome);
            PublishWallet();
            return inserted;
        }

        public static bool SpendFish(int amount)
        {
            bool spent = Database.TrySpendFish(amount);
            if (spent) PublishWallet();
            return spent;
        }

        public static void AddFish(int amount)
        {
            Database.AddFish(amount);
            PublishWallet();
        }

        public static bool BuyUpgrade(int cost, string upgrade)
        {
            bool purchased = Database.TryBuyUpgrade(cost, upgrade);
            if (purchased) PublishWallet();
            return purchased;
        }

        public static long GetTotalFishEarned(string minigame = null) => Database.GetTotalFishEarned(minigame);

        public static System.Collections.Generic.List<MinigameReward> GetRecentRewards(int limit = 50)
            => Database.GetRecentRewards(limit);

        private static void PublishWallet()
        {
            var wallet = Database.GetWallet();
            // Compatibility with the fishing game's existing currency display.
            PlayerPrefs.SetInt("PL_Coins", wallet.Balance);
            PlayerPrefs.Save();
            WalletChanged?.Invoke(wallet);
        }
    }
}
