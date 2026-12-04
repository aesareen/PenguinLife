using System.Collections.Generic;
using UnityEngine;

namespace PenguinLife.IceFishing
{
    /// <summary>
    /// Loads the team's PNG art from Assets/PenguinLife/IceFishing/Resources/IceFishingArt.
    /// Every lookup can return null (missing file), and callers fall back to the old drawn shapes,
    /// so the game never breaks because of a missing image.
    /// </summary>
    public static class Art
    {
        const string Folder = "IceFishingArt/";
        static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

        public static Texture2D Tex(string name)
        {
            Texture2D t;
            if (textures.TryGetValue(name, out t)) return t;
            t = Resources.Load<Texture2D>(Folder + name);
            if (t != null) t.wrapMode = TextureWrapMode.Clamp;
            textures[name] = t;
            return t;
        }

        /// <summary>
        /// Sprite whose height is worldHeight world units (at scale 1).
        /// pivot is normalized (0,0 = bottom-left, 0.5,0.5 = center).
        /// </summary>
        public static Sprite Sprite(string name, float worldHeight, Vector2 pivot)
        {
            string key = name + "|" + worldHeight + "|" + pivot.x + "|" + pivot.y;
            Sprite s;
            if (sprites.TryGetValue(key, out s)) return s;
            Texture2D t = Tex(name);
            s = t == null ? null : UnityEngine.Sprite.Create(t, new Rect(0, 0, t.width, t.height), pivot, t.height / worldHeight);
            sprites[key] = s;
            return s;
        }

        /// <summary>World width of a sprite drawn at the given height (keeps the image's shape).</summary>
        public static float WidthAt(string name, float worldHeight)
        {
            Texture2D t = Tex(name);
            return t == null ? worldHeight : worldHeight * t.width / t.height;
        }

        // ---- names of the team's files ----
        public static string PenguinWait(string who) { return "penguin-" + who.ToLower() + "-wait-v1"; }
        public static string PenguinStrike(string who) { return "penguin-" + who.ToLower() + "-strike-v1"; }
        public static string NameLabel(string who) { return "label-" + who.ToLower() + "-v1"; }

        public static string FishArt(FishType t)
        {
            if (t.points >= 8) return "fish-gold-v1";
            if (t.points >= 3) return "fish-arctic-cod-v1";
            return "fish-minnow-v1";
        }

        public const string Hook = "hook-v1";
        public const string Bobber = "bobber-v1";
        public const string Splash = "splash-v1";
        public const string IceHole = "ice-hole-v1";
        public const string Logo = "ice-fishing-v1";
        public const string Leaderboard = "leaderboard-v1";
        public const string PenguinIdle = "penguin-idle-v1";
        public const string PenguinJump = "penguin-jump-v1";

        public const string BtnPlay = "play-v1";
        public const string BtnOptions = "options-v1";
        public const string BtnExit = "exit-v1";
        public const string BtnBack = "back-v1";
        public const string BtnMainMenu = "main-menu-v1";
        public const string BtnPause = "pause-v1";
        public const string PausedMenu = "paused-menu-v1";

        public const string LabelTime = "label-timer-v1";
        public const string LabelScore = "label-score-v1";
        public const string LabelBlank = "label-blank-v1";
        public const string LabelWait = "label-wait-v1";
        public const string LabelTarget = "label-target-v1";
        public const string LabelStrike = "label-strike-prompt-v1";
    }
}
