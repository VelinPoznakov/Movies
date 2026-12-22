using System.Diagnostics;

namespace Movie.Tests;

// Lets you run the tests with the Run button or "dotnet run --project Movie.Tests".
// With a word, only matching tests run: dotnet run --project Movie.Tests -- Comment
//
// Not called "Program", because the tests use that name for the application's own Program class.
public static class TestRunner
{
    public static int Main(string[] args)
    {
        if (!DockerIsRunning())
        {
            Console.WriteLine("Docker is not running. Start Docker Desktop and try again.");
            return 1;
        }

        List<string> arguments = ["test", typeof(TestRunner).Assembly.Location, "--nologo", "--logger", "console;verbosity=normal"];

        if (args.Length > 0)
            arguments.AddRange(["--filter", $"FullyQualifiedName~{args[0]}"]);

        using Process tests = Process.Start("dotnet", arguments);
        tests.WaitForExit();

        return tests.ExitCode;
    }

    private static bool DockerIsRunning()
    {
        try
        {
            using Process docker = Process.Start(new ProcessStartInfo("docker", ["info", "--format", "{{.ServerVersion}}"])
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true
            })!;

            docker.WaitForExit();
            return docker.ExitCode == 0;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return false; // docker is not installed
        }
    }
}
