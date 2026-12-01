using System;
using AutocadPatch.Core;

namespace AutocadPatch.Core;

public static class Log
{
    private static readonly object Gate = new();

    public static void Info(string message) => Write(ConsoleColor.Gray, "info", message);
    public static void Ok(string message) => Write(ConsoleColor.Green, " ok ", message);
    public static void Warn(string message) => Write(ConsoleColor.Yellow, "warn", message);
    public static void Error(string message) => Write(ConsoleColor.Red, "fail", message);
    public static void Debug(string message) => Write(ConsoleColor.DarkGray, " dbg", message);

    public static void Step(string name, bool applied, string? detail)
    {
        Write(applied ? ConsoleColor.Green : ConsoleColor.Red, applied ? "  + " : "  - ",
            $"{name,-14}{detail ?? string.Empty}");
    }

    private static void Write(ConsoleColor color, string tag, string message)
    {
        lock (Gate)
        {
            var previous = Console.ForegroundColor;
            Console.ForegroundColor = color;
            Console.Write($"[{tag}] ");
            Console.ForegroundColor = previous;
            Console.WriteLine(message);
        }
    }
}
