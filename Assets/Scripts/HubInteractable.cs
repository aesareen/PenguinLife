
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class HubInteractable : MonoBehaviour
{
    [Header("UI")]
    public GameObject interactionPanel;
    public TMP_Text interactionPrompt;
    public string buildingName = "Shop";

    [Header("Visuals")]
    public SpriteRenderer buildingSprite;
    public Color highlightColor = Color.yellow;

    private Color originalColor;
    private bool playerNearby = false;

    void Start()
    {
        if (buildingSprite == null)
            buildingSprite = GetComponent<SpriteRenderer>();

        if (buildingSprite != null)
            originalColor = buildingSprite.color;

        if (interactionPanel != null)
            interactionPanel.SetActive(false);
    }

    void Update()
    {
        if (!playerNearby || Keyboard.current == null)
            return;

        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            if (interactionPanel != null)
                interactionPanel.SetActive(
                    !interactionPanel.activeSelf
                );
        }

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            ClosePanel();
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        playerNearby = true;

        if (buildingSprite != null)
            buildingSprite.color = highlightColor;

        if (interactionPrompt != null)
        {
            interactionPrompt.text =
                "Press SPACE to open " + buildingName;

            interactionPrompt.gameObject.SetActive(true);
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        playerNearby = false;

        if (buildingSprite != null)
            buildingSprite.color = originalColor;

        if (interactionPrompt != null)
            interactionPrompt.gameObject.SetActive(false);

        ClosePanel();
    }

    public void ClosePanel()
    {
        if (interactionPanel != null)
            interactionPanel.SetActive(false);
    }
}
