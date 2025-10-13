using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Простейшая иконка, следующая за курсором во время drag&drop. Не участвует в логике.
    /// </summary>
    public class DragItemUI : MonoBehaviour
    {
        [SerializeField] private Canvas canvas;
        [SerializeField] private Image icon;
        [SerializeField] private TextMeshProUGUI countLabel;
        [SerializeField] private CanvasGroup canvasGroup;

        private bool active;

        /// <summary>Показать иконку перетаскиваемого предмета с числом.</summary>
        public void Show(Sprite sprite, int count)
        {
            icon.sprite = sprite;
            icon.enabled = sprite != null;
            countLabel.text = count > 1 ? count.ToString() : "";
            active = true;
            gameObject.SetActive(true);
            canvasGroup.alpha = 0.9f;
            canvasGroup.blocksRaycasts = false;
        }

        /// <summary>Спрятать иконку.</summary>
        public void Hide()
        {
            active = false;
            gameObject.SetActive(false);
        }

        /// <summary>Следовать за курсором в координатах Canvas.</summary>
        private void LateUpdate()
        {
            if (!active) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform, Input.mousePosition, canvas.worldCamera, out var pos);
            ((RectTransform)transform).anchoredPosition = pos;
        }

        /// <summary>Обновить отображаемое количество.</summary>
        public void SetCount(int count)
        {
            countLabel.text = count > 1 ? count.ToString() : "";
        }
    }
}