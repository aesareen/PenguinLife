using PenguinLife.Persistence;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShopUI : MonoBehaviour
{
    [System.Serializable]
    public class UpgradeCard
    {
        public Button button;
        public TMP_Text price;
        public TMP_Text level;
        public Image[] dots;
    }

    public RectTransform panel;
    public TMP_Text fishBalanceText;
    public TMP_Text shopStatusText;
    public UpgradeCard sled, bait;
    public Sprite emptyDot, filledDot, buySprite, maxSprite;

    void OnEnable()
    {
        FitPanel();
        FishSaveSystem.WalletChanged += ShowWallet;
        UpdateUI();
    }

    void OnDisable() => FishSaveSystem.WalletChanged -= ShowWallet;

    void OnRectTransformDimensionsChange() => FitPanel();

    private void FitPanel()
    {
        if (panel == null) return;
        var area = ((RectTransform)transform).rect;
        float scale = Mathf.Min(1f, area.width * 0.96f / panel.rect.width,
            area.height * 0.96f / panel.rect.height);
        panel.localScale = Vector3.one * scale;
    }

    public void BuySledUpgrade() => Buy(true);
    public void BuyFishingUpgrade() => Buy(false);

    private void Buy(bool isSled)
    {
        var manager = GameManager.Instance;
        if (manager == null || Time.timeScale == 0f) return;
        bool bought = isSled ? manager.BuySledUpgrade() : manager.BuyFishingUpgrade();
        if (!bought) { UpdateUI(); return; }

        int level = isSled ? manager.sledSpeedLevel : manager.fishingBaitLevel;
        string item = isSled ? "Sled" : "Bait";
        string next = shopStatusText.text;
        shopStatusText.text = $"{item} upgraded to level {level}!\n{next}";
    }

    public void UpdateUI() => ShowWallet(FishSaveSystem.GetWallet());

    private void ShowWallet(FishWallet wallet)
    {
        fishBalanceText.text = wallet.Balance.ToString("N0");
        int sledCost = GameManager.SledUpgradeCost;
        int baitCost = GameManager.FishingUpgradeCost;
        ShowCard(sled, wallet.SledLevel, sledCost, wallet.Balance);
        ShowCard(bait, wallet.BaitLevel, baitCost, wallet.Balance);

        int nextCost = Mathf.Min(wallet.SledLevel < UpgradeRules.MaxLevel ? sledCost : int.MaxValue,
            wallet.BaitLevel < UpgradeRules.MaxLevel ? baitCost : int.MaxValue);
        if (nextCost == int.MaxValue)
            shopStatusText.text = "Both upgrades are at max level!";
        else if (wallet.Balance < nextCost)
            shopStatusText.text = $"Earn {nextCost - wallet.Balance} more fish to upgrade.";
        else
            shopStatusText.text = "Choose an upgrade.";
    }

    private void ShowCard(UpgradeCard card, int savedLevel, int cost, int balance)
    {
        int level = UpgradeRules.EffectiveLevel(savedLevel);
        bool max = level >= UpgradeRules.MaxLevel;
        card.level.text = $"LV. {level}";
        for (int i = 0; i < card.dots.Length; i++)
            card.dots[i].sprite = i < level ? filledDot : emptyDot;

        card.button.image.sprite = max ? maxSprite : buySprite;
        card.price.text = $"{cost}  BUY";
        card.price.gameObject.SetActive(!max);
        var colors = card.button.colors;
        colors.disabledColor = max ? Color.white : new Color(0.72f, 0.76f, 0.81f, 1f);
        colors.fadeDuration = 0f;
        card.button.colors = colors;
        card.button.interactable = !max && balance >= cost;
    }
}
