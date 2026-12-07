class GoalManager
{
    private const int PointsPerLevel = 500;
    private List<Goal> _goals;
    private long _score;

    public GoalManager()
    {
        _goals = new List<Goal>();
        _score = 0;
    }

    public void Start()
    {
        while (true)
        {
            DisplayPlayerInfo();
            Console.WriteLine("Menu Options:");
            Console.WriteLine("  1. Create New Goal");
            Console.WriteLine("  2. List Goals");
            Console.WriteLine("  3. Save Goals");
            Console.WriteLine("  4. Load Goals");
            Console.WriteLine("  5. Record Event");
            Console.WriteLine("  6. Quit");
            Console.Write("Select a choice from the menu: ");

            switch (Console.ReadLine())
            {
                case "1":
                    CreateGoal();
                    break;
                case "2":
                    ListGoalDetails();
                    break;
                case "3":
                    SaveGoals();
                    break;
                case "4":
                    LoadGoals();
                    break;
                case "5":
                    RecordEvent();
                    break;
                case "6":
                case null:
                    return;
                default:
                    Console.WriteLine("Please choose a number from 1 to 6.");
                    break;
            }

            Console.WriteLine();
        }
    }

    public void DisplayPlayerInfo()
    {
        Console.WriteLine($"You have {_score} points.");
        Console.WriteLine($"Level: {GetLevel()}");
        Console.WriteLine();
    }

    public void ListGoalNames()
    {
        for (int i = 0; i < _goals.Count; i++)
        {
            Console.WriteLine($"{i + 1}. {_goals[i].GetShortName()}");
        }
    }

    public void ListGoalDetails()
    {
        if (_goals.Count == 0)
        {
            Console.WriteLine("You do not have any goals yet.");
            return;
        }

        Console.WriteLine("The goals are:");
        for (int i = 0; i < _goals.Count; i++)
        {
            Console.WriteLine($"{i + 1}. {_goals[i].GetDetailsString()}");
        }
    }

    public void CreateGoal()
    {
        Console.WriteLine("The types of goals are:");
        Console.WriteLine("  1. Simple Goal");
        Console.WriteLine("  2. Eternal Goal");
        Console.WriteLine("  3. Checklist Goal");
        Console.Write("Which type of goal would you like to create? ");
        string type = Console.ReadLine();
        if (type != "1" && type != "2" && type != "3")
        {
            Console.WriteLine("Please choose a goal type from 1 to 3.");
            return;
        }

        string name = ReadGoalText("What is the name of your goal? ");
        string description = ReadGoalText("What is a short description of it? ");
        int? points = ReadNumber("How many points is it worth? ", 1, int.MaxValue);
        if (name == null || description == null || points == null)
        {
            return;
        }

        if (type == "1")
        {
            _goals.Add(new SimpleGoal(name, description, points.Value));
        }
        else if (type == "2")
        {
            _goals.Add(new EternalGoal(name, description, points.Value));
        }
        else
        {
            int? target = ReadNumber("How many times do you need to complete it? ", 1, int.MaxValue);
            int? bonus = ReadNumber("What is the bonus for completing it? ", 0, int.MaxValue);
            if (target == null || bonus == null)
            {
                return;
            }

            _goals.Add(new ChecklistGoal(name, description, points.Value, target.Value, bonus.Value));
        }
    }

    public void RecordEvent()
    {
        if (_goals.Count == 0)
        {
            Console.WriteLine("Create a goal first.");
            return;
        }

        Console.WriteLine("The goals are:");
        ListGoalNames();
        int? number = ReadNumber("Which goal did you complete? ", 1, _goals.Count);
        if (number == null)
        {
            return;
        }

        Goal goal = _goals[number.Value - 1];
        if (goal.IsComplete())
        {
            Console.WriteLine("You already completed that goal.");
            return;
        }

        long previousLevel = GetLevel();
        long earned = goal.RecordEvent();
        _score += earned;
        Console.WriteLine($"You earned {earned} points!");
        if (GetLevel() > previousLevel)
        {
            Console.WriteLine($"Level up! You reached level {GetLevel()}.");
        }
    }

    public void SaveGoals()
    {
        Console.Write("What is the filename for the goal file? ");
        string filename = Console.ReadLine()?.Trim();
        if (string.IsNullOrEmpty(filename))
        {
            return;
        }

        List<string> lines = new List<string> { _score.ToString() };
        foreach (Goal goal in _goals)
        {
            lines.Add(goal.GetStringRepresentation());
        }

        try
        {
            File.WriteAllLines(filename, lines);
            Console.WriteLine("Goals saved.");
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is ArgumentException)
        {
            Console.WriteLine($"Could not save goals. {error.Message}");
        }
    }

    public void LoadGoals()
    {
        Console.Write("What is the filename for the goal file? ");
        string filename = Console.ReadLine()?.Trim();
        if (string.IsNullOrEmpty(filename))
        {
            return;
        }

        try
        {
            string[] lines = File.ReadAllLines(filename);
            if (lines.Length == 0 || !long.TryParse(lines[0], out long score) || score < 0)
            {
                throw new FormatException("The file needs a valid score on the first line.");
            }

            List<Goal> loadedGoals = new List<Goal>();
            for (int i = 1; i < lines.Length; i++)
            {
                loadedGoals.Add(ReadSavedGoal(lines[i]));
            }

            _goals = loadedGoals;
            _score = score;
            Console.WriteLine("Goals loaded.");
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException ||
                                      error is ArgumentException || error is FormatException)
        {
            Console.WriteLine($"Could not load goals. {error.Message}");
        }
    }

    private Goal ReadSavedGoal(string line)
    {
        string[] parts = line.Split('|');
        if (parts.Length < 4 || string.IsNullOrWhiteSpace(parts[1]) || string.IsNullOrWhiteSpace(parts[2]) ||
            !int.TryParse(parts[3], out int points) || points < 1)
        {
            throw new FormatException("A saved goal is missing valid information.");
        }

        string name = parts[1];
        string description = parts[2];
        if (parts[0] == "SimpleGoal" && parts.Length == 5 && bool.TryParse(parts[4], out bool isComplete))
        {
            return new SimpleGoal(name, description, points, isComplete);
        }

        if (parts[0] == "EternalGoal" && parts.Length == 4)
        {
            return new EternalGoal(name, description, points);
        }

        if (parts[0] == "ChecklistGoal" && parts.Length == 7 &&
            int.TryParse(parts[4], out int target) && target > 0 &&
            int.TryParse(parts[5], out int bonus) && bonus >= 0 &&
            int.TryParse(parts[6], out int completed) && completed >= 0 && completed <= target)
        {
            return new ChecklistGoal(name, description, points, target, bonus, completed);
        }

        throw new FormatException("A saved goal has an unknown type or invalid progress.");
    }

    private string ReadGoalText(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string answer = Console.ReadLine();
            if (answer == null)
            {
                return null;
            }

            if (!string.IsNullOrWhiteSpace(answer) && !answer.Contains('|'))
            {
                return answer.Trim();
            }

            Console.WriteLine("Please enter text without the | character.");
        }
    }

    private int? ReadNumber(string prompt, int minimum, int maximum)
    {
        while (true)
        {
            Console.Write(prompt);
            string answer = Console.ReadLine();
            if (answer == null)
            {
                return null;
            }

            if (int.TryParse(answer, out int number) && number >= minimum && number <= maximum)
            {
                return number;
            }

            Console.WriteLine($"Please enter a whole number from {minimum} to {maximum}.");
        }
    }

    private long GetLevel()
    {
        return _score / PointsPerLevel + 1;
    }
}
