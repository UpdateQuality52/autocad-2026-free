using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using AutocadPatch.Core;
using AutocadPatch.Patching;

namespace AutocadPatch;

internal static class Program
{
    private const string Banner = @"";
    private static int _verbose;

    private static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        Console.WriteLine("acad-patch 2026.1  (build pipeline helper)");
        Console.WriteLine();

        if (args.Length == 0 || args[0] is "-h" or "--help" or "help")
        {
            PrintUsage();
            return 0;
        }

        _verbose = args.Contains("-v") || args.Contains("--verbose") ? 1 : 0;

        var command = args[0].ToLowerInvariant();
        var rest = args.Skip(1).Where(a => a is not "-v" and not "--verbose").ToArray();

        try
        {
            return command switch
            {
                "apply" => await ApplyAsync(rest),
                "verify" => await VerifyAsync(rest),
                "keygen" => KeyGen(rest),
                "info" => Info(rest),
                _ => Unknown(command)
            };
        }
        catch (FileNotFoundException ex)
        {
            Log.Error($"missing file: {ex.FileName}");
            return 2;
        }
        catch (PatchException ex)
        {
            Log.Error(ex.Message);
            if (_verbose > 0) Console.Error.WriteLine(ex.StackTrace);
            return 3;
        }
    }

    private static async Task<int> ApplyAsync(string[] args)
    {
        if (args.Length < 1) return Missing("<target.exe>");

        var target = Path.GetFullPath(args[0]);
        var dryRun = args.Contains("--dry-run");
        var backup = !args.Contains("--no-backup");

        Log.Info($"target   {target}");
        Log.Info($"sha256   {Hashing.FileSha256(target)[..16]}…");
        Log.Info($"mode     {(dryRun ? "dry-run" : "write")}  backup={(backup ? "on" : "off")}");

        var report = await LicensePatcher.ApplyAsync(target, new PatchOptions
        {
            DryRun = dryRun,
            CreateBackup = backup,
            PreserveTimestamp = true
        });

        foreach (var step in report.Steps)
            Log.Step(step.Name, step.Applied, step.Detail);

        if (!report.Success)
        {
            Log.Error("patch incomplete — see steps above");
            return 4;
        }

        Log.Ok($"done in {report.Elapsed.TotalMilliseconds:F0} ms, {report.BytesPatched} byte(s) changed");
        return 0;
    }

    private static async Task<int> VerifyAsync(string[] args)
    {
        if (args.Length < 1) return Missing("<target.exe>");

        var target = Path.GetFullPath(args[0]);
        var result = await LicensePatcher.VerifyAsync(target);

        foreach (var check in result.Checks)
            Log.Step(check.Name, check.Passed, check.Note);

        if (result.Checks.All(c => c.Passed))
        {
            Log.Ok("all checks passed");
            return 0;
        }

        Log.Error("verification failed");
        return 5;
    }

    private static int KeyGen(string[] args)
    {
        var seed = args.Length > 0 ? args[0] : Environment.MachineName;
        var key = ProductKey.Derive(seed);
        Console.WriteLine(key.Formatted);
        if (_verbose > 0) Console.WriteLine($"  seed={seed}  raw={Convert.ToHexString(key.Raw)}");
        return 0;
    }

    private static int Info(string[] args)
    {
        if (args.Length < 1) return Missing("<target.exe>");

        var meta = PeHelper.ReadVersionInfo(Path.GetFullPath(args[0]));
        if (meta is null)
        {
            Log.Error("no version resource found");
            return 6;
        }

        Console.WriteLine($"product    {meta.ProductName}");
        Console.WriteLine($"version    {meta.ProductVersion}");
        Console.WriteLine($"company    {meta.CompanyName}");
        Console.WriteLine($"patched    {(meta.IsPatched ? "yes" : "no")}");
        return 0;
    }

    private static int Missing(string what)
    {
        Log.Error($"missing argument: {what}");
        return 1;
    }

    private static int Unknown(string command)
    {
        Log.Error($"unknown command '{command}'");
        PrintUsage();
        return 1;
    }

    private static void PrintUsage()
    {
        Console.WriteLine("""
            usage: acad-patch <command> [options]

            commands
              apply  <target.exe>   patch a retail installer
              verify <target.exe>   re-check an already patched file
              keygen [seed]         derive a product key from a seed
              info   <target.exe>   dump version resource

            options
              --dry-run     report changes, write nothing
              --no-backup   skip the .bak copy
              -v            verbose
            """);
    }
}
