using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;
using PenguinLife.Persistence;

namespace PenguinLife.IceFishing
{
    public enum GameState { Intro, Countdown, Playing, Results }

    /// <summary>
    /// Ice Fishing minigame manager. Drop this on an empty GameObject in an empty scene and press Play.
    /// It builds the pond, penguins, fish, and UI at runtime, runs the timed round, ranks everyone,
    /// and pays out coins (saved in PlayerPrefs for the Market).
    /// </summary>
    public class IceFishingGame : MonoBehaviour
    {
        [Header("Round")]
        public float roundDuration = 90f;
        public int fishInPond = 14;
        public float countdownTime = 3f;

        [Header("Rewards (coins by placement 1st..4th)")]
        public int[] coinRewards = { 50, 30, 15, 5 };

        [Header("Flow")]
        [Tooltip("Scene to load from the results screen. Leave empty to go back to this minigame's title panel.")]
        public string marketSceneName = "";

        [Header("Pond (world units)")]
        public Rect pond = new Rect(-8.6f, -4.9f, 17.2f, 5.5f);
        public float iceThickness = 0.9f;

        [Header("Fish")]
        public FishType[] fishTypes = FishType.Defaults();

        [Header("AI opponents")]
        public AIPersonality[] aiPersonalities =
        {
            new AIPersonality { name = "Pebbles",  reactionTime = 0.9f,  perceptionNoise = 0.6f, riskTolerance = 0.3f, speedMult = 0.7f, patience = 0.8f },
            new AIPersonality { name = "Flipper",  reactionTime = 0.75f, perceptionNoise = 0.5f, riskTolerance = 0.4f, speedMult = 0.8f,  patience = 0.5f },
            new AIPersonality { name = "Blizzard", reactionTime = 0.6f,  perceptionNoise = 0.4f, riskTolerance = 0.5f, speedMult = 0.9f,  patience = 0.3f },
        };

        public bool showAIDebug = true;

        public GameState State { get; private set; }
        public bool IsPlaying { get { return State == GameState.Playing && !Paused; } }
        public bool Paused { get; private set; }
        public float TimeRemaining { get; private set; }
        public float TimeFraction { get { return Mathf.Clamp01(TimeRemaining / Mathf.Max(1f, roundDuration)); } }
        public float PondTop { get { return pond.yMax; } }
        public float IceTop { get { return pond.yMax + iceThickness; } }

        public readonly List<Fisher> fishers = new List<Fisher>();
        public readonly List<Fish> fish = new List<Fish>();

        PlayerFisher player;
        Camera cam;
        Difficulty difficulty = Difficulty.Normal;
        float countdown;
        List<Fisher> ranking = new List<Fisher>();
        int coinsEarned;
        private string rewardRoundId;
        bool newHighScore;

        class Popup { public Vector2 pos; public string text; public Color color; public float t; }
        readonly List<Popup> popups = new List<Popup>();

        class Splash { public SpriteRenderer sr; public float t; }
        readonly List<Splash> splashes = new List<Splash>();
        Transform splashParent;

        bool showOptions;
        bool optionsFromPause;

        // ======================================================================
        // Setup
        // ======================================================================

        void Awake()
        {
            if (fishTypes == null || fishTypes.Length == 0) fishTypes = FishType.Defaults();
            SetupCamera();
            BuildEnvironment();
            BuildFishers();
            BuildFish();
            State = GameState.Intro;
            TimeRemaining = roundDuration;
            difficulty = GameSettings.Current;
        }

        void SetupCamera()
        {
            cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                cam = go.AddComponent<Camera>();
            }
            cam.orthographic = true;
            cam.transform.position = new Vector3(0f, -0.2f, -10f);
            cam.transform.rotation = Quaternion.identity;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.62f, 0.82f, 0.95f);
            FitCamera();
        }

        void FitCamera()
        {
            // Keep the whole pond visible on any aspect ratio.
            float needHalfW = pond.width * 0.5f + 0.5f;
            cam.orthographicSize = Mathf.Max(5.4f, needHalfW / Mathf.Max(0.5f, cam.aspect));
        }

        void BuildEnvironment()
        {
            var env = new GameObject("Environment").transform;
            env.SetParent(transform, false);
            Sprite sq = SpriteFactory.Square, ci = SpriteFactory.Circle;
            float cx = pond.center.x;

            // Distant snowy mountains
            Color mtn = new Color(0.78f, 0.86f, 0.94f);
            SpriteFactory.Create("Mountain1", env, sq, mtn, new Vector2(-6f, IceTop + 0.6f), new Vector2(4.5f, 4.5f), -9, 45f);
            SpriteFactory.Create("Mountain2", env, sq, mtn * 0.97f, new Vector2(0.5f, IceTop + 0.2f), new Vector2(5.5f, 5.5f), -9, 45f);
            SpriteFactory.Create("Mountain3", env, sq, mtn, new Vector2(7f, IceTop + 0.5f), new Vector2(4f, 4f), -9, 45f);
            SpriteFactory.Create("Sun", env, ci, new Color(1f, 0.97f, 0.8f), new Vector2(-7.5f, IceTop + 3.2f), new Vector2(1.4f, 1.4f), -10);

            // Water with darker depths
            SpriteFactory.Create("Water", env, sq, new Color(0.1f, 0.32f, 0.52f), pond.center, pond.size + new Vector2(12f, 0f), -6);
            SpriteFactory.Create("WaterLight", env, sq, new Color(0.18f, 0.45f, 0.66f, 0.7f),
                new Vector2(cx, pond.yMax - pond.height * 0.2f), new Vector2(pond.width + 12f, pond.height * 0.4f), -5);
            SpriteFactory.Create("WaterDeep", env, sq, new Color(0.04f, 0.15f, 0.3f, 0.7f),
                new Vector2(cx, pond.yMin + pond.height * 0.17f), new Vector2(pond.width + 12f, pond.height * 0.34f), -5);
            SpriteFactory.Create("PondFloor", env, sq, new Color(0.2f, 0.22f, 0.28f),
                new Vector2(cx, pond.yMin - 1.5f), new Vector2(pond.width + 14f, 3f), -4);

            // Some decorative seaweed
            for (int i = 0; i < 9; i++)
            {
                float x = Mathf.Lerp(pond.xMin + 0.5f, pond.xMax - 0.5f, (i + 0.5f) / 9f) + Random.Range(-0.4f, 0.4f);
                float h = Random.Range(0.6f, 1.4f);
                SpriteFactory.Create("Weed", env, ci, new Color(0.15f, 0.42f, 0.3f, 0.8f),
                    new Vector2(x, pond.yMin + h * 0.4f), new Vector2(0.18f, h), -3, Random.Range(-10f, 10f));
            }

            // Ice slab (side view) with snow on top
            SpriteFactory.Create("Ice", env, sq, new Color(0.82f, 0.93f, 0.98f),
                new Vector2(cx, pond.yMax + iceThickness * 0.5f), new Vector2(pond.width + 14f, iceThickness), 5);
            SpriteFactory.Create("Snow", env, sq, Color.white,
                new Vector2(cx, IceTop - 0.06f), new Vector2(pond.width + 14f, 0.14f), 6);
        }

        float HoleXForIndex(int i, int count)
        {
            return pond.xMin + pond.width * (i + 0.5f) / count;
        }

        void BuildFishers()
        {
            var parent = new GameObject("Fishers").transform;
            parent.SetParent(transform, false);

            int count = 4;
            var env = transform.Find("Environment");
            for (int i = 0; i < count; i++)
            {
                float hx = HoleXForIndex(i, count);
                SpriteFactory.Create("IceHoleShaft", env, SpriteFactory.Square, new Color(0.1f, 0.32f, 0.52f),
                    new Vector2(hx, pond.yMax + iceThickness * 0.5f), new Vector2(0.6f, iceThickness), 6);
                // Team art: the ice hole seen from slightly above, squashed to sit on the ice surface.
                Sprite hole = Art.Sprite(Art.IceHole, 0.34f, new Vector2(0.5f, 0.5f));
                if (hole != null)
                {
                    var holeSr = SpriteFactory.Create("IceHole", env, hole, Color.white, new Vector2(hx, IceTop - 0.04f), Vector2.one, 7);
                    float w = Art.WidthAt(Art.IceHole, 0.34f);
                    holeSr.transform.localScale = new Vector3(1.15f / w, 1f, 1f);
                }
            }

            // Order left to right: Pebbles, Rico (player), Flipper, Blizzard
            Color[] aiColors = { new Color(0.3f, 0.75f, 0.35f), new Color(0.6f, 0.35f, 0.85f), new Color(0.25f, 0.55f, 0.95f) };
            int ai = 0;
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject();
                go.transform.SetParent(parent, false);
                if (i == 1)
                {
                    go.name = "Rico (Player)";
                    player = go.AddComponent<PlayerFisher>();
                    player.Setup(this, "Rico", new Color(0.92f, 0.25f, 0.25f), HoleXForIndex(i, count));
                    fishers.Add(player);
                }
                else
                {
                    var p = aiPersonalities[Mathf.Min(ai, aiPersonalities.Length - 1)];
                    go.name = p.name + " (AI)";
                    var a = go.AddComponent<AIFisher>();
                    a.Configure(p, 1f, 1f, 1f);
                    a.Setup(this, p.name, aiColors[ai % aiColors.Length], HoleXForIndex(i, count));
                    fishers.Add(a);
                    ai++;
                }
            }
        }

        void BuildFish()
        {
            var parent = new GameObject("Fish").transform;
            parent.SetParent(transform, false);
            for (int i = 0; i < fishInPond; i++)
            {
                var go = new GameObject("Fish " + i);
                go.transform.SetParent(parent, false);
                var f = go.AddComponent<Fish>();
                f.Init(this);
                var t = RandomFishType();
                f.Spawn(t, RandomPointInBand(t.minDepth01, t.maxDepth01));
                fish.Add(f);
            }
        }

        // ======================================================================
        // Round flow
        // ======================================================================

        public void StartRound(Difficulty d)
        {
            difficulty = d;
            StopAllCoroutines();
            rewardRoundId = System.Guid.NewGuid().ToString("N");

            float react = 1f, noise = 1f, speed = 1f;
            if (d == Difficulty.Easy) { react = 1.4f; noise = 1.6f; speed = 0.85f; }
            if (d == Difficulty.Hard) { react = 0.7f; noise = 0.5f; speed = 1.1f; }

            int ai = 0;
            foreach (var f in fishers)
            {
                var a = f as AIFisher;
                if (a != null)
                {
                    a.Configure(aiPersonalities[Mathf.Min(ai, aiPersonalities.Length - 1)], react, noise, speed);
                    ai++;
                }
                f.ResetForRound();
            }
            player.ApplyUpgrades();

            foreach (var f in fish)
            {
                var t = RandomFishType();
                f.Spawn(t, RandomPointInBand(t.minDepth01, t.maxDepth01));
            }

            popups.Clear();
            Paused = false;
            showOptions = false;
            Time.timeScale = 1f;
            TimeRemaining = roundDuration;
            countdown = countdownTime;
            State = GameState.Countdown;
        }

        void Update()
        {
            FitCamera();
            if (GameInput.DebugTogglePressed()) showAIDebug = !showAIDebug;
            if (GameInput.PausePressed() && (State == GameState.Playing || State == GameState.Countdown))
            {
                if (showOptions && optionsFromPause) showOptions = false;
                else SetPaused(!Paused);
            }

            float dt = Time.deltaTime;
            UpdateSplashes(dt);
            for (int i = popups.Count - 1; i >= 0; i--)
            {
                popups[i].t += dt;
                popups[i].pos += Vector2.up * dt * 0.8f;
                if (popups[i].t > 1.3f) popups.RemoveAt(i);
            }

            if (State == GameState.Countdown)
            {
                countdown -= dt;
                if (countdown <= 0f) State = GameState.Playing;
            }
            else if (State == GameState.Playing)
            {
                TimeRemaining -= dt;
                if (TimeRemaining <= 0f)
                {
                    TimeRemaining = 0f;
                    EndRound();
                }
            }
        }

        public void SetPaused(bool p)
        {
            Paused = p;
            if (!p) showOptions = false;
            Time.timeScale = p ? 0f : 1f;
        }

        void GoToMainMenu()
        {
            SetPaused(false);
            showOptions = false;
            if (string.IsNullOrEmpty(marketSceneName)) State = GameState.Intro;
            else SceneManager.LoadScene(marketSceneName);
        }

        void ExitGame()
        {
            if (!string.IsNullOrEmpty(marketSceneName)) { SceneManager.LoadScene(marketSceneName); return; }
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void OnDestroy()
        {
            Time.timeScale = 1f;
        }

        // ---------------- Splash effect ----------------

        public void SpawnSplash(Vector2 pos)
        {
            Sprite sp = Art.Sprite(Art.Splash, 0.6f, new Vector2(0.5f, 0.3f));
            if (sp == null) return;
            if (splashParent == null)
            {
                splashParent = new GameObject("Splashes").transform;
                splashParent.SetParent(transform, false);
            }
            Splash sl = null;
            foreach (var x in splashes) if (!x.sr.enabled) { sl = x; break; }
            if (sl == null)
            {
                sl = new Splash { sr = SpriteFactory.Create("Splash", splashParent, sp, Color.white, Vector2.zero, Vector2.one, 10) };
                splashes.Add(sl);
            }
            sl.t = 0f;
            sl.sr.enabled = true;
            sl.sr.transform.position = pos;
        }

        void UpdateSplashes(float dt)
        {
            foreach (var x in splashes)
            {
                if (!x.sr.enabled) continue;
                x.t += dt;
                float k = x.t / 0.45f;
                if (k >= 1f) { x.sr.enabled = false; continue; }
                float sc = 0.6f + 0.6f * k;
                x.sr.transform.localScale = new Vector3(sc, sc, 1f);
                x.sr.color = new Color(1f, 1f, 1f, 1f - k);
            }
        }

        void EndRound()
        {
            if (State == GameState.Results) return;
            ranking = fishers.OrderByDescending(f => f.Score).ThenByDescending(f => f.FishCaught).ToList();

            int place = ranking.IndexOf(player);
            coinsEarned = place >= 0 && place < coinRewards.Length ? coinRewards[place] : 0;
            FishSaveSystem.RecordReward(rewardRoundId, "IceFishing", coinsEarned, place + 1, "finished");
            State = GameState.Results;

            int hs = PlayerPrefs.GetInt(SaveKeys.IceFishingHighScore, 0);
            newHighScore = player.Score > hs;
            if (newHighScore) PlayerPrefs.SetInt(SaveKeys.IceFishingHighScore, player.Score);
            if (place == 0) PlayerPrefs.SetInt(SaveKeys.IceFishingWins, PlayerPrefs.GetInt(SaveKeys.IceFishingWins, 0) + 1);
            PlayerPrefs.Save();
        }

        // ======================================================================
        // Helpers used by fish and fishers
        // ======================================================================

        public FishType RandomFishType()
        {
            float total = 0f;
            foreach (var t in fishTypes) total += t.spawnWeight;
            float r = Random.value * total;
            foreach (var t in fishTypes)
            {
                r -= t.spawnWeight;
                if (r <= 0f) return t;
            }
            return fishTypes[fishTypes.Length - 1];
        }

        public Vector2 RandomPointInBand(float min01, float max01)
        {
            float x = Random.Range(pond.xMin + 0.5f, pond.xMax - 0.5f);
            float y = Mathf.Lerp(pond.yMin + 0.4f, PondTop - 0.4f, Random.Range(min01, max01));
            return new Vector2(x, y);
        }

        public Vector2 ClampToPond(Vector2 p, float pad)
        {
            return new Vector2(Mathf.Clamp(p.x, pond.xMin + pad, pond.xMax - pad), Mathf.Clamp(p.y, pond.yMin + pad, PondTop - pad));
        }

        /// <summary>Steering push away from the pond walls, 0 in the middle, up to ~1 at the edge.</summary>
        public Vector2 BoundaryPush(Vector2 p, float margin)
        {
            Vector2 push = Vector2.zero;
            if (p.x < pond.xMin + margin) push.x += (pond.xMin + margin - p.x) / margin;
            if (p.x > pond.xMax - margin) push.x -= (p.x - (pond.xMax - margin)) / margin;
            if (p.y < pond.yMin + margin) push.y += (pond.yMin + margin - p.y) / margin;
            if (p.y > PondTop - margin) push.y -= (p.y - (PondTop - margin)) / margin;
            return push;
        }

        public Fish FindCatchableFish(Vector2 hook, float radius)
        {
            Fish best = null;
            float bestD = float.MaxValue;
            foreach (var f in fish)
            {
                if (!f.Available) continue;
                float d = Vector2.Distance(hook, f.Position);
                if (d <= radius + f.Type.size * 0.3f && d < bestD) { bestD = d; best = f; }
            }
            return best;
        }

        public void OnFishCaught(Fisher who, Fish f)
        {
            AddPopup(f.Position, "+" + f.Type.points + " " + f.Type.name, f.Type.points >= 8 ? new Color(1f, 0.85f, 0.2f) : Color.white);
            f.Catch();
            StartCoroutine(RespawnLater(f, Random.Range(1f, 2.5f)));
        }

        public void OnMiss(Fisher who)
        {
            AddPopup(who.HookPos, "Miss!", new Color(0.8f, 0.85f, 0.9f));
        }

        void AddPopup(Vector2 pos, string text, Color c)
        {
            popups.Add(new Popup { pos = pos, text = text, color = c, t = 0f });
        }

        IEnumerator RespawnLater(Fish f, float delay)
        {
            yield return new WaitForSeconds(delay);
            var t = RandomFishType();
            Vector2 p = RandomPointInBand(t.minDepth01, t.maxDepth01);
            p.x = Random.value < 0.5f ? pond.xMin + 0.3f : pond.xMax - 0.3f; // swims in from a side
            f.Spawn(t, p);
        }

        // ======================================================================
        // UI (IMGUI, so there is zero setup: no Canvas, fonts, or TextMeshPro needed)
        // Uses the team's button and label PNGs; anything missing falls back to plain text buttons.
        // Layout is written for a 1920x1080 reference screen and scaled to fit (text stays sharp).
        // ======================================================================

        GUIStyle titleStyle, headStyle, bodyStyle, smallStyle, bigStyle, buttonStyle, panelStyle, centerStyle, tagStyle, tagTextStyle, darkCenterStyle;
        Texture2D panelTex, tagTex, barBg, barFill, dimTex;
        float s = 1f; // UI scale

        static readonly Color Navy = new Color(0.1f, 0.17f, 0.28f);
        const string NavyHex = "1A2B47";

        static Texture2D Tex(Color c)
        {
            var t = new Texture2D(1, 1);
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        /// <summary>Rounded "ice card" panel with a dark outline, to match the team's art style. 9-sliced.</summary>
        static Texture2D RoundedPanel(Color fill, Color outline)
        {
            const int n = 64, r = 20, line = 4;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, r, n - r), cy = Mathf.Clamp(y + 0.5f, r, n - r);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    Color c = d > r ? Color.clear : (d > r - line ? outline : fill);
                    float edge = Mathf.Clamp01(r + 0.5f - d);
                    c.a *= edge;
                    t.SetPixel(x, y, c);
                }
            t.Apply();
            return t;
        }

        Rect R(float x, float y, float w, float h) { return new Rect(x * s, y * s, w * s, h * s); }
        int F(int size) { return Mathf.Max(10, Mathf.RoundToInt(size * s)); }

        void EnsureStyles()
        {
            if (titleStyle == null)
            {
                panelTex = RoundedPanel(new Color(0.9f, 0.96f, 1f, 1f), Navy);
                tagTex = Tex(new Color(0.05f, 0.09f, 0.17f, 0.85f));
                barBg = Tex(new Color(0f, 0f, 0f, 0.6f));
                barFill = Tex(Color.white);
                dimTex = Tex(new Color(0f, 0.02f, 0.08f, 0.55f));

                panelStyle = new GUIStyle();
                panelStyle.normal.background = panelTex;
                panelStyle.border = new RectOffset(24, 24, 24, 24);
                tagStyle = new GUIStyle(GUI.skin.box);
                tagStyle.normal.background = tagTex;

                titleStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, richText = true };
                titleStyle.normal.textColor = Navy;
                headStyle = new GUIStyle(titleStyle);
                bigStyle = new GUIStyle(titleStyle);
                bigStyle.normal.textColor = Color.white;
                bodyStyle = new GUIStyle(GUI.skin.label) { wordWrap = true, richText = true, alignment = TextAnchor.UpperLeft };
                bodyStyle.normal.textColor = Navy;
                centerStyle = new GUIStyle(bodyStyle) { alignment = TextAnchor.MiddleCenter };
                darkCenterStyle = new GUIStyle(centerStyle);
                smallStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, richText = true };
                smallStyle.normal.textColor = Color.white;
                tagTextStyle = new GUIStyle(smallStyle) { fontStyle = FontStyle.Bold };
                buttonStyle = new GUIStyle(GUI.skin.button) { fontStyle = FontStyle.Bold };
            }
            titleStyle.fontSize = F(64);
            headStyle.fontSize = F(40);
            bigStyle.fontSize = F(200);
            bodyStyle.fontSize = F(28);
            centerStyle.fontSize = F(28);
            darkCenterStyle.fontSize = F(28);
            smallStyle.fontSize = F(22);
            tagTextStyle.fontSize = F(26);
            buttonStyle.fontSize = F(34);
        }

        void ShadowLabel(Rect r, string text, GUIStyle style)
        {
            Color old = style.normal.textColor;
            style.normal.textColor = new Color(0f, 0f, 0f, 0.7f);
            string plain = Regex.Replace(text, "</?color[^>]*>", "");
            float o = Mathf.Max(1f, 2f * s);
            GUI.Label(new Rect(r.x + o, r.y + o, r.width, r.height), plain, style);
            style.normal.textColor = old;
            GUI.Label(r, text, style);
        }

        // ---------- art helpers (all sizes in 1920x1080 reference units) ----------

        static float WidthFor(string art, float h)
        {
            Texture2D t = Art.Tex(art);
            return t == null ? h * 3f : h * t.width / t.height;
        }

        void Img(float x, float y, float h, string art)
        {
            Texture2D t = Art.Tex(art);
            if (t != null) GUI.DrawTexture(R(x, y, WidthFor(art, h), h), t, ScaleMode.ScaleToFit);
        }

        /// <summary>Picture button with a small hover grow. Falls back to a text button if the PNG is missing.</summary>
        bool ImgButton(float x, float y, float h, string art, string fallback)
        {
            Texture2D t = Art.Tex(art);
            float w = WidthFor(art, h);
            Rect r = R(x, y, w, h);
            if (t == null) return GUI.Button(r, fallback, buttonStyle);
            bool hover = r.Contains(Event.current.mousePosition);
            Rect d = hover ? new Rect(r.x - r.width * 0.03f, r.y - r.height * 0.03f, r.width * 1.06f, r.height * 1.06f) : r;
            GUI.DrawTexture(d, t, ScaleMode.ScaleToFit);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        /// <summary>The blank label PNG with white text on it (for numbers and option choices).</summary>
        void ValueTag(float x, float y, float w, float h, string text, Color tint)
        {
            Texture2D t = Art.Tex(Art.LabelBlank);
            Rect r = R(x, y, w, h);
            if (t != null)
            {
                GUI.color = tint;
                GUI.DrawTexture(r, t, ScaleMode.StretchToFill);
                GUI.color = Color.white;
            }
            else GUI.Box(r, GUIContent.none, tagStyle);
            GUI.Label(r, text, tagTextStyle);
        }

        bool ValueButton(float x, float y, float w, float h, string text, bool selected)
        {
            Rect r = R(x, y, w, h);
            bool hover = r.Contains(Event.current.mousePosition);
            Color tint = selected ? new Color(1f, 0.85f, 0.45f) : (hover ? new Color(0.85f, 0.92f, 1f) : new Color(0.7f, 0.75f, 0.85f));
            ValueTag(x, y, w, h, text, tint);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        Vector2 WorldToGui(Vector2 world)
        {
            Vector3 sp = cam.WorldToScreenPoint(world);
            return new Vector2(sp.x / s, (Screen.height - sp.y) / s);
        }

        static string Hex(Color c) { return ColorUtility.ToHtmlStringRGB(c); }
        static string Lighten(Color c) { return Hex(Color.Lerp(c, Color.white, 0.35f)); }
        static string Darken(Color c) { return Hex(Color.Lerp(c, Color.black, 0.3f)); }

        // ---------- main GUI ----------

        void OnGUI()
        {
            if (cam == null) return;
            s = Mathf.Min(Screen.width / 1920f, Screen.height / 1080f);
            EnsureStyles();
            float W = Screen.width / s;
            float H = Screen.height / s;

            DrawWorldLabels();

            switch (State)
            {
                case GameState.Intro:
                    if (showOptions) DrawOptions(W, H); else DrawIntro(W, H);
                    break;
                case GameState.Countdown:
                case GameState.Playing:
                    DrawHud(W, H);
                    if (State == GameState.Countdown && !Paused)
                    {
                        int n = Mathf.CeilToInt(countdown);
                        ShadowLabel(R(0, H * 0.28f, W, 240), n > 0 ? n.ToString() : "GO!", bigStyle);
                    }
                    if (Paused)
                    {
                        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), dimTex);
                        if (showOptions) DrawOptions(W, H); else DrawPauseMenu(W, H);
                    }
                    break;
                case GameState.Results: DrawResults(W, H); break;
            }
        }

        void DrawWorldLabels()
        {
            if (State == GameState.Intro || State == GameState.Results) return;

            foreach (var f in fishers)
            {
                Vector2 g = WorldToGui(f.LabelAnchor);

                // Name tag PNG + score on the blank label
                string nameArt = Art.NameLabel(f.DisplayName);
                float tagH = 50;
                float nameW = Art.Tex(nameArt) != null ? WidthFor(nameArt, tagH) : 160;
                float total = nameW + 8 + 84;
                float x0 = g.x - total * 0.5f;
                float y0 = g.y - tagH - 6;
                if (Art.Tex(nameArt) != null) Img(x0, y0, tagH, nameArt);
                else { GUI.Box(R(x0, y0, nameW, tagH), GUIContent.none, tagStyle); GUI.Label(R(x0, y0, nameW, tagH), f.DisplayName, tagTextStyle); }
                ValueTag(x0 + nameW + 8, y0, 84, tagH, f.Score.ToString(), Color.white);

                // AI debug (Tab): strategy | action, and the TARGET label with the fish name
                var ai = f as AIFisher;
                if (ai != null && showAIDebug && State == GameState.Playing)
                {
                    float bw = 330, bh = 104;
                    float by = y0 - bh - 8;
                    float bxx = Mathf.Clamp(g.x - bw * 0.5f, 8, Screen.width / s - bw - 8);
                    GUI.Box(R(bxx, by, bw, bh), GUIContent.none, tagStyle);
                    GUI.Label(R(bxx, by + 6, bw, 44), "<b>" + ai.Strategy + "</b> | " + ai.Action, smallStyle);
                    float th = 38;
                    float tw = Art.Tex(Art.LabelTarget) != null ? WidthFor(Art.LabelTarget, th) : 0;
                    if (tw > 0) Img(bxx + 12, by + 56, th, Art.LabelTarget);
                    string tgt = ai.Target != null ? ai.Target.Type.name : "none";
                    GUI.Label(R(bxx + 12 + tw + 8, by + 52, bw - tw - 32, 46), (tw > 0 ? "" : "Target: ") + "<b>" + tgt + "</b>", smallStyle);
                }

                if (f.OnCooldown && f.CooldownMax > 0f && State == GameState.Playing)
                {
                    Vector2 hg = WorldToGui(f.HookPos);
                    Rect bg = R(hg.x - 35, hg.y + 34, 70, 10);
                    GUI.DrawTexture(bg, barBg);
                    GUI.color = f.Color;
                    GUI.DrawTexture(new Rect(bg.x, bg.y, bg.width * (1f - f.Cooldown / f.CooldownMax), bg.height), barFill);
                    GUI.color = Color.white;
                }
            }

            foreach (var p in popups)
            {
                Vector2 g = WorldToGui(p.pos);
                Color c = p.color; c.a = Mathf.Clamp01(1.3f - p.t);
                GUI.color = c;
                ShadowLabel(R(g.x - 200, g.y - 25, 400, 50), "<b><size=" + F(32) + ">" + p.text + "</size></b>", smallStyle);
                GUI.color = Color.white;
            }
        }

        void DrawHud(float W, float H)
        {
            // Pause button (top right). Esc or P also pauses.
            if (!Paused)
            {
                float ph = 64;
                if (ImgButton(W - WidthFor(Art.BtnPause, ph) - 20, 16, ph, Art.BtnPause, "Pause")) SetPaused(true);
            }

            // Scoreboard (bottom left): SCORE label, then each penguin's name tag + score
            var order = fishers.OrderByDescending(f => f.Score).ToList();
            float rowH = 50, rowGap = 10, boardW = 380;
            float boardH = 104 + order.Count * (rowH + rowGap);
            float bx = 16, byTop = H - boardH - 16;
            GUI.Box(R(bx, byTop, boardW, boardH), GUIContent.none, panelStyle);
            if (Art.Tex(Art.LabelScore) != null) Img(bx + (boardW - WidthFor(Art.LabelScore, 56)) * 0.5f, byTop + 16, 56, Art.LabelScore);
            else GUI.Label(R(bx, byTop + 16, boardW, 56), "<b>SCORE</b>", centerStyle);
            for (int i = 0; i < order.Count; i++)
            {
                var f = order[i];
                float y = byTop + 84 + i * (rowH + rowGap);
                GUI.Label(R(bx + 22, y, 36, rowH), "<b>" + (i + 1) + "</b>", centerStyle);
                string nameArt = Art.NameLabel(f.DisplayName);
                if (Art.Tex(nameArt) != null) Img(bx + 64, y, rowH, nameArt);
                else GUI.Label(R(bx + 64, y, 170, rowH), "<b><color=#" + Darken(f.Color) + ">" + f.DisplayName + "</color></b>", bodyStyle);
                ValueTag(bx + 250, y, 104, rowH, f.Score.ToString(), Color.white);
            }

            // Status (bottom centre): SPACE TO STRIKE when ready, WAIT + bar while re-baiting
            float sh = 64;
            if (!player.OnCooldown)
            {
                if (Art.Tex(Art.LabelStrike) != null) Img(W * 0.5f - WidthFor(Art.LabelStrike, sh) * 0.5f, H - sh - 22, sh, Art.LabelStrike);
                else ValueTag(W * 0.5f - 220, H - sh - 22, 440, sh, "Ready! SPACE to strike", new Color(0.4f, 0.8f, 0.5f));
            }
            else
            {
                float ww = WidthFor(Art.LabelWait, sh);
                float wx = W * 0.5f - ww * 0.5f;
                if (Art.Tex(Art.LabelWait) != null) Img(wx, H - sh - 34, sh, Art.LabelWait);
                else ValueTag(wx, H - sh - 34, ww, sh, "Re-baiting...", Color.white);
                Rect bar = R(wx + 10, H - 26, ww - 20, 10);
                GUI.DrawTexture(bar, barBg);
                GUI.color = new Color(1f, 0.7f, 0.35f);
                float k = player.CooldownMax > 0f ? 1f - player.Cooldown / player.CooldownMax : 1f;
                GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * k, bar.height), barFill);
                GUI.color = Color.white;
            }

            // Timer (bottom right): TIME label + time on the blank label
            int secs = Mathf.CeilToInt(TimeRemaining);
            string time = (secs / 60) + ":" + (secs % 60).ToString("00");
            float th = 64;
            float tlw = Art.Tex(Art.LabelTime) != null ? WidthFor(Art.LabelTime, th) : 0;
            float tx = W - 16 - 150 - 10 - tlw;
            if (tlw > 0) Img(tx, H - th - 22, th, Art.LabelTime);
            ValueTag(tx + tlw + 10, H - th - 22, 150, th, (tlw > 0 ? "" : "Time ") + time,
                TimeRemaining < 10f ? new Color(1f, 0.55f, 0.5f) : Color.white);
        }

        void DrawIntro(float W, float H)
        {
            Rect p = new Rect(W * 0.5f - 680, H * 0.5f - 520, 1360, 1040);
            GUI.Box(R(p.x, p.y, p.width, p.height), GUIContent.none, panelStyle);

            // Logo (team's ICE FISHING sign)
            float lh = 250;
            if (Art.Tex(Art.Logo) != null) Img(p.x + (p.width - WidthFor(Art.Logo, lh)) * 0.5f, p.y + 18, lh, Art.Logo);
            else GUI.Label(R(p.x, p.y + 60, p.width, 100), "ICE FISHING", titleStyle);
            GUI.Label(R(p.x, p.y + 272, p.width, 44), "<b>Out-fish the other penguins before time runs out!</b>", centerStyle);

            // A penguin standing on the panel corner for flavour
            if (Art.Tex(Art.PenguinIdle) != null) Img(p.x + 40, p.y + 30, 200, Art.PenguinIdle);

            string howTo =
                "<b>HOW TO PLAY</b>\n" +
                "- Move your hook with <b>WASD</b> or the <b>arrow keys</b>. Hold <b>Shift</b> to sneak.\n" +
                "- Press <b>Space</b> when a fish is inside your hook's ring. The bobber dips when one is close!\n" +
                "- A miss means re-baiting for a moment, so time it well.\n" +
                "- Fast hooks scare fish. A still, baited hook draws them in.\n" +
                "- Most points after " + Mathf.RoundToInt(roundDuration) + " seconds wins.  <b>Esc</b> pauses, <b>Tab</b> shows the AI's thinking.";
            GUI.Label(R(p.x + 80, p.y + 330, p.width - 160, 260), howTo, bodyStyle);

            // Fish legend with the fish pictures
            GUI.Label(R(p.x + 80, p.y + 592, 400, 40), "<b>FISH</b>", bodyStyle);
            float fx = p.x + 80;
            foreach (var t in fishTypes)
            {
                string art = Art.FishArt(t);
                if (Art.Tex(art) != null) Img(fx, p.y + 640, 50, art);
                GUI.Label(R(fx + 84, p.y + 628, 320, 110), "<b>" + t.name + "</b>\n<size=" + F(22) + ">" + t.points + " pt" + (t.points == 1 ? "" : "s") + ", " + Describe(t) + "</size>", bodyStyle);
                fx += 410;
            }

            // Buttons: PLAY, OPTIONS, EXIT
            float bh = 100;
            float wPlay = WidthFor(Art.BtnPlay, bh), wOpt = WidthFor(Art.BtnOptions, bh), wExit = WidthFor(Art.BtnExit, bh);
            float gap = 30, rowW = wPlay + wOpt + wExit + gap * 2;
            float bx = p.x + (p.width - rowW) * 0.5f, by = p.y + 760;
            if (ImgButton(bx, by, bh, Art.BtnPlay, "Play")) StartRound(difficulty);
            if (ImgButton(bx + wPlay + gap, by, bh, Art.BtnOptions, "Options")) { showOptions = true; optionsFromPause = false; }
            if (ImgButton(bx + wPlay + wOpt + gap * 2, by, bh, Art.BtnExit, "Exit")) ExitGame();

            int coins = PlayerPrefs.GetInt(SaveKeys.Coins, 0);
            int hs = PlayerPrefs.GetInt(SaveKeys.IceFishingHighScore, 0);
            GUI.Label(R(p.x, p.y + 900, p.width, 50),
                "Difficulty: <b>" + difficulty + "</b>      Coins: <b>" + coins + "</b>      High score: <b>" + hs + "</b>", centerStyle);
        }

        static string Describe(FishType t)
        {
            if (t.points >= 8) return "rare, deep, skittish";
            if (t.points >= 3) return "mid-depth, a bit shy";
            return "common, loves bait";
        }

        void DrawOptions(float W, float H)
        {
            Rect p = new Rect(W * 0.5f - 480, H * 0.5f - 330, 960, 660);
            GUI.Box(R(p.x, p.y, p.width, p.height), GUIContent.none, panelStyle);
            float oh = 90;
            if (Art.Tex(Art.BtnOptions) != null) Img(p.x + (p.width - WidthFor(Art.BtnOptions, oh)) * 0.5f, p.y + 30, oh, Art.BtnOptions);
            else GUI.Label(R(p.x, p.y + 30, p.width, oh), "OPTIONS", titleStyle);

            GUI.Label(R(p.x, p.y + 150, p.width, 44), "<b>Difficulty</b>", centerStyle);
            string[] names = { "EASY", "NORMAL", "HARD" };
            float bw = 240, bh = 72, gap = 24, bx = p.x + (p.width - (bw * 3 + gap * 2)) * 0.5f;
            for (int i = 0; i < 3; i++)
            {
                if (ValueButton(bx + i * (bw + gap), p.y + 200, bw, bh, names[i], (int)difficulty == i))
                {
                    difficulty = (Difficulty)i;
                    GameSettings.Current = difficulty;
                }
            }
            if (optionsFromPause)
                GUI.Label(R(p.x, p.y + 280, p.width, 36), "<size=" + F(22) + ">Difficulty changes apply next round.</size>", centerStyle);

            GUI.Label(R(p.x, p.y + 330, p.width, 44), "<b>AI debug labels (Tab)</b>", centerStyle);
            if (ValueButton(p.x + (p.width - 240) * 0.5f, p.y + 380, 240, bh, showAIDebug ? "ON" : "OFF", showAIDebug))
                showAIDebug = !showAIDebug;

            float backH = 90;
            if (ImgButton(p.x + (p.width - WidthFor(Art.BtnBack, backH)) * 0.5f, p.y + 520, backH, Art.BtnBack, "Back"))
                showOptions = false;
        }

        void DrawPauseMenu(float W, float H)
        {
            float ph = 640;
            float pw = WidthFor(Art.PausedMenu, ph);
            float px = W * 0.5f - pw * 0.5f, py = H * 0.5f - ph * 0.5f;
            bool options, backToHub, resume;
            if (Art.Tex(Art.PausedMenu) != null)
            {
                Img(px, py, ph, Art.PausedMenu);
                options = HotSpot(px, py, pw, ph, 0.29f, 0.44f);
                // The old label is part of the panel texture. Cover just that row.
                Rect hubRow = R(px + pw * 0.15f, py + ph * 0.463f, pw * 0.73f, ph * 0.175f);
                Texture2D hubButton = Art.Tex("back-to-hub");
                if (hubButton != null)
                {
                    GUI.DrawTexture(hubRow, hubButton, ScaleMode.StretchToFill);
                    backToHub = HotSpot(hubRow);
                }
                else
                    backToHub = GUI.Button(hubRow, "Back to Hub", buttonStyle);
                resume = HotSpot(px, py, pw, ph, 0.66f, 0.83f);
            }
            else
            {
                GUI.Box(R(px, py, pw, ph), GUIContent.none, panelStyle);
                GUI.Label(R(px, py + 30, pw, 80), "PAUSED", titleStyle);
                options = GUI.Button(R(px + 60, py + 170, pw - 120, 90), "Options", buttonStyle);
                backToHub = GUI.Button(R(px + 60, py + 290, pw - 120, 90), "Back to Hub", buttonStyle);
                resume = GUI.Button(R(px + 60, py + 410, pw - 120, 90), "Resume", buttonStyle);
            }
            if (options) { showOptions = true; optionsFromPause = true; }
            if (backToHub) ReturnToHub();
            if (resume) SetPaused(false);
        }

        void ReturnToHub()
        {
            SetPaused(false);
            if (GameManager.Instance != null) GameManager.Instance.LoadHub();
            else SceneManager.LoadScene("Hub");
        }

        bool HotSpot(float px, float py, float pw, float ph, float top01, float bottom01)
        {
            Rect r = R(px + pw * 0.15f, py + ph * top01, pw * 0.73f, ph * (bottom01 - top01));
            return HotSpot(r);
        }

        bool HotSpot(Rect r)
        {
            if (r.Contains(Event.current.mousePosition))
            {
                GUI.color = new Color(1f, 1f, 1f, 0.18f);
                GUI.DrawTexture(r, barFill);
                GUI.color = Color.white;
            }
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        void DrawResults(float W, float H)
        {
            Rect p = new Rect(W * 0.5f - 620, H * 0.5f - 520, 1240, 1040);
            GUI.Box(R(p.x, p.y, p.width, p.height), GUIContent.none, panelStyle);
            int place = ranking.IndexOf(player);

            float lh = 210;
            if (Art.Tex(Art.Leaderboard) != null) Img(p.x + (p.width - WidthFor(Art.Leaderboard, lh)) * 0.5f, p.y + 16, lh, Art.Leaderboard);
            GUI.Label(R(p.x, p.y + 228, p.width, 76), place == 0 ? "YOU WIN!" : "TIME'S UP!", titleStyle);

            // Rico celebrates if he won, otherwise just stands there
            string pose = place == 0 ? Art.PenguinJump : Art.PenguinIdle;
            if (Art.Tex(pose) != null) Img(p.x + p.width - 230, p.y + 30, 200, pose);

            string[] medals = { "1st", "2nd", "3rd", "4th" };
            for (int i = 0; i < ranking.Count; i++)
            {
                var f = ranking[i];
                float y = p.y + 320 + i * 66;
                GUI.Label(R(p.x + 150, y, 100, 56), "<b>" + (i < medals.Length ? medals[i] : (i + 1).ToString()) + "</b>", bodyStyle);
                string nameArt = Art.NameLabel(f.DisplayName);
                if (Art.Tex(nameArt) != null) Img(p.x + 260, y, 52, nameArt);
                else GUI.Label(R(p.x + 260, y, 220, 56), "<b><color=#" + Darken(f.Color) + ">" + f.DisplayName + "</color></b>", bodyStyle);
                GUI.Label(R(p.x + 440, y, 120, 56), f.IsPlayer ? "(you)" : "", bodyStyle);
                ValueTag(p.x + 570, y, 160, 52, f.Score + " pts", Color.white);
                GUI.Label(R(p.x + 760, y + 6, 260, 56), i < coinRewards.Length ? "+" + coinRewards[i] + " coins" : "", bodyStyle);
            }

            string summary = "You caught <b>" + player.FishCaught + "</b> fish for <b>" + player.Score + "</b> points and earned <b>" + coinsEarned + "</b> coins." +
                             (newHighScore ? "  <color=#C08A00><b>New high score!</b></color>" : "") +
                             "\nTotal coins: <b>" + PlayerPrefs.GetInt(SaveKeys.Coins, 0) + "</b>";
            GUI.Label(R(p.x + 40, p.y + 600, p.width - 80, 110), summary, centerStyle);

            float bh = 100;
            float wPlay = WidthFor(Art.BtnPlay, bh), wMenu = WidthFor(Art.BtnMainMenu, bh);
            float gap = 40, bx = p.x + (p.width - (wPlay + wMenu + gap)) * 0.5f, by = p.y + 760;
            GUI.Label(R(p.x, by - 40, p.width, 36), "<size=" + F(22) + ">Play again or head back</size>", centerStyle);
            if (ImgButton(bx, by, bh, Art.BtnPlay, "Play Again")) StartRound(difficulty);
            if (ImgButton(bx + wPlay + gap, by, bh, Art.BtnMainMenu, "Main Menu")) GoToMainMenu();
        }
    }
}
