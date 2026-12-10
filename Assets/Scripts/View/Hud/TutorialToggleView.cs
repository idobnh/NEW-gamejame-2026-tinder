using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Jam.View
{
    /// <summary>
    /// A button that turns the tutorial on and off (GameManager.TutorialEnabled). Turning it off
    /// mid-tutorial skips the rest; turning it on takes effect from the next run. On the Tutorial
    /// Toggle button in the PauseOverlay prefab.
    /// </summary>
    public sealed class TutorialToggleView : MonoBehaviour
    {
        [Tooltip("Falls back to GameManager.Instance when empty.")]
        [SerializeField] private GameManager manager;
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text label;
        [SerializeField] private string onText = "Tutorial: On";
        [SerializeField] private string offText = "Tutorial: Off";
        [SerializeField] private Image checkbox;
        [SerializeField] private Sprite checkedSprite;
        [SerializeField] private Sprite uncheckedSprite;

        private void OnEnable()
        {
            if (manager == null) manager = GameManager.Instance;
            if (button != null) button.onClick.AddListener(Toggle);
            Refresh();
        }

        private void OnDisable()
        {
            if (button != null) button.onClick.RemoveListener(Toggle);
        }

        private void Toggle()
        {
            if (manager == null) return;
            manager.TutorialEnabled = !manager.TutorialEnabled;
            Refresh();
        }

        private void Refresh()
        {
            if (label != null && manager != null) label.text = manager.TutorialEnabled ? onText : offText;
            if (checkbox != null && manager != null)
                checkbox.sprite = manager.TutorialEnabled ? checkedSprite : uncheckedSprite;
        }
    }
}
