using UnityEngine;

namespace PenguinLife.Sledding
{
    public class SleddingHUD : MonoBehaviour
    {
        [SerializeField] private SleddingHealth health;
        [SerializeField] private RacerProgress racer;
        [SerializeField] private SleddingRaceManager race;

        [SerializeField] private TMPro.TMP_Text healthText;
        [SerializeField] private UnityEngine.UI.Slider progressBar;

        private void Start()
        {
            if (health == null || racer == null || race == null
                || healthText == null || progressBar == null)
            {
                Debug.LogError("Assign all SleddingHUD references.", gameObject);
                enabled = false;
            }
        }

        private void LateUpdate()
        {
            healthText.text = $"Health: {health.CurrentState}";

            float progress = Mathf.Clamp01(
                racer.DistanceTraveled / race.RaceDistance
            );

            progressBar.SetValueWithoutNotify(progress);
        }
    }
}