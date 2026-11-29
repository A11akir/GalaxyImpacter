namespace Feature.PassiveEffect.Script
{
    public enum DurationType
    {
        Permanent,  
        UntilTurnEnd,  
        Turns,
        Temporary   // в слоте временных, но в конце хода не снимается — только вручную Remove
    }
}