using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PenguinLife.IceFishing
{
    public enum AIStrategy { Safe, Balanced, Greedy }
    public enum AIAction { Patrol, Reposition, Wait, Attempt }

    [Serializable]
    public class AIPersonality
    {
        public string name = "AI";
        [Tooltip("Seconds between big decisions (lower = sharper)")] public float reactionTime = 0.4f;
        [Tooltip("How badly it misjudges fish position (world units)")] public float perceptionNoise = 0.25f;
        [Range(0f, 1f)] public float riskTolerance = 0.5f;
        public float speedMult = 1f;
        [Range(0f, 1f), Tooltip("How long it is willing to wait for fish to come to the bait")] public float patience = 0.5f;
    }

    /// <summary>Everything the decision trees are allowed to look at.</summary>
    public class AIContext
    {
        public AIFisher self;
        public IceFishingGame game;
        public Fish target;
        public Vector2 targetPos;   // perceived (noisy) position
        public Vector2 targetVel;

        public float TimeFraction { get { return game.TimeFraction; } }
        public int BestRivalScore
        {
            get
            {
                int b = 0;
                foreach (var f in game.fishers) if (f != self && f.Score > b) b = f.Score;
                return b;
            }
        }
        /// <summary>Positive = behind the best rival by that many points.</summary>
        public int Gap { get { return BestRivalScore - self.Score; } }
        public float DistToTarget { get { return target == null ? float.MaxValue : Vector2.Distance(self.HookPos, targetPos); } }
        public bool TargetApproaching { get { return target != null && Vector2.Dot(targetVel, self.HookPos - targetPos) > 0.1f; } }
        public bool TargetEscaping { get { return target != null && Vector2.Distance(self.HookPos, targetPos + targetVel * 0.25f) > self.CatchRadius; } }
    }

    /// <summary>
    /// AI penguin using a 3-level decision process:
    ///  1. STRATEGY (decision tree): Safe / Balanced / Greedy from score gap, time left, and personality.
    ///  2. SELECTION (utility scoring): rate every reachable fish by value, distance, direction,
    ///     skittishness, and whether a rival is closer, weighted by the chosen strategy.
    ///  3. ACTION (decision tree): Patrol, Reposition, Wait for the fish to come to the bait, or Attempt.
    /// </summary>
    public class AIFisher : Fisher
    {
        public AIPersonality personality = new AIPersonality();

        public AIStrategy Strategy { get; private set; }
        public AIAction Action { get; private set; }
        public Fish Target { get; private set; }
        public string StrategyTrace { get; private set; }
        public string ActionTrace { get; private set; }

        DecisionNode<AIContext, AIStrategy> strategyTree;
        DecisionNode<AIContext, AIAction> actionTree;
        readonly AIContext ctx = new AIContext();
        readonly List<string> trace = new List<string>();

        float thinkTimer;
        float actionTimer;
        Vector2 noiseOffset;
        Vector2 patrolPoint;
        float patrolTimer;

        public override void Setup(IceFishingGame g, string displayName, Color color, float holeX)
        {
            base.Setup(g, displayName, color, holeX);
            ctx.self = this;
            ctx.game = g;
            BuildTrees();
        }

        public void Configure(AIPersonality p, float difficultyReaction, float difficultyNoise, float difficultySpeed)
        {
            personality = new AIPersonality
            {
                name = p.name,
                reactionTime = p.reactionTime * difficultyReaction,
                perceptionNoise = p.perceptionNoise * difficultyNoise,
                riskTolerance = p.riskTolerance,
                speedMult = p.speedMult * difficultySpeed,
                patience = p.patience
            };
        }

        public override void ResetForRound()
        {
            base.ResetForRound();
            Target = null;
            Strategy = AIStrategy.Balanced;
            Action = AIAction.Patrol;
            thinkTimer = 0f;
            actionTimer = 0f;
            patrolTimer = 0f;
            StrategyTrace = "";
            ActionTrace = "";
        }

        // ---------------- Decision trees ----------------

        static DecisionNode<AIContext, AIStrategy> S(AIStrategy r) { return new DecisionLeaf<AIContext, AIStrategy>(r); }
        static DecisionNode<AIContext, AIStrategy> S(string q, Func<AIContext, bool> t,
            DecisionNode<AIContext, AIStrategy> yes, DecisionNode<AIContext, AIStrategy> no)
        { return new DecisionBranch<AIContext, AIStrategy>(q, t, yes, no); }

        static DecisionNode<AIContext, AIAction> A(AIAction r) { return new DecisionLeaf<AIContext, AIAction>(r); }
        static DecisionNode<AIContext, AIAction> A(string q, Func<AIContext, bool> t,
            DecisionNode<AIContext, AIAction> yes, DecisionNode<AIContext, AIAction> no)
        { return new DecisionBranch<AIContext, AIAction>(q, t, yes, no); }

        void BuildTrees()
        {
            // LEVEL 1: STRATEGY
            strategyTree =
                S("Late game (<35% time)?", c => c.TimeFraction < 0.35f,
                    S("Behind leader?", c => c.Gap > 0,
                        S("Gap > 5 pts?", c => c.Gap > 5, S(AIStrategy.Greedy), S(AIStrategy.Balanced)),
                        S(AIStrategy.Safe)),
                    S("Risk taker?", c => c.self.personality.riskTolerance > 0.6f,
                        S(AIStrategy.Greedy),
                        S("Behind by > 3?", c => c.Gap > 3,
                            S(AIStrategy.Balanced),
                            S("Cautious?", c => c.self.personality.riskTolerance < 0.4f,
                                S(AIStrategy.Safe), S(AIStrategy.Balanced)))));

            // LEVEL 3: ACTION
            actionTree =
                A("On cooldown?", c => c.self.OnCooldown,
                    A("Has target?", c => c.target != null, A(AIAction.Reposition), A(AIAction.Wait)),
                    A("Has target?", c => c.target != null,
                        A("In catch radius?", c => c.DistToTarget <= c.self.CatchRadius,
                            A("Centered on hook?", c => c.DistToTarget <= c.self.CatchRadius * 0.6f,
                                A(AIAction.Attempt),
                                A("About to escape?", c => c.TargetEscaping, A(AIAction.Attempt), A(AIAction.Wait))),
                            A("Coming to bait & close?",
                                c => c.TargetApproaching && c.DistToTarget < 1.2f + 1.2f * c.self.personality.patience,
                                A(AIAction.Wait), A(AIAction.Reposition))),
                        A(AIAction.Patrol)));
        }

        // ---------------- Think loop ----------------

        protected override void Think(float dt)
        {
            if (Target != null && !Target.Available) { Target = null; thinkTimer = 0f; }

            // Levels 1 + 2 run at the AI's reaction speed.
            thinkTimer -= dt;
            if (thinkTimer <= 0f)
            {
                thinkTimer = personality.reactionTime * Random.Range(0.8f, 1.2f);

                trace.Clear();
                Strategy = strategyTree.Decide(ctx, trace);
                StrategyTrace = string.Join(" > ", trace);

                Target = SelectTarget();
                noiseOffset = Random.insideUnitCircle * personality.perceptionNoise;
            }

            // Perception (noisy) every frame.
            ctx.target = Target;
            if (Target != null)
            {
                ctx.targetPos = Target.Position + noiseOffset;
                ctx.targetVel = Target.Velocity;
            }

            // Level 3 runs a bit faster than strategy.
            actionTimer -= dt;
            if (actionTimer <= 0f)
            {
                actionTimer = personality.reactionTime * 0.35f;
                trace.Clear();
                Action = actionTree.Decide(ctx, trace);
                ActionTrace = string.Join(" > ", trace);
            }

            Execute(dt);
        }

        void Execute(float dt)
        {
            switch (Action)
            {
                case AIAction.Attempt:
                    bool caught = AttemptCatch();
                    Action = AIAction.Wait;
                    if (!caught) { Target = null; thinkTimer = 0f; }
                    break;

                case AIAction.Reposition:
                    if (Target == null) break;
                    float dist = Vector2.Distance(HookPos, ctx.targetPos);
                    float lead = Mathf.Clamp(dist / Mathf.Max(0.1f, hookSpeed), 0f, 1.2f);
                    Vector2 intercept = ctx.targetPos + ctx.targetVel * lead;
                    // Sneak in slowly when close so the fish is not scared off.
                    float mult = dist > 2.2f ? personality.speedMult : 0.4f;
                    MoveHookToward(intercept, mult);
                    break;

                case AIAction.Patrol:
                    patrolTimer -= dt;
                    if (patrolTimer <= 0f || Vector2.Distance(HookPos, patrolPoint) < 0.1f && patrolTimer < 1f)
                        PickPatrolPoint();
                    MoveHookToward(patrolPoint, 0.4f);
                    break;

                case AIAction.Wait:
                    // Hold still so the bait becomes active and attracts fish.
                    break;
            }
        }

        /// <summary>LEVEL 2: utility-based fish selection, weighted by strategy.</summary>
        Fish SelectTarget()
        {
            float wValue, wDist, wSkittish;
            switch (Strategy)
            {
                case AIStrategy.Safe: wValue = 0.5f; wDist = 1.3f; wSkittish = 2f; break;
                case AIStrategy.Greedy: wValue = 1.8f; wDist = 0.45f; wSkittish = 0.3f; break;
                default: wValue = 1f; wDist = 0.9f; wSkittish = 1f; break;
            }

            Fish best = null;
            float bestU = float.MinValue;
            foreach (var f in game.fish)
            {
                if (!f.Available || !InReach(f.Position)) continue;

                Vector2 predicted = f.Position + f.Velocity * 0.6f;
                float dist = Vector2.Distance(HookPos, predicted);
                float u = wValue * f.Type.points - wDist * dist - wSkittish * f.Type.skittishness * 2f;

                if (Vector2.Dot(f.Velocity, HookPos - f.Position) > 0f) u += 0.8f;   // swimming toward us
                if (f.State == FishState.Attracted) u += 0.5f;
                if (f.State == FishState.Flee) u -= 1.5f;

                foreach (var o in game.fishers)
                {
                    if (o == this) continue;
                    if (Vector2.Distance(o.HookPos, f.Position) < dist * 0.6f) { u -= 1.2f; break; } // a rival is closer
                }

                if (f == Target) u += 0.75f; // stick with current target, avoids jitter

                if (u > bestU) { bestU = u; best = f; }
            }
            return best;
        }

        void PickPatrolPoint()
        {
            float lo, hi;
            switch (Strategy)
            {
                case AIStrategy.Greedy: lo = 0.05f; hi = 0.35f; break; // deep, where golden salmon live
                case AIStrategy.Safe: lo = 0.6f; hi = 0.95f; break;    // shallow, lots of minnows
                default: lo = 0.3f; hi = 0.7f; break;
            }
            float x = Random.Range(MinX, MaxX);
            float y = Mathf.Lerp(MinY, MaxY, Random.Range(lo, hi));
            patrolPoint = new Vector2(x, y);
            patrolTimer = Random.Range(3f, 5f);
        }

        public string DebugSummary()
        {
            string t = Target != null ? Target.Type.name : "none";
            return Strategy + " | " + Action + "\nTarget: " + t;
        }
    }
}
