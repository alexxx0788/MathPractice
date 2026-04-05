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

    // 20 encouraging (positive) phrases
    private static readonly string[] PositivePhrases = new[]
    {
        "You rock",
        "Great job",
        "Nice work",
        "Fantastic",
        "Keep it up",
        "Well done",
        "Brilliant",
        "Excellent",
        "You're on fire",
        "Perfect",
        "Superb",
        "That's ace",
        "You're crushing it",
        "Excellent effort",
        "Top work",
        "You're doing great",
        "Outstanding",
        "Impressive",
        "Nice going",
        "You're a star"
    };

    // 20 light negative / corrective phrases (friendly tone)
    private static readonly string[] NegativePhrases = new[]
    {
        "Almost there",
        "Good try",
        "Not quite",
        "Try again",
        "Keep practicing",
        "You'll get the next one",
        "Nice attempt",
        "So close",
        "Close call",
        "Give it another go",
        "Not bad, try once more",
        "Almost perfect",
        "Stay with it",
        "A little off",
        "Keep working at it",
        "You'll nail it",
        "Practice makes perfect",
        "Not your best, try again",
        "Keep trying",
        "Don't give up"
    };

    static void Main()
    {
        var balance = LoadBalance();

        // Short memo (no date)
        Console.WriteLine("Hello, Mark.");
        Console.WriteLine("Earn minutes by answering problems correctly.");
        Console.WriteLine();
        Console.Write("Current balance: ");
        WriteMinutes(balance.Minutes);
        Console.WriteLine();

        bool firstAnswered = false;
        string prevAnswerLine = null; // will hold "a op b = correct" to show on top

        while (true)
        {
            if (firstAnswered)
            {
                // After the first answered question, clear and show previous answer then balance on top
               
                if (!string.IsNullOrEmpty(prevAnswerLine))
                {
                    Console.WriteLine(prevAnswerLine);
                    Console.WriteLine();
                }

                Console.Write("Balance: ");
                WriteMinutes(balance.Minutes);
                Console.WriteLine();
                Console.WriteLine();
            }

            var (a, b, op, correct) = GenerateProblem();
            Console.Write($"{a} {op} {b} = ");

            var input = Console.ReadLine();
            if (input == null) continue;
            input = input.Trim();

            if (!int.TryParse(input, out var answer))
            {
                // Show guidance, record previous answer to display on next screen
                Console.WriteLine("Please enter a number or 'q' to quit.\n");
                prevAnswerLine = $"{a} {op} {b} = {correct}";
                firstAnswered = true;
                continue;
            }
            Console.Clear();
            if (answer == correct)
            {
                balance.Minutes += 1;
                SaveBalance(balance);

                // Show random positive phrase in green and append ", Mark!"
                var phrase = GetRandomPositivePhrase();
                WriteColoredLine($"{phrase}, Mark!", ConsoleColor.Green);

               // Console.WriteLine("+1 minute.");
            }
            else
            {
                // Show random light negative phrase in red and append ", Mark!"
                var phrase = GetRandomNegativePhrase();
                WriteColoredLine($"{phrase}, Mark!", ConsoleColor.Red);

                //Console.WriteLine($"Incorrect. Correct answer: {correct}");
            }

            // record the last problem and correct answer to show on next screen
            //prevAnswerLine = $"{a} {op} {b} = {correct}";

            // set flag so subsequent questions use the cleared layout
            firstAnswered = true;

            // short feedback then continue to next question (next loop iteration will clear and show prev answer + balance + new problem)
            Console.WriteLine();
        }
    }

    static void WriteMinutes(int minutes)
    {
        var prev = Console.ForegroundColor;
        Console.ForegroundColor = ConsoleColor.Blue;
        Console.Write($"{minutes} minute(s)");
        Console.ForegroundColor = prev;
    }

    static void WriteColoredLine(string text, ConsoleColor color)
    {
        var prev = Console.ForegroundColor;
        Console.ForegroundColor = color;
        Console.WriteLine(text);
        Console.ForegroundColor = prev;
    }

    static string GetRandomPositivePhrase() =>
        PositivePhrases[Rng.Next(0, PositivePhrases.Length)];

    static string GetRandomNegativePhrase() =>
        NegativePhrases[Rng.Next(0, NegativePhrases.Length)];

    // Generates problems:
    // - 70% subtraction problems that require borrowing (ones digit of minuend < ones digit of subtrahend)
    //   and ensure a >= b (non-negative result)
    // - 30% addition problems where the sum is greater than 100
    // Operands are 10..99.
    static (int a, int b, char op, int correct) GenerateProblem()
    {
        // 70% subtraction-with-borrowing
        if (Rng.NextDouble() < 0.7)
        {
            int a, b;
            // keep trying until we get a pair where a >= b and ones(a) < ones(b)
            // ensures subtraction requires borrowing and result is non-negative
            do
            {
                a = Rng.Next(10, 100);
                b = Rng.Next(10, 100);
            } while (!(a >= b && (a % 10) < (b % 10)));
            return (a, b, '-', a - b);
        }
        else
        {
            int a, b;
            // addition where sum > 100
            do
            {
                a = Rng.Next(10, 100);
                b = Rng.Next(10, 100);
            } while (a + b <= 100);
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