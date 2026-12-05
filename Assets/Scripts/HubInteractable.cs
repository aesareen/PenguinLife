using UnityEngine;
using UnityEngine.InputSystem;

public class HubInteractable : MonoBehaviour
{
    [Header("UI")]
    public GameObject interactionPanel;
    public GameObject interactionIcon;
    public string buildingName = "Shop";
    [SerializeField] private GameObject sleddingInstructionsPanel;

    [Header("Visuals")]
    public SpriteRenderer buildingSprite;
    public bool disableHighlight;
    public Color highlightColor = Color.yellow;

    private Color originalColor;
    private bool playerNearby = false;

    void Start()
    {
        if (buildingSprite == null)
            buildingSprite = GetComponent<SpriteRenderer>();

        if (!disableHighlight && buildingSprite != null)
            originalColor = buildingSprite.color;

        if (interactionPanel != null)
            interactionPanel.SetActive(false);

        if (sleddingInstructionsPanel != null)
            sleddingInstructionsPanel.SetActive(false);

        if (interactionIcon != null)
            interactionIcon.SetActive(false);
    }

    void Update()
    {
        UpdateInteractionIcon();

        if (!playerNearby || Keyboard.current == null)
            return;

        // Close the interaction panel with Escape
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            ClosePanel();
            return;
        }

        // Prevent interaction while the game is paused
        if (Time.timeScale == 0f)
            return;

        // Open or close the panel using E
        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (IsPanelOpen)
                ClosePanel();
            else if (interactionPanel != null)
                interactionPanel.SetActive(true);

            UpdateInteractionIcon();
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        playerNearby = true;

        if (!disableHighlight && buildingSprite != null)
            buildingSprite.color = highlightColor;

        UpdateInteractionIcon();
        
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        playerNearby = false;

        if (!disableHighlight && buildingSprite != null)
            buildingSprite.color = originalColor;

        ClosePanel();
        UpdateInteractionIcon();
    }

    private void UpdateInteractionIcon()
    {
        if (interactionIcon == null)
            return;

        bool showIcon = playerNearby &&
                        !IsPanelOpen &&
                        Time.timeScale > 0f;

        if (interactionIcon.activeSelf != showIcon)
            interactionIcon.SetActive(showIcon);
    }

    private bool IsPanelOpen =>
        (interactionPanel != null && interactionPanel.activeSelf) ||
        (sleddingInstructionsPanel != null && sleddingInstructionsPanel.activeSelf);

    public void ClosePanel()
    {
        if (interactionPanel != null)
            interactionPanel.SetActive(false);

        if (sleddingInstructionsPanel != null)
            sleddingInstructionsPanel.SetActive(false);

        UpdateInteractionIcon();
    }

    public void ShowSleddingInstructions()
    {
        if (sleddingInstructionsPanel == null)
            return;

        interactionPanel.SetActive(false);
        sleddingInstructionsPanel.SetActive(true);
    }

    public void BackToEvents()
    {
        sleddingInstructionsPanel.SetActive(false);
        interactionPanel.SetActive(true);
    }

    public void PlaySledding()
    {
        if (GameManager.Instance == null)
        {
            Debug.LogError("No GameManager exists in the scene.", this);
            return;
        }

        Time.timeScale = 1f;
        GameManager.Instance.LoadSledRacing();
    }

    public void PlayIceFishing()
    {
        if (GameManager.Instance == null)
        {
            Debug.LogError("No GameManager exists in the scene.", this);
            return;
        }

        Time.timeScale = 1f;
        GameManager.Instance.LoadIceFishing();
    }


}
