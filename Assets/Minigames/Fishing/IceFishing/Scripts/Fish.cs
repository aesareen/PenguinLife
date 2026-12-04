using UnityEngine;

namespace PenguinLife.IceFishing
{
    public enum FishState { Wander, Attracted, Flee }

    /// <summary>
    /// Fish movement AI (steering based):
    ///  - Wander: swim to random points inside its preferred depth band.
    ///  - Attracted: if a hook is held still with bait nearby, swim toward it and circle it.
    ///  - Flee: if a hook strikes or moves fast nearby, swim away (skittish fish flee further).
    ///  - Always pushed back from the pond edges so it stays in bounds.
    /// </summary>
    public class Fish : MonoBehaviour
    {
        public FishType Type { get; private set; }
        public FishState State { get; private set; }
        public Vector2 Velocity { get; private set; }
        public Vector2 Position { get { return transform.position; } }
        public bool Available { get { return gameObject.activeSelf && !caught; } }

        IceFishingGame game;
        Transform body;
        SpriteRenderer bodySr, tailSr, finSr, eyeSr;

        Vector2 wanderTarget;
        float retargetTimer;
        float fleeTimer;
        Vector2 fleeFrom;
        float interestTimer;
        bool interested;
        bool caught;
        float wiggle;

        public void Init(IceFishingGame g)
        {
            game = g;
            body = new GameObject("Body").transform;
            body.SetParent(transform, false);
            // Faces right by default. Child positions are in "fish units", body is scaled by type size.
            tailSr = SpriteFactory.Create("Tail", body, SpriteFactory.Square, Color.white, new Vector2(-0.55f, 0f), new Vector2(0.38f, 0.38f), 1, 45f);
            bodySr = SpriteFactory.Create("Body", body, SpriteFactory.Circle, Color.white, Vector2.zero, new Vector2(1.1f, 0.6f), 2);
            finSr = SpriteFactory.Create("Fin", body, SpriteFactory.Circle, Color.white, new Vector2(-0.05f, 0.22f), new Vector2(0.35f, 0.18f), 1);
            eyeSr = SpriteFactory.Create("Eye", body, SpriteFactory.Circle, new Color(0.08f, 0.08f, 0.12f), new Vector2(0.3f, 0.06f), new Vector2(0.1f, 0.1f), 3);
        }

        public void Spawn(FishType type, Vector2 pos)
        {
            Type = type;
            caught = false;
            transform.position = new Vector3(pos.x, pos.y, 0f);
            // Team art: one picture per fish type, about 1.45 x its size wide. Falls back to drawn shapes.
            Texture2D tex = Art.Tex(Art.FishArt(type));
            Sprite art = tex == null ? null : Art.Sprite(Art.FishArt(type), 1.45f * tex.height / tex.width, new Vector2(0.5f, 0.5f));
            bool useArt = art != null;
            tailSr.enabled = finSr.enabled = eyeSr.enabled = !useArt;
            if (useArt)
            {
                bodySr.sprite = art;
                bodySr.color = Color.white;
                bodySr.transform.localScale = Vector3.one;
            }
            else
            {
                bodySr.color = type.color;
                Color dark = type.color * 0.75f; dark.a = 1f;
                tailSr.color = dark;
                finSr.color = dark;
            }
            body.localScale = new Vector3(type.size, type.size, 1f);
            Velocity = Random.insideUnitCircle * type.speed * 0.5f;
            State = FishState.Wander;
            fleeTimer = 0f;
            interestTimer = 0f;
            wiggle = Random.value * 10f;
            PickWanderTarget();
            gameObject.SetActive(true);
        }

        public void Catch()
        {
            caught = true;
            gameObject.SetActive(false);
        }

        void Update()
        {
            if (game == null || Type == null) return;
            float dt = Time.deltaTime;
            Vector2 pos = Position;
            Vector2 desired;

            // 1) Scared by a hook that just struck or is moving fast?
            Fisher scary = null;
            float best = float.MaxValue;
            float scareRadius = 1.0f + 1.8f * Type.skittishness;
            foreach (var f in game.fishers)
            {
                if (!f.IsScary) continue;
                float d = Vector2.Distance(f.HookPos, pos);
                if (d < scareRadius && d < best) { best = d; scary = f; }
            }
            if (scary != null)
            {
                fleeTimer = 0.6f + 0.9f * Type.skittishness;
                fleeFrom = scary.HookPos;
                interested = false;
            }

            if (fleeTimer > 0f)
            {
                fleeTimer -= dt;
                State = FishState.Flee;
                Vector2 away = pos - fleeFrom;
                if (away.sqrMagnitude < 0.0001f) away = Random.insideUnitCircle;
                desired = away.normalized * Type.speed * 1.9f;
            }
            else
            {
                // 2) Interested in bait? Re-roll interest every couple of seconds.
                interestTimer -= dt;
                if (interestTimer <= 0f)
                {
                    interestTimer = Random.Range(1.5f, 3f);
                    interested = Random.value < Type.baitAttraction;
                }
                Fisher bait = interested ? FindBait(pos) : null;

                if (bait != null)
                {
                    State = FishState.Attracted;
                    Vector2 to = bait.HookPos - pos;
                    float dist = to.magnitude;
                    float spd = Type.speed * 0.7f * Mathf.Clamp01(dist / 1.0f);
                    desired = (dist > 0.001f ? to / dist : Vector2.zero) * spd;
                    if (dist < 0.9f) desired += new Vector2(-to.y, to.x).normalized * Type.speed * 0.35f; // nibble/circle around bait
                }
                else
                {
                    // 3) Wander inside preferred depth band.
                    State = FishState.Wander;
                    retargetTimer -= dt;
                    if (retargetTimer <= 0f || Vector2.Distance(pos, wanderTarget) < 0.4f) PickWanderTarget();
                    desired = (wanderTarget - pos).normalized * Type.speed;
                }
            }

            // 4) Stay inside the pond.
            desired += game.BoundaryPush(pos, 1.0f) * Type.speed * 2f;

            Velocity = Vector2.MoveTowards(Velocity, desired, Type.speed * 3f * dt);
            pos += Velocity * dt;
            pos = game.ClampToPond(pos, 0.25f);
            transform.position = new Vector3(pos.x, pos.y, 0f);

            // Visual facing and a little swim wiggle.
            if (Mathf.Abs(Velocity.x) > 0.05f)
                body.localScale = new Vector3(Mathf.Sign(Velocity.x) * Type.size, Type.size, 1f);
            wiggle += dt * (4f + Velocity.magnitude * 4f);
            body.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(wiggle) * 6f + Mathf.Clamp(Velocity.y * 8f, -20f, 20f) * Mathf.Sign(body.localScale.x));
        }

        Fisher FindBait(Vector2 pos)
        {
            Fisher bestF = null;
            float bestD = float.MaxValue;
            foreach (var f in game.fishers)
            {
                if (!f.BaitActive) continue;
                float r = 2.4f * f.BaitStrength;
                float d = Vector2.Distance(f.HookPos, pos);
                if (d < r && d < bestD) { bestD = d; bestF = f; }
            }
            return bestF;
        }

        void PickWanderTarget()
        {
            wanderTarget = game.RandomPointInBand(Type.minDepth01, Type.maxDepth01);
            retargetTimer = Random.Range(2f, 5f);
        }
    }
}
