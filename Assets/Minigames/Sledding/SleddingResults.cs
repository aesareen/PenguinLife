using UnityEngine;
using UnityEngine.SceneManagement;

namespace PenguinLife.Sledding
{
    public class SleddingResults : MonoBehaviour
    {
        [SerializeField] private RacerProgress player;
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private TMPro.TMP_Text resultTitle;
        [SerializeField] private TMPro.TMP_Text resultDetails;
        [SerializeField] private UnityEngine.UI.Button restartButton;

        [SerializeField] private SleddingRaceManager race;

        private bool shown;

        private void Start()
        {
            if (player == null || resultPanel == null
                || resultTitle == null || resultDetails == null
                || restartButton == null)
            {
                Debug.LogError("Assign all SleddingResults references.");
                enabled = false;
                return;
            }

            resultPanel.SetActive(false);
            restartButton.onClick.AddListener(RestartRace);
        }

        private void LateUpdate()
        {
            if (shown || !player.HasEnded)
                return;

            shown = true;

            if (player.Finished)
            {
                int place = race != null ? race.GetPlacement(player) : 0;
                resultTitle.text = place > 0 ? $"Rico placed #{place}" : "Race finished!";
                resultDetails.text =
                    $"Finish time: {player.FinishTime:F2} seconds";
            }
            else
            {
                resultTitle.text = "Rico wiped out!";
                resultDetails.text = "Give it another go!";
            }

            resultPanel.SetActive(true);
        }

        private void RestartRace()
        {
            SceneManager.LoadScene(
                SceneManager.GetActiveScene().path
            );
        }

        public void ReturnToHub()
        {
            Time.timeScale = 1f;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.LoadHub();
            }
            else
            {
                SceneManager.LoadScene("Hub");
            }
        }


        private void OnDestroy()
        {
            if (restartButton != null)
                restartButton.onClick.RemoveListener(RestartRace);
        }
    }
}