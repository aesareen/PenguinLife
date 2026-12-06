using UnityEngine;

namespace PenguinLife
{
    public enum Difficulty { Easy, Normal, Hard }

    public static class GameSettings
    {
        // Keep the original key so existing fishing preferences carry over.
        private const string Key = "PL_IceFishing_Difficulty";

        public static Difficulty Current
        {
            get => (Difficulty)Mathf.Clamp(PlayerPrefs.GetInt(Key, (int)Difficulty.Normal), 0, 2);
            set
            {
                PlayerPrefs.SetInt(Key, (int)value);
                PlayerPrefs.Save();
            }
        }

        public static float OpponentSpeed(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: return 0.90f;
                case Difficulty.Hard: return 1.10f;
                default: return 1f;
            }
        }
    }
}
