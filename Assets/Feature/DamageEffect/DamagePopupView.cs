namespace Feature.DamageEffect
{
    using DG.Tweening;
    using Feature.CombatSystem;
    using TMPro;
    using UnityEngine;
    using UnityEngine.UI;

    public class DamagePopupView : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _damageText;
        [SerializeField] private Image _damageIcon;
        [SerializeField] private Color _pureDamageColor = new Color(0.12f, 0.5f, 1f);
        [SerializeField] private Material _pureDamageMaterial;
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private float _lifetime = 1f;
        [SerializeField] private float _floatDistance = 60f;
        [SerializeField] private float _punchScale = 0.4f;

        private Vector3 _startPosition;
        private Color _defaultColor;
        private Material _defaultMaterial;
        private Sequence _sequence;

        private void Awake()
        {
            _startPosition = transform.localPosition;
            _defaultColor = _damageIcon.color;
            _defaultMaterial = _damageIcon.material;
        }

        public void ForceHide()
        {
            _sequence?.Kill();
            _canvasGroup.alpha = 0f;
        }

        public void Show(int amount, DamageType type)
        {
            _damageText.text = amount.ToString();
            bool pure = type == DamageType.Pure;
            _damageIcon.color = pure ? _pureDamageColor : _defaultColor;
            _damageIcon.material = pure && _pureDamageMaterial != null ? _pureDamageMaterial : _defaultMaterial;

            _sequence?.Kill();

            transform.localPosition = _startPosition;
            transform.localScale = Vector3.one;
            _canvasGroup.alpha = 1f;

            _sequence = DOTween.Sequence()
                .Append(transform.DOPunchScale(Vector3.one * _punchScale, 0.25f, 5, 0.6f))
                .Join(transform.DOLocalMoveY(_startPosition.y + _floatDistance, _lifetime).SetEase(Ease.OutCubic))
                .Insert(_lifetime * 0.5f, _canvasGroup.DOFade(0f, _lifetime * 0.5f));
        }

        private void OnDisable()
        {
            _sequence?.Kill();
        }
    }
}
