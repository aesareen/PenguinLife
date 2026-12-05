using UnityEngine;

namespace PenguinLife.Sledding
{
    [RequireComponent(typeof(SleddingHealth))]
    public class SleddingAppetite : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        [Min(1)] [SerializeField] private int maxExtraFish = 3;
        [Min(0f)] [SerializeField] private float widthPerFish = 0.1f;
        [Range(0f, 0.3f)] [SerializeField] private float slowdownPerFish = 0.05f;

        [SerializeField] private int extraFish;
        private Vector3 restingScale;
        private SleddingHealth health;

        public int ExtraFish => extraFish;
        public float SpeedMultiplier => Mathf.Max(0.1f, 1f - extraFish * slowdownPerFish);

        private void Awake()
        {
            health = GetComponent<SleddingHealth>();
            if (visual == null)
                visual = transform.Find("Visual");

            if (visual != null)
                restingScale = visual.localScale;
        }

        public void EatExtraFish()
        {
            if (health.CurrentState != PenguinHealthState.Healthy)
                return;

            extraFish = Mathf.Min(extraFish + 1, maxExtraFish);
            ApplyVisual();
            Debug.Log($"{name} is full: {extraFish} extra fish!", gameObject);
        }

        public void ResetFullness()
        {
            extraFish = 0;
            ApplyVisual();
        }

        private void ApplyVisual()
        {
            if (visual == null)
                return;

            visual.localScale = new Vector3(
                restingScale.x * (1f + extraFish * widthPerFish),
                restingScale.y,
                restingScale.z
            );
        }
    }
}
