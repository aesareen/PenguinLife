using UnityEngine;

namespace PenguinLife.Sledding
{
    public enum PenguinHealthState // Our three states
    {
        Healthy,
        Hurt, // -35% speed
        Kaput
    }

    public class SleddingHealth : MonoBehaviour
    {
        [SerializeField]
        private PenguinHealthState currentState =
            PenguinHealthState.Healthy;

        public PenguinHealthState CurrentState => currentState;

        public void TakeDamage()
        {
            if (currentState == PenguinHealthState.Kaput)
                return;

            if (currentState == PenguinHealthState.Healthy)
                currentState = PenguinHealthState.Hurt;
            else
                currentState = PenguinHealthState.Kaput;

            Debug.Log($"Rico's health: {currentState}", gameObject);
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