#region License
// Wee Hardware Stat Monitor
// Copyright (C) 2021 Vinod Mishra and contributors
// 
// This program is free software; you can redistribute it and/or
// modify it under the terms of the GNU General Public License
// as published by the Free Software Foundation; either version 2
// of the License, or (at your option) any later version.
// 
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
// 
// You should have received a copy of the GNU General Public License
// along with this program; If not, see <http://www.gnu.org/licenses/>.
#endregion

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Formats.Tar;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using WeeHardwareStatMonitor.Models;

namespace WeeHardwareStatMonitor.Services;

/// <param name="Stage">What is going on, or null if that is still the same.</param>
/// <param name="Fraction">How far it is, from 0 to 1, or null if that isn't known.</param>
/// <param name="Line">Something for the log, or null.</param>
public sealed record FirmwareProgress(string Stage, double? Fraction, string Line);

/// <summary>Downloads arduino-cli and the compilers, and uses them. They have their own folder, so an Arduino IDE isn't affected.</summary>
public sealed partial class ArduinoTools(string folder)
{
    private readonly string _root = Path.GetFullPath(folder);

    private const string Version = "1.6.1";

    // From https://downloads.arduino.cc/arduino-cli/1.6.1-checksums.txt
    private static readonly (string File, string Checksum, string Program) Cli = OperatingSystem.IsWindows()
        ? ($"arduino-cli_{Version}_Windows_64bit.zip", "AF2575009A30A0E7963985322857C8EC2439F8ED026C06F293219EE314F99D87", "arduino-cli.exe")
        : ($"arduino-cli_{Version}_Linux_64bit.tar.gz", "DFC19EC8DA960AC5AB8B527A8964CE1BA9252B29BF025971C496EFC3294F24C4", "arduino-cli");

    private static readonly string Url = "https://downloads.arduino.cc/arduino-cli/" + Cli.File;

    // Unpacked, the compilers are three to four times as big, and the downloads are there at the same time
    private const int SpaceFactor = 5;

    private static readonly TimeSpan TimeToDisappear = TimeSpan.FromSeconds(5);

    private static readonly HttpClient Http = new();

    /// <summary>
    /// The folder for this user. With administrator rights it is next to the app instead: other programs must not be able
    /// to replace what runs with these rights. The path is short, as some of the compilers can't open longer ones than 260 characters.
    /// </summary>
    public static string DefaultRoot =>
        OperatingSystem.IsWindows() && WindowsIntegration.IsAdministrator
            ? Path.Combine(AppContext.BaseDirectory, "Arduino")
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WeeStats");

    /// <summary>Whether something was downloaded that <see cref="Remove" /> would delete.</summary>
    public bool Exists => Directory.Exists(_root);

    /// <summary>Where to put the sketch.</summary>
    public string SketchParent => Path.Combine(_root, "sketch");

    private string CliFolder => Path.Combine(_root, "arduino-cli-" + Version);
    private string Downloads => Path.Combine(_root, "downloads");

    public bool IsInstalled(FirmwareOptions options, string compiler)
    {
        var marker = MarkerOf(compiler);
        return File.Exists(marker) && File.ReadAllText(marker) == Describe(options, compiler);
    }

    /// <summary>Deletes everything that was downloaded.</summary>
    public void Remove() => Directory.Delete(_root, true);

    /// <summary>Downloads what a board needs, unless it's there already.</summary>
    /// <exception cref="FirmwareException">It didn't work.</exception>
    public async Task InstallAsync(FirmwareOptions options, string name, IProgress<FirmwareProgress> progress, CancellationToken cancellation)
    {
        var compiler = options.Compilers[name];
        CheckPython(compiler);
        if (IsInstalled(options, name))
            return;

        CheckSpace(compiler);
        await InstallCliAsync(progress, cancellation);

        // Starts over after an earlier version, or a download that was stopped
        var data = DataOf(name);
        if (Directory.Exists(data))
            Directory.Delete(data, true);
        Directory.CreateDirectory(data);
        await WriteConfigurationAsync(name, compiler, cancellation);

        progress.Report(new FirmwareProgress("Downloading the compiler", null, null));
        await RunAsync(name, "The compiler could not be downloaded.", progress, cancellation, "core", "update-index");
        await RunAsync(name, "The compiler could not be downloaded.", progress, cancellation, "core", "install", $"{compiler.Package}@{compiler.Version}");
        await RunAsync(name, "The display library could not be downloaded.", progress, cancellation, "lib", "install", options.Library);
        if (Directory.Exists(Downloads))
            Directory.Delete(Downloads, true);
        await File.WriteAllTextAsync(MarkerOf(name), Describe(options, name), cancellation);
    }

    /// <summary>Compiles a sketch for a board.</summary>
    /// <exception cref="FirmwareException">It has errors.</exception>
    public async Task CompileAsync(FirmwareBoard board, string sketch, IProgress<FirmwareProgress> progress, CancellationToken cancellation)
    {
        progress.Report(new FirmwareProgress("Compiling, which takes longer the first time", null, null));
        await RunAsync(
            board.Compiler, "The firmware could not be compiled.", progress, cancellation,
            "compile", "--fqbn", board.Fqbn, "--build-path", BuildOf(board), sketch);
    }

    /// <summary>Puts the compiled sketch on a board.</summary>
    /// <returns>The port it has now, or null if that isn't known.</returns>
    /// <exception cref="FirmwareException">It didn't work.</exception>
    public async Task<string> UploadAsync(FirmwareOptions options, FirmwareBoard board, string port, IProgress<FirmwareProgress> progress)
    {
        progress.Report(new FirmwareProgress("Flashing, so leave the display plugged in", null, null));
        IReadOnlyList<string> output;
        try
        {
            output = await UploadAsync(board.Fqbn);
        }
        catch (ToolException ex) when (options.Compilers[board.Compiler].SlowFqbn != null && ex.Output.Any(l => l.Contains("Changing baud rate")))
        {
            // It answers, but some boards and cables can't keep up
            progress.Report(new FirmwareProgress("Flashing again, but slower", null, null));
            output = await UploadAsync(options.Compilers[board.Compiler].SlowFqbn);
        }

        return output.Select(l => NewPortLine().Match(l)).FirstOrDefault(m => m.Success)?.Groups["port"].Value;

        // Stopping halfway would leave the board without a working firmware, so this can't be cancelled
        Task<IReadOnlyList<string>> UploadAsync(string fqbn) =>
            RunAsync(
                board.Compiler, "The board could not be flashed. It may help to hold its BOOT button until it starts.", progress, CancellationToken.None,
                "upload", "--port", port, "--fqbn", fqbn, "--input-dir", BuildOf(board));
    }

    /// <summary>Copies the compiled sketch to the drive that some boards have while they wait for a new firmware.</summary>
    /// <exception cref="FirmwareException">It didn't work.</exception>
    public async Task CopyToDriveAsync(FirmwareBoard board, string drive, IProgress<FirmwareProgress> progress)
    {
        progress.Report(new FirmwareProgress("Flashing, so leave the display plugged in", null, null));
        var file = new FileInfo(Path.Combine(BuildOf(board), FirmwareSketch.Name + ".ino.uf2"));
        if (!file.Exists)
            throw new FirmwareException("This board can't be flashed over its drive. Restart it and choose its port.");

        try
        {
            await Task.Run(() => CopyToDrive(file, drive));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Happens too when the board restarts right after the last byte
            if (!await IsGoneAsync(drive))
                throw new FirmwareException($"The board could not be flashed. {ex.Message}");
        }
    }

    private static void CopyToDrive(FileInfo file, string drive)
    {
        var target = Path.Combine(drive, file.Name);
        if (OperatingSystem.IsWindows())
        {
            file.CopyTo(target, true);
            return;
        }

        // Linux keeps it in memory for a while, but the board waits for all of it
        using var source = file.OpenRead();
        using var copy = File.Create(target);
        source.CopyTo(copy);
        copy.Flush(true);
    }

    private static async Task<bool> IsGoneAsync(string drive)
    {
        // Linux needs a moment to notice
        var start = Stopwatch.GetTimestamp();
        while (Directory.Exists(drive))
        {
            if (OperatingSystem.IsWindows() || Stopwatch.GetElapsedTime(start) > TimeToDisappear)
                return false;
            await Task.Delay(250);
        }

        return true;
    }

    private string DataOf(string compiler) => Path.Combine(_root, compiler);
    private string MarkerOf(string compiler) => Path.Combine(DataOf(compiler), "installed.txt");
    private string ConfigurationOf(string compiler) => Path.Combine(DataOf(compiler), "arduino-cli.yaml");
    private string BuildOf(FirmwareBoard board) => Path.Combine(_root, "build", string.Concat(board.Fqbn.Select(c => char.IsLetterOrDigit(c) ? c : '-')));

    private static string Describe(FirmwareOptions options, string compiler) =>
        $"{Version} {options.Library} {JsonSerializer.Serialize(options.Compilers[compiler])}";

    private static void CheckPython(FirmwareCompiler compiler)
    {
        // It comes with the compilers on Windows, and those for SAMD boards don't use it
        if (OperatingSystem.IsWindows() || compiler.Package.EndsWith(":samd"))
            return;

        var folders = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator);
        if (!folders.Any(f => File.Exists(Path.Combine(f, "python3"))))
            throw new FirmwareException("The compiler for this board needs Python. Install the package python3, which is called python on Arch.");
    }

    private void CheckSpace(FirmwareCompiler compiler)
    {
        // On Linux every folder can be on a drive of its own, but this one may not exist yet
        var existing = new DirectoryInfo(_root);
        while (!existing.Exists)
            existing = existing.Parent!;
        var drive = new DriveInfo(existing.FullName);
        var needed = (long)compiler.Megabytes * SpaceFactor;
        if (drive.AvailableFreeSpace / 1_000_000 < needed)
            throw new FirmwareException($"The compiler needs about {needed / 1000.0:0.#} GB of free space on {drive.Name}");
    }

    private async Task InstallCliAsync(IProgress<FirmwareProgress> progress, CancellationToken cancellation)
    {
        if (Directory.Exists(CliFolder))
            return;

        progress.Report(new FirmwareProgress("Downloading arduino-cli", null, Url));
        Directory.CreateDirectory(_root);
        var content = await DownloadAsync(Url, cancellation);
        if (System.Convert.ToHexString(SHA256.HashData(content)) != Cli.Checksum)
            throw new FirmwareException("The download of arduino-cli is damaged. Try it again.");

        // Gets its name when it's complete
        var temporary = CliFolder + ".tmp";
        if (Directory.Exists(temporary))
            Directory.Delete(temporary, true);
        await UnpackAsync(content, temporary, cancellation);
        Directory.Move(temporary, CliFolder);
    }

    private static async Task UnpackAsync(byte[] content, string folder, CancellationToken cancellation)
    {
        using var stream = new MemoryStream(content);
        if (OperatingSystem.IsWindows())
        {
            using var archive = new ZipArchive(stream);
            archive.ExtractToDirectory(folder);
            return;
        }

        // Keeps the right to run it
        Directory.CreateDirectory(folder);
        await using var unzipped = new GZipStream(stream, CompressionMode.Decompress);
        await TarFile.ExtractToDirectoryAsync(unzipped, folder, false, cancellation);
    }

    private async Task WriteConfigurationAsync(string name, FirmwareCompiler compiler, CancellationToken cancellation)
    {
        var index = compiler.Index;
        if (compiler.Tools != null)
        {
            // arduino-cli installs everything the package mentions, which is four times as much for an ESP32
            var file = Path.Combine(DataOf(name), "package_" + name + "_index.json");
            var full = await DownloadAsync(index, cancellation);
            await File.WriteAllTextAsync(file, KeepOnly(JsonNode.Parse(full), compiler).ToJsonString(), cancellation);
            index = new Uri(file).AbsoluteUri;
        }

        var configuration = new
        {
            board_manager = new { additional_urls = new[] { index } },
            build_cache = new { path = Path.Combine(_root, "cache") },
            directories = new { data = DataOf(name), downloads = Downloads, user = Path.Combine(_root, "user") },
            metrics = new { enabled = false },
            updater = new { enable_notification = false }
        };

        // JSON is YAML too
        await File.WriteAllTextAsync(ConfigurationOf(name), JsonSerializer.Serialize(configuration), cancellation);
    }

    /// <summary>Leaves out the other versions of a package, and the tools for other chips.</summary>
    private static JsonNode KeepOnly(JsonNode index, FirmwareCompiler compiler)
    {
        var names = compiler.Package.Split(':');
        var package = index["packages"]!.AsArray().First(p => (string)p["name"] == names[0])!;
        var platform = package["platforms"]!.AsArray().First(p => (string)p["architecture"] == names[1] && (string)p["version"] == compiler.Version)!;

        Keep(platform["toolsDependencies"]!.AsArray(), t => compiler.Tools.Contains((string)t["name"]));
        var versions = platform["toolsDependencies"].AsArray().Select(t => (string)t["name"] + (string)t["version"]).ToHashSet();
        Keep(package["tools"]!.AsArray(), t => versions.Contains((string)t["name"] + (string)t["version"]));
        Keep(package["platforms"].AsArray(), p => p == platform);
        Keep(index["packages"].AsArray(), p => p == package);
        return index;

        static void Keep(JsonArray list, Func<JsonNode, bool> isNeeded)
        {
            foreach (var item in list.Where(i => !isNeeded(i)).ToList())
                list.Remove(item);
        }
    }

    private static async Task<byte[]> DownloadAsync(string url, CancellationToken cancellation)
    {
        try
        {
            return await Http.GetByteArrayAsync(url, cancellation);
        }
        catch (HttpRequestException ex)
        {
            throw new FirmwareException($"{new Uri(url).Host} can't be reached. {ex.Message}");
        }
    }

    /// <summary>Runs arduino-cli and returns what it said.</summary>
    private async Task<IReadOnlyList<string>> RunAsync(
        string compiler, string failure, IProgress<FirmwareProgress> progress, CancellationToken cancellation, params string[] arguments)
    {
        var start = new ProcessStartInfo(Path.Combine(CliFolder, Cli.Program), ["--config-file", ConfigurationOf(compiler), "--no-color", .. arguments])
        {
            WorkingDirectory = _root,
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        // These would win from the file
        foreach (var name in start.Environment.Keys.Where(k => k.StartsWith("ARDUINO_", StringComparison.OrdinalIgnoreCase)).ToList())
            start.Environment.Remove(name);

        var output = new List<string>();
        using var process = new Process { StartInfo = start };
        process.OutputDataReceived += (_, e) => Receive(e.Data);
        process.ErrorDataReceived += (_, e) => Receive(e.Data);
        process.Start();
        process.StandardInput.Close();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        try
        {
            await process.WaitForExitAsync(cancellation);
        }
        catch (OperationCanceledException)
        {
            process.Kill(true);
            await process.WaitForExitAsync(CancellationToken.None);
            throw;
        }

        lock (output)
            return process.ExitCode == 0 ? output : throw new ToolException(failure, [.. output]);

        void Receive(string line)
        {
            if (string.IsNullOrWhiteSpace(line))
                return;

            if (DownloadLine().Match(line) is { Success: true } download)
            {
                var percentage = double.Parse(download.Groups["percentage"].Value, CultureInfo.InvariantCulture);
                progress.Report(new FirmwareProgress($"Downloading {download.Groups["name"]}, {download.Groups["size"]}", percentage / 100, null));
                return;
            }

            if (InstallLine().Match(line) is { Success: true } install)
                progress.Report(new FirmwareProgress($"Unpacking {install.Groups["name"]}", null, null));

            // Without the folder of the copy, as the user never sees that
            line = line.TrimEnd().Replace(Path.Combine(SketchParent, FirmwareSketch.Name) + Path.DirectorySeparatorChar, "", StringComparison.OrdinalIgnoreCase);
            lock (output)
                output.Add(line);
            progress.Report(new FirmwareProgress(null, null, line));
        }
    }

    [GeneratedRegex(@"^(Downloading index: )?([\w-]+:)?(?<name>.+?)(@\S+)? [\d.]+ \w+ / (?<size>[\d.]+ \w+)\s+(?<percentage>[\d.]+)%")]
    private static partial Regex DownloadLine();

    [GeneratedRegex(@"^Installing (platform )?([\w-]+:)?(?<name>[^@]+)@")]
    private static partial Regex InstallLine();

    [GeneratedRegex(@"^New upload port: (?<port>\S+)")]
    private static partial Regex NewPortLine();
}
