using System;
using PenguinLife.Persistence;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PenguinLife
{
    // Both scenes supply the same artwork. Build once on first use, including while paused.
    [Serializable]
    public sealed class SettingsMenu
    {
        [SerializeField] private Sprite frame;
        [SerializeField] private Sprite buttonShape;
        [SerializeField] private TMP_FontAsset font;

        private static readonly Color Navy = new Color32(21, 50, 78, 255);
        private static readonly Color Blue = new Color32(12, 103, 165, 255);
        private static readonly Color Red = new Color32(173, 43, 62, 255);
        private static readonly Color Green = new Color32(21, 119, 90, 255);

        private GameObject overlay, options, confirmation, previousFocus;
        private readonly Button[] choices = new Button[3];
        private Button reset, back, cancel, confirm;
        private TMP_Text levels, message;
        private Action onClose;

        public bool IsOpen => overlay != null && overlay.activeSelf;

        public void Open(Action closed)
        {
            if (IsOpen) return;
            if (overlay == null) Build();
            previousFocus = EventSystem.current?.currentSelectedGameObject;
            onClose = closed;
            overlay.SetActive(true);
            ShowOptions();
        }

        public void Back()
        {
            if (!IsOpen) return;
            if (confirmation.activeSelf)
            {
                ShowOptions();
                if (reset.interactable) reset.Select();
                return;
            }
            Hide();
        }

        public void Hide()
        {
            if (!IsOpen) return;
            overlay.SetActive(false);
            onClose?.Invoke();
            onClose = null;
            EventSystem.current?.SetSelectedGameObject(previousFocus);
        }

        private void ShowOptions(string feedback = null)
        {
            confirmation.SetActive(false);
            options.SetActive(true);
            var wallet = FishSaveSystem.GetWallet();
            levels.text = $"Sled level {UpgradeRules.EffectiveLevel(wallet.SledLevel)}     Bait level {UpgradeRules.EffectiveLevel(wallet.BaitLevel)}";
            reset.interactable = wallet.SledLevel > 0 || wallet.BaitLevel > 0;
            message.text = feedback ?? (reset.interactable ? "Your fish and scores will stay." : "No upgrades to reset.");
            RefreshChoices();
            choices[(int)GameSettings.Current].Select();
        }

        private void RefreshChoices()
        {
            var selected = choices[(int)GameSettings.Current];
            foreach (var choice in choices)
            {
                bool active = choice == selected;
                choice.image.color = active ? Blue : Color.white;
                choice.GetComponentInChildren<TMP_Text>().color = active ? Color.white : Navy;
                Link(choice, back, reset.interactable ? reset : back);
            }
            Link(reset, selected, back);
            Link(back, reset.interactable ? reset : selected, selected);
        }

        private void AskReset()
        {
            options.SetActive(false);
            confirmation.SetActive(true);
            cancel.Select();
        }

        private void Reset()
        {
            FishSaveSystem.ResetUpgrades();
            ShowOptions("Upgrades reset. Your fish and scores are unchanged.");
        }

        private void Build()
        {
            overlay = new GameObject("Game Settings", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = overlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1000, 960);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var shade = Box(overlay.transform, "Backdrop", 0, 0, 0, 0);
            shade.anchorMin = Vector2.zero;
            shade.anchorMax = Vector2.one;
            shade.gameObject.AddComponent<Image>().color = new Color(0.02f, 0.09f, 0.17f, 0.66f);
            var panel = Box(shade, "Snow panel", 0, 0, 900, 816);
            panel.gameObject.AddComponent<Image>().sprite = frame;
            Label(panel, "OPTIONS", 330, 56, Color.white, 380);

            var page = Box(panel, "Options", 0, 0, 900, 816);
            options = page.gameObject;
            Label(page, "Difficulty", 176, 46, Navy);
            for (int i = 0; i < choices.Length; i++)
            {
                var value = (Difficulty)i;
                choices[i] = MakeButton(page, value.ToString(), (i - 1) * 222, 98, 204, Blue, () =>
                {
                    GameSettings.Current = value;
                    RefreshChoices();
                });
            }
            Label(page, "Applies to both minigames next round.", 28, 29, Navy);
            levels = Label(page, "", -48, 34, Navy);
            reset = MakeButton(page, "Reset upgrades", 0, -121, 400, Red, AskReset);
            message = Label(page, "", -192, 26, Navy);
            back = MakeButton(page, "Back", 0, -284, 252, Green, Back);

            var dialog = Box(panel, "Confirm reset", 0, 0, 900, 816);
            confirmation = dialog.gameObject;
            Label(dialog, "Reset both upgrades?", 140, 46, Navy);
            Label(dialog, "Sled and bait will return to level 0.", 55, 32, Navy);
            Label(dialog, "You keep your fish and scores. No fish are refunded.", 4, 28, Navy);
            Label(dialog, "This cannot be undone.", -57, 32, Navy);
            cancel = MakeButton(dialog, "Cancel", -160, -175, 280, Blue, Back);
            confirm = MakeButton(dialog, "Reset", 160, -175, 280, Red, Reset);
            Link(cancel, confirm, confirm);
            Link(confirm, cancel, cancel);
        }

        // Explicit navigation keeps keyboard selection inside the open dialog.
        private void Link(Button button, Button up, Button down)
        {
            int i = Array.IndexOf(choices, button);
            button.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = up, selectOnDown = down,
                selectOnLeft = i < 0 ? up : choices[(i + 2) % 3],
                selectOnRight = i < 0 ? down : choices[(i + 1) % 3]
            };
        }

        private static RectTransform Box(Transform parent, string name, float x, float y, float width, float height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, y);
            return rect;
        }

        private TMP_Text Label(Transform parent, string text, float y, float size, Color color, float width = 760)
        {
            var label = Box(parent, "Label", 0, y, width, Mathf.Max(72, size * 1.45f)).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.text = text;
            label.fontSize = size;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = color;
            label.raycastTarget = false;
            return label;
        }

        private Button MakeButton(Transform parent, string text, float x, float y, float width, Color color,
            UnityEngine.Events.UnityAction action)
        {
            var rect = Box(parent, text, x, y, width, 78);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = buttonShape;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 0.23f;
            image.color = color;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(0.87f, 0.93f, 1f);
            colors.selectedColor = new Color(0.77f, 0.87f, 1f);
            colors.pressedColor = new Color(0.64f, 0.78f, 0.9f);
            button.colors = colors;
            button.onClick.AddListener(action);
            Label(rect, text, 0, 34, Color.white, width - 16);
            return button;
        }
    }
}
