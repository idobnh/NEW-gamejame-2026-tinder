using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Jam.View
{
    public sealed class PauseMenuView : MonoBehaviour
    {
        [SerializeField] Button menu;
        [SerializeField] Button resume;
        [SerializeField] Button restart;
        [SerializeField] RectTransform content;

        void OnEnable()
        {
            menu.onClick.AddListener(ReturnToMenu);
            resume.onClick.AddListener(Resume);
            restart.onClick.AddListener(Restart);
        }

        void OnDisable()
        {
            menu.onClick.RemoveListener(ReturnToMenu);
            resume.onClick.RemoveListener(Resume);
            restart.onClick.RemoveListener(Restart);
        }

        void LateUpdate()
        {
            var area = ((RectTransform)transform).rect.size;
            content.anchorMin = content.anchorMax = new Vector2(0.5f, 0.22f);
            content.anchoredPosition = Vector2.zero;
            content.localScale = Vector3.one * Mathf.Min(0.55f, area.x * 0.38f / 1000f, area.y * 0.3f / 480f);
        }

        void Resume() => GameManager.Instance.State?.SetPaused(false);
        void Restart() => GameManager.Instance.Restart();

        void ReturnToMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
