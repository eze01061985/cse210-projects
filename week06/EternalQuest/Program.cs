// Extra feature: The player starts at level 1 and goes up a level every 500 points.
class Program
{
    static void Main(string[] args)
    {
        GoalManager manager = new GoalManager();
        manager.Start();
    }
}
