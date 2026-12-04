using UnityEngine;

namespace PenguinLife.Sledding
{
    [RequireComponent(typeof(ParticleSystem))]
    public class SleddingSnowSpray : MonoBehaviour
    {
        private ParticleSystem spray;
        private RacerProgress racer;
        private SleddingJump jump;

        private void Awake()
        {
            spray = GetComponent<ParticleSystem>();
            racer = GetComponentInParent<RacerProgress>();
            jump = GetComponentInParent<SleddingJump>();
        }

        private void LateUpdate()
        {
            bool moving = racer != null && racer.CurrentSpeed > 0f;
            bool grounded = jump == null || jump.CurrentHeight <= 0f;

            // Stop spawning new particles while letting existing ones fade out.
            var emission = spray.emission;
            emission.enabled = moving && grounded;
        }
    }
}
