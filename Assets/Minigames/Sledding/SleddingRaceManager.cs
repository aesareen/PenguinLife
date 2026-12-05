using System.Collections.Generic;
using UnityEngine;
using PenguinLife.Persistence;

namespace PenguinLife.Sledding
{
    public class SleddingRaceManager : MonoBehaviour
    {
        [SerializeField] private RacerProgress player;
        [SerializeField] private RacerProgress[] racers;
        [SerializeField] private TrackSpawner spawner;
        public float RaceDistance => raceDistance;

        [Min(1f)]
        [SerializeField] private float raceDistance = 60f;

        private float raceTime;
        private bool playerRunEnded;
        private readonly string rewardRoundId = System.Guid.NewGuid().ToString("N");

        private readonly List<RacerProgress> finishOrder =
            new List<RacerProgress>();

        public bool IsRacing => !playerRunEnded;

        // Scrolling follows the player, not every racer's speed.
        public float CurrentSpeed =>
            IsRacing ? player.CurrentSpeed : 0f;

        public float PlayerDistance => player.DistanceTraveled;

        public IReadOnlyList<RacerProgress> FinishOrder => finishOrder;

        private void Start()
        {
            player.ApplySledUpgrade(FishSaveSystem.GetWallet().SledLevel);
            var difficulty = GameSettings.Current;
            foreach (var racer in racers)
                if (racer != player)
                    racer.SetOpponentDifficulty(difficulty);
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            raceTime += deltaTime;

            foreach (RacerProgress racer in racers)
            {
                if (racer.HasEnded)
                    continue;

                racer.Advance(deltaTime, raceTime, raceDistance);

                if (racer.HasEnded)
                    RecordResult(racer);
            }

            if (!playerRunEnded && player.HasEnded)
            {
                int placement = player.Finished ? GetPlacement(player) : 0;
                int earnedFish = SleddingFishRewards.ForPlacement(placement);
                FishSaveSystem.RecordReward(rewardRoundId, "Sledding", earnedFish, placement,
                    player.Finished ? "finished" : "wiped_out");
                playerRunEnded = true;
                spawner.enabled = false;
            }
        }

        private void RecordResult(RacerProgress racer)
        {
            if (racer.Finished)
            {
                finishOrder.Add(racer);

                finishOrder.Sort(
                    (a, b) => a.FinishTime.CompareTo(b.FinishTime)
                );

                Debug.Log(
                    $"{racer.name} finished in {racer.FinishTime:F2} seconds!",
                    racer
                );
            }
            else
            {
                Debug.Log($"{racer.name} wiped out!", racer);
            }

            CollisionDetector collisions =
                racer.GetComponent<CollisionDetector>();

            SleddingPlayerController controls =
                racer.GetComponent<SleddingPlayerController>();

            SleddingJump jump = racer.GetComponent<SleddingJump>();

            if (collisions != null)
                collisions.enabled = false;

            if (controls != null)
                controls.enabled = false;

            if (jump != null)
                jump.enabled = false;
        }

        public int GetPlacement(RacerProgress racer)
        {
            return finishOrder.IndexOf(racer) + 1;
        }
    }
}