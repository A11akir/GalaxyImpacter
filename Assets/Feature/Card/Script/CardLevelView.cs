using TMPro;
using UnityEngine;

namespace Feature.Card.Script
{
    internal sealed class CardLevelView
    {
        private readonly TextMeshProUGUI _name;
        private readonly float _originalSize;
        private TextMeshProUGUI _number;

        public CardLevelView(TextMeshProUGUI name)
        {
            _name = name;
            _originalSize = name.fontSize;
        }

        public void SetName(string cardName, int level)
        {
            if (level <= 0)
            {
                _name.fontSize = _originalSize;
                _name.text = cardName;
                if (_number) _number.gameObject.SetActive(false);
                return;
            }

            if (!_number) CreateNumber();
            _number.text = level.ToString();
            _number.gameObject.SetActive(true);
            // LevelFrame has zero advance. Reserve 2.4 em on both sides of the centered name.
            _name.fontSize = Mathf.Min(_originalSize, 12f);
            string text = $"{cardName} <sprite=0>";
            float width = _name.rectTransform.rect.width;
            float needed = _name.GetPreferredValues(text, Mathf.Infinity, Mathf.Infinity).x + 4.8f * _name.fontSize;
            if (width > 0 && needed > width)
                _name.fontSize *= width / needed;

            _name.text = text;
        }

        private void CreateNumber()
        {
            // A sibling after TextName renders above TMP's sprite submesh.
            var label = new GameObject("LevelNumber", typeof(RectTransform));
            label.layer = _name.gameObject.layer;
            label.transform.SetParent(_name.transform.parent, false);
            _number = label.AddComponent<TextMeshProUGUI>();
            _number.font = _name.font;
            _number.fontSharedMaterial = _name.fontSharedMaterial;
            _number.alignment = TextAlignmentOptions.Center;
            _number.raycastTarget = false;
            _number.enableWordWrapping = false;
            _number.rectTransform.sizeDelta = new Vector2(20, 20);
            _number.enableAutoSizing = true;
            _number.fontSizeMin = 4;
            _number.fontSizeMax = 15;
            _name.OnPreRenderText += PositionNumber;
        }

        private void PositionNumber(TMP_TextInfo info)
        {
            if (info.characterCount == 0 || !_number || !_number.gameObject.activeSelf) return;
            var frame = info.characterInfo[info.characterCount - 1];
            if (frame.elementType != TMP_TextElementType.Sprite) return;

            var center = (frame.bottomLeft + frame.topRight) * 0.5f;
            _number.transform.position = _name.transform.TransformPoint(center);
            _number.transform.localScale = Vector3.one * ((frame.topRight.y - frame.bottomLeft.y) / 28f);
        }
    }
}
