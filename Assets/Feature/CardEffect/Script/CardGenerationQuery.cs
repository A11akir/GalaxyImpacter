using System;
using System.Collections.Generic;
using Feature.Card.Script;
using Feature.Hero;

namespace Feature.CardEffect.Script
{
    public enum ClassSource
    {
        FromCasterClass, Manual, BySpecialization
    }

    public enum CardTypeFilter
    {
        Any, SpellOnly, MinionOnly, AttackOnly, TargetedSpellOnly
    }

    public enum RaritySource
    {
        FromDeck, Manual, Any
    }
}
