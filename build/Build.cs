#!/usr/bin/env dotnet run --file

#:sdk Microsoft.NET.Sdk

#:package ProcessX@1.5.6

using System.Runtime.InteropServices;
using Cysharp.Diagnostics;
using Zx;
using static Zx.Env;

useShell = false;
verbose = true;

const string projectName = "HBluetoothLib";
const string libraryName = "libhbluetooth";
const string buildDir = "build";
bool isGithubActions = Github.IsActionsEnvironment;

try
{
    Log.I("Starting build...");

    var rootDir = await "git rev-parse --show-toplevel";
    var artifactsDir = Path.Join(rootDir, buildDir, "artifacts");
    var projectDir = Path.Join(rootDir, "src", projectName);

    var gitTag = "";
    if (isGithubActions)
    {
        gitTag = await "git describe --exact-match --tags --abbrev=0";
    }

    if (string.IsNullOrEmpty(rootDir) || string.IsNullOrEmpty(artifactsDir))
        throw new DirectoryNotFoundException("No root/artifacts directory found");

    if (Directory.Exists(artifactsDir))
        Directory.Delete(artifactsDir, true);

    Directory.CreateDirectory(artifactsDir);
    Log.I($"Created artifacts directory at {artifactsDir}");

    await $"cd {projectDir}";

    foreach (
        var step in new BuildStep[]
        {
            new WindowsBuildStep(libraryName, projectDir, artifactsDir),
            new MacOsBuildStep(libraryName, projectDir, artifactsDir),
        }
    )
    {
        if (!step.ShouldRun)
            continue;

        Log.I($"Building artifacts for {step.Name}");

        await step.BuildArtifacts();
    }

    if (!isGithubActions)
    {
        return;
    }

    try
    {
        await $"gh release create {gitTag} --notes-from-tag --title {string.Format("\"{0} {1}\"", projectName, gitTag)}";
    }
    catch (ProcessErrorException processError)
    {
        Log.W($"NOTE: Github release creation returned: {processError.Message}");
    }

    await $"gh release upload {gitTag} {artifactsDir}/*.zip";
}
catch (Exception e)
{
    Log.E($"{e}");
    Environment.Exit(1);
}

file abstract class BuildStep(string libName, string projectDir, string artifactsDir)
{
    internal abstract string Name { get; }

    internal abstract bool ShouldRun { get; }

    protected string ProjectDir => projectDir;
    protected string ArtifactsDir => artifactsDir;
    protected string LibraryName => libName;
    protected string OutputBuildDir => Path.Join(projectDir, "bin", "builds");

    internal abstract Task BuildArtifacts();

    internal async Task InvokeDotNetBuild(string rid)
    {
        try
        {
            verbose = true;

            Log.GStart($"Building for RID = {rid}");

            Log.I($"[{rid}] Starting restore...");
            await $"dotnet restore -r {rid}";
            Log.I($"[{rid}] Restore done.");

            Log.I($"[{rid}] Starting clean...");
            await $"dotnet clean -c Release -r {rid}";
            Log.I($"[{rid}] Clean done");

            Log.I($"[{rid}] Starting build...");
            await $"dotnet publish -c Release -r {rid}";
            Log.I($"[{rid}] Build done.");

            Log.GEnd($"Build done for RID = {rid}");
        }
        finally
        {
            verbose = false;
        }
    }

    internal async Task PrepareArtifact(string rid, string filepath)
    {
        var zipFilename = $"{LibraryName}_{rid}.zip";
        var zipFilePath = Path.Join(artifactsDir, zipFilename);

        await $"tar -C {Path.GetDirectoryName(filepath)} -acf {zipFilePath} {Path.GetFileName(filepath)}";

        double zippedSize = new FileInfo(zipFilePath).Length;
        double originalSize = new FileInfo(filepath).Length;

        zippedSize /= (1024 * 1024);
        originalSize /= (1024 * 1024);

        Log.Ok(
            $"A new artifact was created for {rid}, name = {zipFilename}, size = {zippedSize:0.##} MiB, uncompressed = {originalSize:0.##} MiB"
        );
    }
}

file class WindowsBuildStep(string libName, string projectDir, string artifactsDir)
    : BuildStep(libName, projectDir, artifactsDir)
{
    private readonly string[] _rids = ["win-x64", "win-arm64"];

    internal override string Name => "Windows";
    internal override bool ShouldRun => RuntimeInformation.IsOSPlatform(OSPlatform.Windows);

    internal override async Task BuildArtifacts()
    {
        var libNameWithExt = $"{LibraryName}.dll";

        foreach (var rid in _rids)
        {
            await InvokeDotNetBuild(rid);
        }

        try
        {
            Log.GStart("Artifacts");

            var dllFiles = Directory.GetFiles(
                OutputBuildDir,
                libNameWithExt,
                SearchOption.AllDirectories
            );
            if (dllFiles.Length == 0)
                throw new Exception($"Couldn't find any dll files in {OutputBuildDir}");

            foreach (var dllFile in dllFiles)
            {
                var rid = Path.GetFileName(Path.GetDirectoryName(dllFile))!.Replace("/", "");

                await PrepareArtifact(rid, dllFile);
            }
        }
        finally
        {
            Log.GEnd("Artifacts");
        }
    }
}

file class MacOsBuildStep(string libName, string projectDir, string artifactsDir)
    : BuildStep(libName, projectDir, artifactsDir)
{
    private readonly string[] _rids = ["osx-x64", "osx-arm64"];

    internal override string Name => "MacOS";
    internal override bool ShouldRun => RuntimeInformation.IsOSPlatform(OSPlatform.OSX);

    internal override async Task BuildArtifacts()
    {
        var libNameWithExt = $"{LibraryName}.dylib";

        foreach (var rid in _rids)
        {
            await InvokeDotNetBuild(rid);
        }

        try
        {
            Log.GStart("Artifacts");

            var dylibFiles = Directory.GetFiles(
                OutputBuildDir,
                libNameWithExt,
                SearchOption.AllDirectories
            );
            if (dylibFiles.Length == 0)
                throw new Exception($"Couldn't find any dylib files in {OutputBuildDir}");

            foreach (var dylibFile in dylibFiles)
            {
                await $"strip -no_code_signature_warning -x {dylibFile}";
                await $"codesign --force -s - {dylibFile}";

                var rid = Path.GetFileName(Path.GetDirectoryName(dylibFile))!.Replace("/", "");

                await PrepareArtifact(rid, dylibFile);
            }
        }
        finally
        {
            Log.GEnd("Artifacts");
        }
    }
}

file static class Log
{
    private static readonly bool isGithubActions = Github.IsActionsEnvironment;

    internal static void I(string message)
    {
        if (isGithubActions)
        {
            Console.WriteLine($"{message}");
            return;
        }

        log(message, ConsoleColor.Cyan);
    }

    internal static void Ok(string message, bool newline = true)
    {
        if (isGithubActions)
        {
            Console.Write($"::notice::{message}{(newline ? "\n" : "")}");
            return;
        }

        log($"{message}{(newline ? "\n" : "")}", ConsoleColor.Green);
    }

    internal static void E(string message)
    {
        if (isGithubActions)
        {
            Console.WriteLine($"::error::{message}");
            return;
        }

        log(message, ConsoleColor.Red);
    }

    internal static void W(string message)
    {
        if (isGithubActions)
        {
            Console.WriteLine($"::warning::{message}");
            return;
        }

        log(message, ConsoleColor.Yellow);
    }

    internal static void GStart(string title)
    {
        if (isGithubActions)
        {
            Console.WriteLine($"::group::{title}");
            return;
        }

        var sep = new string('-', title.Length + 10);

        log($"\n{sep}", ConsoleColor.DarkBlue);
        log(title, ConsoleColor.Blue);
        log($"{sep}\n", ConsoleColor.DarkBlue);
    }

    internal static void GEnd(string title)
    {
        if (isGithubActions)
        {
            Console.WriteLine("::endgroup::");
            return;
        }

        var sep = new string('-', title.Length + 10);

        log($"{sep}", ConsoleColor.DarkBlue);
    }
}

file static class Github
{
    public static bool IsActionsEnvironment =
        Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true";
}
