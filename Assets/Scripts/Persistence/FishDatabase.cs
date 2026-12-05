using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using SQLite;

namespace PenguinLife.Persistence
{
    [Table("fish_wallet")]
    public sealed class FishWallet
    {
        [PrimaryKey] public int Id { get; set; }
        [Column("balance")] public int Balance { get; set; }
        [Column("sled_level")] public int SledLevel { get; set; }
        [Column("bait_level")] public int BaitLevel { get; set; }
    }

    [Table("minigame_rewards")]
    public sealed class MinigameReward
    {
        [PrimaryKey, Column("round_id")] public string RoundId { get; set; }
        [Column("minigame")] public string Minigame { get; set; }
        [Column("fish_earned")] public int FishEarned { get; set; }
        [Column("placement")] public int Placement { get; set; }
        [Column("outcome")] public string Outcome { get; set; }
        [Column("completed_utc")] public string CompletedUtc { get; set; }
    }

    public static class UpgradeRules
    {
        public const int MaxLevel = 3;
        public static int EffectiveLevel(int level) => Math.Max(0, Math.Min(MaxLevel, level));
        public static float SledSpeed(int level) => 1f + 0.05f * EffectiveLevel(level);
        public static float BaitStrength(int level) => 1.5f + 0.25f * EffectiveLevel(level);
        public static float MissCooldown(int level) => 1.5f - 0.25f * EffectiveLevel(level);
    }

    // Pure storage code: no scene objects or Unity lifecycle dependencies.
    public sealed class FishDatabase
    {
        public string DatabasePath { get; }

        public FishDatabase(string databasePath, int startingFish = 150,
            int legacyFish = 0, int sledLevel = 0, int baitLevel = 0, int legacyBait = 0)
        {
            if (string.IsNullOrWhiteSpace(databasePath))
                throw new ArgumentException("A database path is required.", nameof(databasePath));
            if (startingFish < 0 || legacyFish < 0 || sledLevel < 0 || baitLevel < 0)
                throw new ArgumentOutOfRangeException(nameof(startingFish));

            DatabasePath = Path.GetFullPath(databasePath);
            Directory.CreateDirectory(Path.GetDirectoryName(DatabasePath));
            using (var db = Open())
            {
                int version = db.ExecuteScalar<int>("PRAGMA user_version");
                if (version > 2)
                    throw new InvalidOperationException("This save was created by a newer version of PenguinLife.");
                db.RunInTransaction(() =>
                {
                    db.CreateTable<FishWallet>();
                    db.CreateTable<MinigameReward>();
                    if (db.Find<FishWallet>(1) == null)
                    {
                        db.Insert(new FishWallet
                        {
                            Id = 1,
                            Balance = checked(startingFish + legacyFish),
                            SledLevel = sledLevel,
                            BaitLevel = baitLevel
                        });
                    }
                    // Import the old fishing level once. A later reset must stay reset.
                    if (version < 2)
                    {
                        var wallet = ReadWallet(db);
                        wallet.BaitLevel = Math.Max(wallet.BaitLevel, UpgradeRules.EffectiveLevel(legacyBait));
                        db.Update(wallet);
                        db.Execute("PRAGMA user_version = 2");
                    }
                });
            }
        }

        private SQLiteConnection Open()
        {
            var db = new SQLiteConnection(DatabasePath);
            try
            {
                db.BusyTimeout = TimeSpan.FromSeconds(3);
                db.Execute("PRAGMA synchronous = FULL");
                return db;
            }
            catch
            {
                db.Dispose();
                throw;
            }
        }

        public FishWallet GetWallet()
        {
            using (var db = Open()) return ReadWallet(db);
        }

        private static FishWallet ReadWallet(SQLiteConnection db)
        {
            return db.Find<FishWallet>(1)
                ?? throw new InvalidOperationException("The saved fish wallet is missing.");
        }

        // The unique round ID makes retries safe. Reward and balance commit together.
        public bool RecordReward(string roundId, string minigame,
            int fishEarned, int placement, string outcome)
        {
            if (string.IsNullOrWhiteSpace(roundId))
                throw new ArgumentException("A round ID is required.", nameof(roundId));
            if (minigame != "IceFishing" && minigame != "Sledding")
                throw new ArgumentException("Unknown minigame.", nameof(minigame));
            if (fishEarned < 0 || placement < 0)
                throw new ArgumentOutOfRangeException(nameof(fishEarned));
            if (outcome != "finished" && outcome != "wiped_out")
                throw new ArgumentException("Unknown round outcome.", nameof(outcome));
            if (outcome == "wiped_out" && (fishEarned != 0 || placement != 0))
                throw new ArgumentException("A wiped-out run has no placement or currency reward.");
            if (outcome == "finished" && placement == 0)
                throw new ArgumentException("A finished run needs a placement.");

            bool inserted = false;
            using (var db = Open())
            {
                db.RunInTransaction(() =>
                {
                    var previous = db.Find<MinigameReward>(roundId);
                    if (previous != null)
                    {
                        if (previous.Minigame != minigame || previous.FishEarned != fishEarned
                            || previous.Placement != placement || previous.Outcome != outcome)
                            throw new InvalidOperationException("A saved round cannot be changed or paid twice.");
                        return;
                    }

                    var wallet = ReadWallet(db);
                    wallet.Balance = checked(wallet.Balance + fishEarned);
                    db.Insert(new MinigameReward
                    {
                        RoundId = roundId,
                        Minigame = minigame,
                        FishEarned = fishEarned,
                        Placement = placement,
                        Outcome = outcome,
                        CompletedUtc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture)
                    });
                    db.Update(wallet);
                    inserted = true;
                });
            }
            return inserted;
        }

        public void AddFish(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            using (var db = Open())
                db.RunInTransaction(() =>
                {
                    var wallet = ReadWallet(db);
                    wallet.Balance = checked(wallet.Balance + amount);
                    db.Update(wallet);
                });
        }

        public bool TrySpendFish(int amount)
        {
            if (amount < 0) return false;
            return TryPurchase(amount, null);
        }

        public bool TryBuyUpgrade(int cost, string upgrade)
        {
            if (cost < 0) throw new ArgumentOutOfRangeException(nameof(cost));
            if (upgrade != "sled" && upgrade != "bait")
                throw new ArgumentException("Unknown upgrade.", nameof(upgrade));
            return TryPurchase(cost, upgrade);
        }

        private bool TryPurchase(int cost, string upgrade)
        {
            bool purchased = false;
            using (var db = Open())
                db.RunInTransaction(() =>
                {
                    var wallet = ReadWallet(db);
                    if (wallet.Balance < cost) return;
                    if (upgrade == "sled" && wallet.SledLevel >= UpgradeRules.MaxLevel) return;
                    if (upgrade == "bait" && wallet.BaitLevel >= UpgradeRules.MaxLevel) return;
                    wallet.Balance -= cost;
                    if (upgrade == "sled") wallet.SledLevel = checked(wallet.SledLevel + 1);
                    if (upgrade == "bait") wallet.BaitLevel = checked(wallet.BaitLevel + 1);
                    db.Update(wallet);
                    purchased = true;
                });
            return purchased;
        }

        public void ResetUpgrades()
        {
            using (var db = Open())
                db.Execute("UPDATE fish_wallet SET sled_level = 0, bait_level = 0 WHERE Id = 1");
        }

        public long GetTotalFishEarned(string minigame = null)
        {
            using (var db = Open())
                return minigame == null
                    ? db.ExecuteScalar<long>("SELECT COALESCE(SUM(fish_earned), 0) FROM minigame_rewards")
                    : db.ExecuteScalar<long>("SELECT COALESCE(SUM(fish_earned), 0) FROM minigame_rewards WHERE minigame = ?", minigame);
        }

        public List<MinigameReward> GetRecentRewards(int limit = 50)
        {
            if (limit < 1 || limit > 1000) throw new ArgumentOutOfRangeException(nameof(limit));
            using (var db = Open())
                return db.Query<MinigameReward>(
                    "SELECT * FROM minigame_rewards ORDER BY completed_utc DESC, rowid DESC LIMIT ?", limit);
        }
    }

    public static class SleddingFishRewards
    {
        public static int ForPlacement(int placement)
        {
            switch (placement)
            {
                case 1: return 100;
                case 2: return 50;
                case 3: return 30;
                case 4: return 15;
                default: return placement >= 5 ? 5 : 0;
            }
        }
    }
}
