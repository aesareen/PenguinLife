using UnityEngine;

// Track what type of an item something is (obstacle or fish)

namespace PenguinLife.Sledding
{
    public enum TrackItemType
    {
        Obstacle,
        Fish,
        IceBoost
    }

    public class TrackItem : MonoBehaviour
    {
        [SerializeField] private TrackItemType itemType;

        [SerializeField] private bool canJumpOver = true;
        [SerializeField] private float clearanceHeight = 0.35f;

        [SerializeField] private bool endsRaceOnHit;

        public bool EndsRaceOnHit => endsRaceOnHit;

        public TrackItemType ItemType => itemType;
        public bool CanJumpOver => canJumpOver;
        public float ClearanceHeight => clearanceHeight;
    }
}