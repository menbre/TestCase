using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class DragItemUI : MonoBehaviour
    {
        [SerializeField] private Canvas canvas;
        [SerializeField] private Image icon;
        [SerializeField] private TextMeshProUGUI countLabel;
        [SerializeField] private CanvasGroup canvasGroup;

        private bool active;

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

        public void Hide()
        {
            active = false;
            gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (!active) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform, Input.mousePosition, canvas.worldCamera, out var pos);
            ((RectTransform)transform).anchoredPosition = pos;
        }

        public void SetCount(int count)
        {
            countLabel.text = count > 1 ? count.ToString() : "";
        }
    }
}
