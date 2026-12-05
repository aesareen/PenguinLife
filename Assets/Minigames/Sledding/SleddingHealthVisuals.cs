using UnityEngine;

namespace PenguinLife.Sledding
{
    [RequireComponent(typeof(SleddingHealth))]
    public class SleddingHealthVisuals : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer visualRenderer;

        [SerializeField] private Color healthyColor = Color.white;
        [SerializeField] private Color hurtColor =
            new Color(1f, 0.65f, 0.65f, 1f);
        [SerializeField] private Color kaputColor =
            new Color(0.55f, 0.55f, 0.55f, 1f);

        [SerializeField] private Color damageFlashColor = Color.red;
        [Min(0f)]
        [SerializeField] private float flashDuration = 0.2f;

        private SleddingHealth health;
        private float flashRemaining;

        private void Awake()
        {
            health = GetComponent<SleddingHealth>();

            if (visualRenderer == null)
            {
                Debug.LogError(
                    "Assign Visual's Sprite Renderer.",
                    gameObject
                );

                enabled = false;
            }
        }

        private void OnEnable()
        {
            health.Damaged += StartDamageFlash;
        }

        private void OnDisable()
        {
            health.Damaged -= StartDamageFlash;
            flashRemaining = 0f;

            if (visualRenderer != null)
                visualRenderer.color = GetStateColor();
        }

        private void StartDamageFlash()
        {
            flashRemaining = flashDuration;
        }

        private void LateUpdate()
        {
            if (flashRemaining > 0f)
            {
                visualRenderer.color = damageFlashColor;
                flashRemaining -= Time.deltaTime;
            }
            else
            {
                visualRenderer.color = GetStateColor();
            }
        }

        private Color GetStateColor()
        {
            switch (health.CurrentState)
            {
                case PenguinHealthState.Hurt:
                    return hurtColor;

                case PenguinHealthState.Kaput:
                    return kaputColor;

                default:
                    return healthyColor;
            }
        }
    }
}