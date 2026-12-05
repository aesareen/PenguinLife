
using UnityEngine;
using TMPro;

public class ShopUI : MonoBehaviour
{
    [Header("UI References")]
    public TMP_Text fishBalanceText;
    public TMP_Text shopStatusText;

    void OnEnable()
    {
        if (shopStatusText != null)
            shopStatusText.text = "Select an upgrade";

        UpdateUI();
    }

    public void BuySledUpgrade()
    {
        if (GameManager.Instance == null)
            return;

        bool purchased =
            GameManager.Instance.BuySledUpgrade();

        if (purchased)
        {
            shopStatusText.text =
                "Sled upgraded to Level " +
                GameManager.Instance.sledSpeedLevel;
        }
        else
        {
            shopStatusText.text = "Not enough fish!";
        }

        UpdateUI();
    }

    public void BuyFishingUpgrade()
    {
        if (GameManager.Instance == null)
            return;

        bool purchased =
            GameManager.Instance.BuyFishingUpgrade();

        if (purchased)
        {
            shopStatusText.text =
                "Fishing bait upgraded to Level " +
                GameManager.Instance.fishingBaitLevel;
        }
        else
        {
            shopStatusText.text = "Not enough fish!";
        }

        UpdateUI();
    }

    public void UpdateUI()
    {
        if (GameManager.Instance == null)
            return;

        if (fishBalanceText != null)
        {
            fishBalanceText.text =
                "Fish: " + GameManager.Instance.Fish;
        }
    }
}
