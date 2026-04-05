using System;
using System.IO;
using System.Text.Json;

class Balance
{
    public int Minutes { get; set; }
    // ISO date string "yyyy-MM-dd" representing the day the balance applies to
    public string Date { get; set; } = DateTime.Today.ToString("yyyy-MM-dd");
}

class Program
{
    // File placed near the executable
    private static readonly string BalanceFile = Path.Combine(AppContext.BaseDirectory, "balance.json");
    private static readonly Random Rng = new();

    static void Main()
    {
        var balance = LoadBalance();
        Console.WriteLine($"Current balance for {balance.Date}: {balance.Minutes} minute(s)");
        Console.WriteLine("Answer addition/subtraction problems (operands 10–99). Subtraction never gives a negative result.");
        Console.WriteLine("Enter 'q' to quit.\n");

        while (true)
        {
            var (a, b, op, correct) = GenerateProblem();
            Console.Write($"{a} {op} {b} = ");

            var input = Console.ReadLine();
            if (input == null) continue;
            input = input.Trim();

            if (string.Equals(input, "q", StringComparison.OrdinalIgnoreCase))
            {
                SaveBalance(balance);
                Console.WriteLine("Goodbye.");
                break;
            }

            if (!int.TryParse(input, out var answer))
            {
                Console.WriteLine("Please enter a number or 'q' to quit.\n");
                continue;
            }

            if (answer == correct)
            {
                balance.Minutes += 1;
                SaveBalance(balance);
                Console.WriteLine("Correct! +1 minute.");
            }
            else
            {
                Console.WriteLine($"Incorrect. Correct answer: {correct}");
            }

            Console.WriteLine($"Balance for {balance.Date}: {balance.Minutes} minute(s)\n");
        }
    }

    // Generates addition or subtraction with operands 10..99; subtraction always non-negative
    static (int a, int b, char op, int correct) GenerateProblem()
    {
        int a = Rng.Next(10, 100); // 10..99
        int b = Rng.Next(10, 100); // 10..99
        bool addition = Rng.Next(0, 2) == 0;

        if (!addition)
        {
            if (a < b) (a, b) = (b, a);
            return (a, b, '-', a - b);
        }
        else
        {
            return (a, b, '+', a + b);
        }
    }

    // Loads balance from file near exe. If file is missing, create one for today.
    // If file exists but has a different date than today, reset Minutes to 0 for the new day.
    static Balance LoadBalance()
    {
        try
        {
            if (!File.Exists(BalanceFile))
            {
                var b = new Balance { Minutes = 0, Date = DateTime.Today.ToString("yyyy-MM-dd") };
                SaveBalanceInternal(b);
                return b;
            }

            var json = File.ReadAllText(BalanceFile);
            var b2 = JsonSerializer.Deserialize<Balance>(json) ?? new Balance { Minutes = 0, Date = DateTime.Today.ToString("yyyy-MM-dd") };

            var today = DateTime.Today.ToString("yyyy-MM-dd");
            if (b2.Date != today)
            {
                // New day: reset minutes but keep file next to exe
                b2.Minutes = 0;
                b2.Date = today;
                SaveBalanceInternal(b2);
            }

            return b2;
        }
        catch
        {
            // Fail-safe: start with zero for today
            return new Balance { Minutes = 0, Date = DateTime.Today.ToString("yyyy-MM-dd") };
        }
    }

    // Public save helper that ensures the Date is set to today before writing
    static void SaveBalance(Balance balance)
    {
        try
        {
            balance.Date = DateTime.Today.ToString("yyyy-MM-dd");
            SaveBalanceInternal(balance);
        }
        catch
        {
            // best-effort save; ignore errors to avoid crashing the app
        }
    }

    static void SaveBalanceInternal(Balance balance)
    {
        var options = new JsonSerializerOptions { WriteIndented = true };
        var json = JsonSerializer.Serialize(balance, options);
        File.WriteAllText(BalanceFile, json);
    }
}