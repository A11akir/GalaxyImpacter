using DG.Tweening;
using TMPro;
using Feature.Card.Script;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Feature.ShopGamePlay.Script.ShopWindow
{
    public class CardBuyShopView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        [SerializeField] private HandCardView _handCardView;
        [SerializeField] private TextMeshProUGUI _priceText;

        public void SetLevel(int level) => _handCardView.SetCardName(_cardData, level);

        [SerializeField] private GameObject _descriptionWindow;
        [SerializeField] private Transform _containerForDescription;
        private Transform _nativeContainerForDescription;

        private CardStatsData _cardData;
        private Tween _animation;
        private Transform _card;
        private Vector3 _restScale;
        private Quaternion _restRotation;
        private Vector3 _restPosition;
        public System.Action<CardStatsData, CardBuyShopView> OnCardClicked;


        private void Awake()
        {
            if (_descriptionWindow != null)
            {
                _nativeContainerForDescription = _descriptionWindow.transform.parent;
                _descriptionWindow.SetActive(false);
            }
        }

        public void SetView(CardStatsData cardData)
        {
            StopAnimation();
            _cardData = cardData;
            _handCardView.SetDataView(cardData);
            _priceText.text = cardData.Cost.ToString();
        
            if (_descriptionWindow && _nativeContainerForDescription)
            {
                _descriptionWindow.transform.SetParent(_nativeContainerForDescription);
                _descriptionWindow.SetActive(false);
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_descriptionWindow == null || _containerForDescription == null) return;

            _descriptionWindow.SetActive(true);
            _containerForDescription.position = transform.position;
            _descriptionWindow.transform.SetParent(_containerForDescription);
            AdjustPositionIfOutOfBounds();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_descriptionWindow == null || _nativeContainerForDescription == null) return;

            _descriptionWindow.transform.SetParent(_nativeContainerForDescription);
            _descriptionWindow.SetActive(false);
        }

        public void OnPointerClick(PointerEventData eventData) =>
            OnCardClicked?.Invoke(_cardData, this);


        private void OnDisable()
        {
            StopAnimation();
            if (_descriptionWindow != null && _nativeContainerForDescription != null)
            {
                _descriptionWindow.transform.SetParent(_nativeContainerForDescription);
                _descriptionWindow.SetActive(false);
            }
        }

        public void PlayPurchaseAnimation()
        {
            var card = BeginAnimation();
            var sequence = DOTween.Sequence();
            sequence.Append(card.DOScale(_restScale * 1.2f, 0.15f));
            sequence.Append(card.DOScale(_restScale * 0.9f, 0.1f));
            sequence.Append(card.DOScale(_restScale, 0.1f));
            var tilt = _restRotation * Quaternion.Euler(0, 0, 10f);
            sequence.Join(card.DOLocalRotateQuaternion(tilt, 0.2f).SetLoops(2, LoopType.Yoyo));
            _animation = sequence.SetAutoKill(true).OnComplete(RestoreCard).Play();
        }

        public void PlayCannotAffordAnimation()
        {
            var card = BeginAnimation();
            _animation = card.DOShakePosition(0.3f, strength: 10f, vibrato: 20)
                .SetAutoKill(true).OnComplete(RestoreCard).Play();
        }

        private Transform BeginAnimation()
        {
            if (!_card)
            {
                _card = _handCardView.transform;
                _restScale = _card.localScale;
                _restRotation = _card.localRotation;
                _restPosition = _card.localPosition;
            }

            StopAnimation();
            return _card;
        }

        private void StopAnimation()
        {
            if (_animation == null) return;
            _animation.Kill();
            RestoreCard();
        }

        private void RestoreCard()
        {
            _animation = null;
            if (!_card) return;

            _card.localScale = _restScale;
            _card.localRotation = _restRotation;
            _card.localPosition = _restPosition;
        }

        private void AdjustPositionIfOutOfBounds()
        {
            RectTransform rectTransform = _descriptionWindow.GetComponent<RectTransform>();
            Canvas canvas = GetComponentInParent<Canvas>();
            RectTransform canvasRect = canvas.GetComponent<RectTransform>();

            rectTransform.anchoredPosition = new Vector2(-225f, rectTransform.anchoredPosition.y);
            Canvas.ForceUpdateCanvases();

            Vector3[] windowCorners = new Vector3[4];
            rectTransform.GetWorldCorners(windowCorners);

            Vector3[] canvasCorners = new Vector3[4];
            canvasRect.GetWorldCorners(canvasCorners);

            bool outOfBoundsLeft = windowCorners[0].x < canvasCorners[0].x;
            bool outOfBoundsRight = windowCorners[2].x > canvasCorners[2].x;

            if (outOfBoundsLeft)
                rectTransform.anchoredPosition = new Vector2(225f, rectTransform.anchoredPosition.y);
            else if (outOfBoundsRight)
                rectTransform.anchoredPosition = new Vector2(-225f, rectTransform.anchoredPosition.y);
        }
    }
}
