using Feature.ShopGamePlay.Script.Currency;

namespace Feature.ShopGamePlay.Script.ShopWindow
{
    public class BuyCardShopPresenter
    {
        private readonly CardsShopContainerView _containerView;
        private readonly ShopCardOfferSystem _cardOfferSystem;
        private readonly BuyCardShopSystem _buyCardSystem;
        private readonly CurrencyManagerSystem _currency;

        public BuyCardShopPresenter(
            ShopGameplayView shopView,
            ShopCardOfferSystem cardOfferSystem,
            BuyCardShopSystem buyCardSystem,
            CurrencyManagerSystem currency)
        {
            _containerView = shopView.BuyCards;
            _cardOfferSystem = cardOfferSystem;
            _buyCardSystem = buyCardSystem;
            _currency = currency;

            foreach (var buyView in _containerView.GetBuyViews())
                buyView.OnCardClicked += HandleCardClicked;
        }

        public void RefreshCardOffers()
        {
            var offers = _cardOfferSystem.GenerateCardOffers();
            _containerView.SetCards(offers);
        }

        private void HandleCardClicked(CardStatsData card, CardBuyShopView clickedView)
        {
            if (!_currency.TrySpend(card.Cost))
            {
                clickedView.PlayCannotAffordAnimation();
                return;
            }

            _buyCardSystem.BuyCard(card);
            clickedView.PlayPurchaseAnimation();
        }
    }
}
