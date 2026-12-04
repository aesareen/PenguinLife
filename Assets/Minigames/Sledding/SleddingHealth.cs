using UnityEngine;

namespace PenguinLife.Sledding
{
    public enum PenguinHealthState // Our three states
    {
        Healthy,
        Hurt, // Speed penalty is configured on RacerProgress.
        Kaput
    }

    public class SleddingHealth : MonoBehaviour
    {
        [SerializeField]
        private PenguinHealthState currentState =
            PenguinHealthState.Healthy;

        public event System.Action Damaged;

        public PenguinHealthState CurrentState => currentState;

        public void TakeDamage(bool endsRace = false)
        {
            if (currentState == PenguinHealthState.Kaput)
                return;

            if (endsRace || currentState == PenguinHealthState.Hurt)
                currentState = PenguinHealthState.Kaput;
            else
                currentState = PenguinHealthState.Hurt;

            GetComponent<SleddingAppetite>()?.ResetFullness();
            Debug.Log($"{name}'s health: {currentState}", gameObject);
            Damaged?.Invoke();
        }

        public bool TryHeal()
        {
            if (currentState != PenguinHealthState.Hurt)
                return false;

            currentState = PenguinHealthState.Healthy;

            Debug.Log("Rico ate a fish: Healthy!", gameObject);

            return true;
        }
    }
}
