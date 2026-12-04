using UnityEngine;

namespace PenguinLife.IceFishing
{
    /// <summary>
    /// Shared logic for anyone fishing (player or AI): hook position, reach limits, casting,
    /// miss cooldown, scoring, and the penguin + fishing line visuals.
    /// </summary>
    public abstract class Fisher : MonoBehaviour
    {
        [Header("Tuning")]
        public float reach = 3.7f;          // how far left/right of the ice hole the hook can go
        public float catchRadius = 0.65f;   // how close a fish must be to the hook to be caught
        public float hookSpeed = 4.5f;
        public float missCooldown = 2.5f;   // re-baiting time after a miss
        public float reelTime = 0.9f;       // short pause after a successful catch
        public float baitStrength = 1f;     // multiplies how far bait attracts fish

        public string DisplayName { get; protected set; }
        public Color Color { get; protected set; }
        public int Score { get; set; }
        public int FishCaught { get; set; }
        public Vector2 HookPos { get; protected set; }
        public float HoleX { get; private set; }
        public float Cooldown { get; private set; }
        public float CooldownMax { get; private set; }
        public bool OnCooldown { get { return Cooldown > 0f; } }
        public float BaitStrength { get { return baitStrength; } }
        public float CatchRadius { get { return catchRadius; } }
        public float HookSpeed { get { return hookSpeed; } }

        /// <summary>A still, baited hook attracts fish.</summary>
        public bool BaitActive { get { return game != null && game.IsPlaying && !OnCooldown && stillTime > 0.35f; } }
        /// <summary>A hook that just struck, or is moving fast, scares nearby fish.</summary>
        public bool IsScary { get { return Time.time - lastStrikeTime < 0.45f || hookVelocity > 3.0f; } }
        public virtual bool IsPlayer { get { return false; } }

        /// <summary>World position above the penguin's head (for name labels).</summary>
        public Vector2 LabelAnchor { get { return labelAnchor; } }
        Vector2 labelAnchor;

        protected IceFishingGame game;
        float stillTime;
        float hookVelocity;
        float lastStrikeTime = -10f;
        Vector2 prevHook;
        float strikeFlash;

        Transform line1, line2, line3, rod;
        SpriteRenderer hookSr, baitSr, ringSr, bobberSr, penguinSr;
        Vector2 rodTip;
        // Art mode (team PNGs) vs fallback mode (shapes drawn in code)
        bool useArt;
        Sprite waitSprite, strikeSprite;
        Vector2 waitTip, strikeTip;     // rod tip in world space for each pose
        Vector2 hookEyeOffset;          // where the line ties onto the hook sprite
        float strikePoseTimer;
        float bobTime;

        public float MinX { get { return Mathf.Max(game.pond.xMin + 0.3f, HoleX - reach); } }
        public float MaxX { get { return Mathf.Min(game.pond.xMax - 0.3f, HoleX + reach); } }
        public float MinY { get { return game.pond.yMin + 0.3f; } }
        public float MaxY { get { return game.PondTop - 0.3f; } }

        public virtual void Setup(IceFishingGame g, string displayName, Color color, float holeX)
        {
            game = g;
            DisplayName = displayName;
            Color = color;
            HoleX = holeX;
            BuildVisuals();
            ResetForRound();
        }

        public virtual void ResetForRound()
        {
            Score = 0;
            FishCaught = 0;
            Cooldown = 0f;
            CooldownMax = 0f;
            HookPos = new Vector2(HoleX, game.PondTop - 1.2f);
            prevHook = HookPos;
            stillTime = 0f;
            lastStrikeTime = -10f;
        }

        public Vector2 ClampHook(Vector2 p)
        {
            return new Vector2(Mathf.Clamp(p.x, MinX, MaxX), Mathf.Clamp(p.y, MinY, MaxY));
        }

        public bool InReach(Vector2 p)
        {
            return p.x >= MinX - 0.3f && p.x <= MaxX + 0.3f;
        }

        protected void MoveHook(Vector2 dir)
        {
            if (dir.sqrMagnitude > 1f) dir.Normalize();
            HookPos = ClampHook(HookPos + dir * hookSpeed * Time.deltaTime);
        }

        protected void MoveHookToward(Vector2 target, float speedMult)
        {
            HookPos = ClampHook(Vector2.MoveTowards(HookPos, ClampHook(target), hookSpeed * speedMult * Time.deltaTime));
        }

        /// <summary>Try to hook a fish. Returns true on a catch. A miss starts the re-bait cooldown.</summary>
        protected bool AttemptCatch()
        {
            if (OnCooldown || game == null || !game.IsPlaying) return false;
            lastStrikeTime = Time.time;
            strikeFlash = 0.25f;
            strikePoseTimer = 0.45f;
            game.SpawnSplash(HookPos);

            Fish f = game.FindCatchableFish(HookPos, catchRadius);
            if (f != null)
            {
                Score += f.Type.points;
                FishCaught++;
                StartCooldown(reelTime);
                game.OnFishCaught(this, f);
                return true;
            }
            StartCooldown(missCooldown);
            game.OnMiss(this);
            return false;
        }

        void StartCooldown(float t)
        {
            Cooldown = t;
            CooldownMax = t;
        }

        protected virtual void Update()
        {
            if (game == null) return;
            float dt = Time.deltaTime;
            if (game.IsPlaying)
            {
                if (Cooldown > 0f) Cooldown = Mathf.Max(0f, Cooldown - dt);
                Think(dt);
            }
            hookVelocity = dt > 0f ? Vector2.Distance(HookPos, prevHook) / dt : 0f;
            stillTime = hookVelocity < 0.3f ? stillTime + dt : 0f;
            prevHook = HookPos;
            UpdateVisuals(dt);
        }

        /// <summary>Player reads input here, AI runs its decision trees here.</summary>
        protected abstract void Think(float dt);

        // ---------------- Visuals ----------------

        const float PenguinHeight = 1.9f;

        void BuildVisuals()
        {
            float iceTop = game.IceTop;
            Color lineColor = new Color(0.08f, 0.12f, 0.2f, 0.85f);
            line1 = SpriteFactory.Create("Line1", transform, SpriteFactory.Square, lineColor, Vector2.zero, Vector2.one, 7).transform;
            line2 = SpriteFactory.Create("Line2", transform, SpriteFactory.Square, lineColor, Vector2.zero, Vector2.one, 7).transform;
            line3 = SpriteFactory.Create("Line3", transform, SpriteFactory.Square, lineColor, Vector2.zero, Vector2.one, 7).transform;

            Color ringColor = Color; ringColor.a = IsPlayer ? 0.22f : 0.08f;
            ringSr = SpriteFactory.Create("CatchRing", transform, SpriteFactory.Circle, ringColor, Vector2.zero, Vector2.one, 3);
            baitSr = SpriteFactory.Create("Bait", transform, SpriteFactory.Circle, new Color(1f, 0.45f, 0.55f), Vector2.zero, new Vector2(0.12f, 0.12f), 8);

            string waitName = Art.PenguinWait(DisplayName);
            waitSprite = Art.Sprite(waitName, PenguinHeight, Vector2.zero);
            useArt = waitSprite != null;

            if (useArt) BuildArtVisuals(iceTop);
            else BuildShapeVisuals(iceTop);
        }

        void BuildArtVisuals(float iceTop)
        {
            // Wait pose: the rod tip is at the image's right edge, 71% of the way up.
            float waitW = Art.WidthAt(Art.PenguinWait(DisplayName), PenguinHeight);
            float baseY = iceTop - 0.06f;
            float x0 = HoleX - 0.993f * waitW;               // put the rod tip right above the ice hole
            waitTip = new Vector2(x0 + 0.993f * waitW, baseY + 0.713f * PenguinHeight);

            // Strike pose uses the same pixel scale so the penguin stays the same size.
            Texture2D waitTex = Art.Tex(Art.PenguinWait(DisplayName));
            Texture2D strikeTex = Art.Tex(Art.PenguinStrike(DisplayName));
            if (strikeTex != null && waitTex != null)
            {
                float strikeH = PenguinHeight * strikeTex.height / waitTex.height;
                float strikeW = strikeH * strikeTex.width / strikeTex.height;
                strikeSprite = Art.Sprite(Art.PenguinStrike(DisplayName), strikeH, Vector2.zero);
                strikeTip = new Vector2(x0 + 0.454f * strikeW, baseY + 0.879f * strikeH);
            }

            penguinSr = SpriteFactory.Create("Penguin", transform, waitSprite, Color.white, new Vector2(x0, baseY), Vector2.one, 12);
            rodTip = waitTip;
            labelAnchor = new Vector2(x0 + 0.3f * waitW, iceTop + PenguinHeight + 0.1f);

            // Hook: pivot at the bend (where the bait sits), line ties onto the eye at the top.
            const float hookH = 0.45f;
            Sprite hook = Art.Sprite(Art.Hook, hookH, new Vector2(0.45f, 0.15f));
            float hookW = Art.WidthAt(Art.Hook, hookH);
            hookEyeOffset = new Vector2((0.72f - 0.45f) * hookW, (0.95f - 0.15f) * hookH);
            hookSr = SpriteFactory.Create("Hook", transform, hook != null ? hook : SpriteFactory.Circle,
                hook != null ? Color.white : Color, Vector2.zero, hook != null ? Vector2.one : new Vector2(0.22f, 0.22f), 9);
            if (hook == null) hookEyeOffset = Vector2.zero;

            Sprite bobber = Art.Sprite(Art.Bobber, 0.42f, new Vector2(0.5f, 0.5f));
            if (bobber != null)
                bobberSr = SpriteFactory.Create("Bobber", transform, bobber, Color.white, new Vector2(HoleX, iceTop), Vector2.one, 8);
        }

        void BuildShapeVisuals(float iceTop)
        {
            var penguin = new GameObject("Penguin").transform;
            penguin.SetParent(transform, false);
            penguin.position = new Vector3(HoleX - 0.75f, iceTop, 0f);

            Color black = new Color(0.12f, 0.13f, 0.18f);
            Color orange = new Color(1f, 0.6f, 0.15f);
            SpriteFactory.Create("FootL", penguin, SpriteFactory.Circle, orange, new Vector2(-0.18f, 0.04f), new Vector2(0.32f, 0.12f), 10);
            SpriteFactory.Create("FootR", penguin, SpriteFactory.Circle, orange, new Vector2(0.2f, 0.04f), new Vector2(0.32f, 0.12f), 10);
            SpriteFactory.Create("Body", penguin, SpriteFactory.Circle, black, new Vector2(0f, 0.6f), new Vector2(0.85f, 1.15f), 11);
            SpriteFactory.Create("Belly", penguin, SpriteFactory.Circle, Color.white, new Vector2(0.09f, 0.52f), new Vector2(0.58f, 0.85f), 12);
            SpriteFactory.Create("Head", penguin, SpriteFactory.Circle, black, new Vector2(0.02f, 1.2f), new Vector2(0.7f, 0.68f), 13);
            SpriteFactory.Create("Face", penguin, SpriteFactory.Circle, Color.white, new Vector2(0.12f, 1.17f), new Vector2(0.42f, 0.42f), 14);
            SpriteFactory.Create("Eye", penguin, SpriteFactory.Circle, black, new Vector2(0.2f, 1.25f), new Vector2(0.1f, 0.1f), 15);
            SpriteFactory.Create("Beak", penguin, SpriteFactory.Circle, orange, new Vector2(0.4f, 1.13f), new Vector2(0.3f, 0.13f), 15);
            SpriteFactory.Create("Scarf", penguin, SpriteFactory.Square, Color, new Vector2(0.02f, 0.9f), new Vector2(0.74f, 0.16f), 16);
            SpriteFactory.Create("ScarfTail", penguin, SpriteFactory.Square, Color, new Vector2(-0.3f, 0.75f), new Vector2(0.14f, 0.32f), 16, -15f);

            Vector2 hand = (Vector2)penguin.position + new Vector2(0.3f, 0.6f);
            rodTip = new Vector2(HoleX + 0.05f, iceTop + 1.35f);
            waitTip = rodTip;
            rod = SpriteFactory.Create("Rod", transform, SpriteFactory.Square, new Color(0.45f, 0.28f, 0.12f), Vector2.zero, Vector2.one, 17).transform;
            SpriteFactory.SetLine(rod, hand, rodTip, 0.07f);

            labelAnchor = new Vector2(HoleX - 0.75f, iceTop + 1.85f);
            hookSr = SpriteFactory.Create("Hook", transform, SpriteFactory.Circle, Color, Vector2.zero, new Vector2(0.22f, 0.22f), 9);
            hookEyeOffset = Vector2.zero;
        }

        void UpdateVisuals(float dt)
        {
            if (line1 == null) return;
            strikeFlash = Mathf.Max(0f, strikeFlash - dt);
            strikePoseTimer = Mathf.Max(0f, strikePoseTimer - dt);
            bobTime += dt;

            // Swap between wait and strike poses.
            bool striking = useArt && strikeSprite != null && strikePoseTimer > 0f;
            if (useArt)
            {
                penguinSr.sprite = striking ? strikeSprite : waitSprite;
                rodTip = striking ? strikeTip : waitTip;
            }

            Vector2 holeBottom = new Vector2(HoleX, game.PondTop);
            Vector2 hookEye = HookPos + hookEyeOffset;

            if (bobberSr != null)
            {
                // The bobber floats in the ice hole and dips when a fish is close to the hook (a "bite").
                bool bite = !OnCooldown && game.FindCatchableFish(HookPos, catchRadius) != null;
                float y = game.IceTop - 0.12f + Mathf.Sin(bobTime * 3f) * 0.03f - (bite ? 0.12f + Mathf.Sin(bobTime * 18f) * 0.04f : 0f);
                Vector2 bob = new Vector2(HoleX, y);
                bobberSr.transform.position = bob;
                SpriteFactory.SetLine(line1, rodTip, bob + new Vector2(0f, 0.18f), 0.03f);
                SpriteFactory.SetLine(line2, bob - new Vector2(0f, 0.18f), holeBottom, 0.03f);
            }
            else
            {
                SpriteFactory.SetLine(line1, rodTip, holeBottom, 0.03f);
                SpriteFactory.SetLine(line2, holeBottom, holeBottom, 0.03f);
            }
            SpriteFactory.SetLine(line3, holeBottom, hookEye, 0.03f);

            hookSr.transform.position = HookPos;
            float pulse = 1f + strikeFlash * 2f;
            if (useArt && hookSr.sprite != SpriteFactory.Circle)
            {
                hookSr.transform.localScale = new Vector3(pulse, pulse, 1f);
                hookSr.color = OnCooldown ? new Color(1f, 1f, 1f, 0.55f) : Color.white;
            }
            else
            {
                float hs = 0.22f * pulse;
                hookSr.transform.localScale = new Vector3(hs, hs, 1f);
                hookSr.color = OnCooldown ? Color.Lerp(Color, Color.gray, 0.6f) : Color;
            }

            baitSr.enabled = !OnCooldown;
            baitSr.transform.position = HookPos;

            ringSr.transform.position = HookPos;
            float d = catchRadius * 2f;
            ringSr.transform.localScale = new Vector3(d, d, 1f);
            Color rc = ringSr.color; rc.a = OnCooldown ? 0.04f : (IsPlayer ? 0.22f : 0.08f);
            ringSr.color = rc;
        }
    }
}
