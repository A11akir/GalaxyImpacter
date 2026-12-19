namespace Feature.Card.Script
{
    public readonly struct CardUpgradeResult
    {
        public readonly CardUpgradeType Parameter;
        public readonly int Value;
        // -1 targets the card itself. Otherwise this is the slot in the minion's SpellsList.
        public readonly int SpellIndex;

        public CardUpgradeResult(CardUpgradeType parameter, int value, int spellIndex)
        {
            Parameter = parameter;
            Value = value;
            SpellIndex = spellIndex;
        }
    }
}
