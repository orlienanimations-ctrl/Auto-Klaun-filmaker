namespace PMW.Actors
{
    /// <summary>
    /// Animation used while performing an activity. Each value is a state "Act_&lt;Name&gt;" in the generated
    /// humanoid controller (parameter "Activity" = value). Clips are assigned in the Locomotion Clip Set.
    /// </summary>
    public enum ActivityAnim
    {
        None = 0,
        Sit = 1,
        Lie = 2,
        Eat = 3,
        Drink = 4,
        Talk = 5,
        Use = 6,
        Relax = 7,
        Wash = 8,
    }
}
