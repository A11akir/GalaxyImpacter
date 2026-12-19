namespace Feature.ShopGamePlay.Script.ShopWindow
{
    public class LevelUpCardShopPresenter
    {
        private readonly CardsShopContainerView _container;
        private readonly ShopCardOfferSystem _offers;
        private readonly LevelUpCardShopSystem _levelUp;

        public LevelUpCardShopPresenter(ShopGameplayView shopView, ShopCardOfferSystem offers,
            LevelUpCardShopSystem levelUp)
        {
            _container = shopView.LevelUpCards;
            _offers = offers;
            _levelUp = levelUp;

            foreach (var slot in _container.GetBuyViews())
                slot.OnCardClicked += HandleCardClicked;
        }

        public void RefreshCardOffers()
        {
            var cards = _offers.GenerateLevelUpOffers(_levelUp);
            _container.SetCards(cards);
            var slots = _container.GetBuyViews();
            for (int i = 0; i < cards.Count && i < slots.Count; i++)
                slots[i].SetLevel(_levelUp.GetLevel(cards[i]));
        }

        private void HandleCardClicked(CardStatsData card, CardBuyShopView slot)
        {
            if (!_levelUp.TryLevelUp(card))
            {
                slot.PlayCannotAffordAnimation();
                return;
            }

            slot.SetLevel(_levelUp.GetLevel(card));
            slot.PlayPurchaseAnimation();
        }
    }
}
