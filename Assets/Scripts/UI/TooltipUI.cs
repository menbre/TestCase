using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Простая панель тултипа: показывает заголовок, текст и иконку.
    /// Позиционируется около курсора с настраиваемым отступом и ограничением в пределах Canvas.
    /// </summary>
    public class TooltipUI : MonoBehaviour
    {
        [SerializeField] private Canvas canvas;
        [SerializeField] private RectTransform panel;
        [SerializeField] private TextMeshProUGUI header;
        [SerializeField] private TextMeshProUGUI body;
        [SerializeField] private Image icon;

        [Header("Behaviour")]
        [SerializeField] private Vector2 pointerOffset = new Vector2(16f, -16f); // отступ от курсора (настраивается)
        [SerializeField] private bool clampToCanvas = true;                      // зажимать в пределах канваса
        [SerializeField] private Vector2 canvasPadding = new Vector2(8f, 8f);    // отступы от краёв канваса

        /// <summary>Показать тултип с заданными данными и сразу спозиционировать.</summary>
        public void Show(string title, string description, Sprite sprite)
        {
            header.text = title;
            body.text = description;
            icon.sprite = sprite;
            icon.enabled = sprite != null;

            gameObject.SetActive(true);
            Position();
        }

        /// <summary>Спрятать тултип.</summary>
        public void Hide()
        {
            gameObject.SetActive(false);
        }

        /// <summary>Обновление позиции после всех UI-изменений текущего кадра.</summary>
        private void LateUpdate()
        {
            if (!gameObject.activeSelf) return;
            Position();
        }

        /// <summary>Рассчитать позицию тултипа относительно курсора и ограничить в пределах Canvas.</summary>
        private void Position()
        {
            var canvasRT = (RectTransform)canvas.transform;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRT,
                Input.mousePosition,
                canvas.worldCamera, // для Screen Space Overlay допускается null
                out var pos
            );

            var desired = pos + pointerOffset;

            if (clampToCanvas)
            {
                var size = panel.rect.size;
                var pivot = panel.pivot;

                float minX = canvasRT.rect.xMin + canvasPadding.x + size.x * pivot.x;
                float maxX = canvasRT.rect.xMax - canvasPadding.x - size.x * (1f - pivot.x);
                float minY = canvasRT.rect.yMin + canvasPadding.y + size.y * pivot.y;
                float maxY = canvasRT.rect.yMax - canvasPadding.y - size.y * (1f - pivot.y);

                desired.x = Mathf.Clamp(desired.x, minX, maxX);
                desired.y = Mathf.Clamp(desired.y, minY, maxY);
            }

            panel.anchoredPosition = desired;
        }
    }
}
