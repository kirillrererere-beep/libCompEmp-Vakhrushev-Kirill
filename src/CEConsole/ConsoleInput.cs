namespace CEConsole;

public static class ConsoleInput
{
    public static int ReadInt(string prompt)
    {
        while (true)
        {
            if (int.TryParse(ReadString(prompt), out int value))
                return value;

            ViewUtils.PrintError("Введите целое число.");
        }
    }

    public static string? ReadString(string prompt)
    {
        Console.WriteLine(prompt);
        var input = Console.ReadLine();
        if (input is null)
            throw new EndOfStreamException();

        if (string.IsNullOrWhiteSpace(input))
            return null;

        return input.Trim();
    }

    public static bool Confirm(string prompt = "Подтвердите действие (да/нет)?")
    {
        while (true)
        {
            switch (ReadString(prompt)?.ToLowerInvariant())
            {
                case "y":
                case "yes":
                case "да":
                case "д":
                    return true;
                case "n":
                case "no":
                case "нет":
                case "н":
                    return false;
                default:
                    ViewUtils.PrintError("Введите да или нет.");
                    break;
            }
        }
    }
}
