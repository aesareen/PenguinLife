using UnityEngine;
using PenguinLife.Persistence;

namespace PenguinLife.IceFishing
{
    /// <summary>
    /// Rico. WASD / arrows move the hook, hold Shift to move slowly (does not scare fish),
    /// Space to strike.
    /// </summary>
    public class PlayerFisher : Fisher
    {
        public override bool IsPlayer { get { return true; } }

        public override void Setup(IceFishingGame g, string displayName, Color color, float holeX)
        {
            base.Setup(g, displayName, color, holeX);

            // Faint tint showing how far Rico's line can reach.
            Color c = color; c.a = 0.07f;
            float w = MaxX - MinX;
            float h = game.PondTop - game.pond.yMin;
            SpriteFactory.Create("ReachArea", transform, SpriteFactory.Square, c,
                new Vector2((MinX + MaxX) * 0.5f, game.pond.yMin + h * 0.5f), new Vector2(w + 0.6f, h), -3);
        }

        /// <summary>Read the Hub shop level at the start of every round.</summary>
        public void ApplyUpgrades()
        {
            int bait = FishSaveSystem.GetWallet().BaitLevel;
            int rodLvl = Mathf.Clamp(PlayerPrefs.GetInt(SaveKeys.RodLevel, 0), 0, 3);
            missCooldown = UpgradeRules.MissCooldown(bait);
            baitStrength = UpgradeRules.BaitStrength(bait);
            hookSpeed = 5.5f + 0.5f * rodLvl;
            catchRadius = 0.9f + 0.05f * rodLvl;
        }

        protected override void Think(float dt)
        {
            float mult = GameInput.SlowHeld() ? 0.45f : 1f;
            MoveHook(GameInput.Move() * mult);
            if (GameInput.CastPressed()) AttemptCatch();
        }
    }
}
