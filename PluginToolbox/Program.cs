using System.Diagnostics;

if (args.Length == 0)
{
    Console.Write("What to do? [build]: ");
    if (Console.ReadLine() != "build") { return 0; }
}
else if (args is not ["--build"])
{
    Console.Error.WriteLine("Usage: PluginToolbox --build");
    return 2;
}

var root = new DirectoryInfo(AppContext.BaseDirectory);
while (root != null && !File.Exists(Path.Combine(root.FullName, "BuildData.props"))) { root = root.Parent; }
if (root == null)
{
    Console.Error.WriteLine("Could not find the plugin project root.");
    return 1;
}

foreach (var (platform, runtime) in new[] { ("Windows", "win-x64"), ("Linux", "linux-x64"), ("Mac", "osx-x64") })
{
    foreach (var target in new[] { "Client", "Server" })
    {
        var project = Path.Combine($"{target}Project", $"{platform}{target}.csproj");
        Console.WriteLine($"Building {project} ({runtime})");
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = root.FullName,
            ArgumentList = { "build", project, "-c", "Release", "-r", runtime, "--nologo" }
        };
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start dotnet.");
        process.WaitForExit();
        if (process.ExitCode != 0) { return process.ExitCode; }
    }
}
return 0;
