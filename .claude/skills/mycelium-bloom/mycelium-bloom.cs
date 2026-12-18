// -------------------------------------------------------------------------------------------------
//   <copyright file="mycelium-bloom.cs" company="Starion Group S.A.">
//
//     Copyright (c) 2026 Starion Group S.A.
//
//     Licensed under the Apache License, Version 2.0 (the "License");
//     you may not use this file except in compliance with the License.
//     You may obtain a copy of the License at
//
//         http://www.apache.org/licenses/LICENSE-2.0
//
//     Unless required by applicable law or agreed to in writing, software
//     distributed under the License is distributed on an "AS IS" BASIS,
//     WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
//     See the License for the specific language governing permissions and
//     limitations under the License.
//
//   </copyright>
//   ------------------------------------------------------------------------------------------------

#:sdk Microsoft.NET.Sdk
#:property TargetFramework=net10.0

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

if (args.Length is < 1 or > 2)
{
    Console.Error.WriteLine("Usage: dotnet run mycelium-bloom.cs <path-to-repository> [base-branch]");
    Environment.Exit(1);
}

var repository = Path.GetFullPath(args[0]);
var baseBranch = args.Length == 2 ? args[1] : "origin/development";

if (!Directory.Exists(repository))
{
    Console.Error.WriteLine($"Error: repository not found: {repository}");
    Environment.Exit(1);
}

var rules = new List<Rule>
{
    new("ERROR", "ViewModel uses NavigationManager or IJSRuntime: the component navigates and calls JS", path => path.Contains("/ViewModel/") && path.EndsWith(".cs"), new Regex(@"\b(NavigationManager|IJSRuntime)\b")),
    new("WARN", "ViewModel holds search, filter, sort or paging state: it belongs to the view", path => path.Contains("/ViewModel/") && !path.Contains(".Tests/") && path.EndsWith(".cs"), new Regex(@"\b(SearchText|FilterText|SortOrder|PageSize|PageIndex|CurrentPage)\b")),
    new("WARN", "view reads the clock or humanizes: build the text in a row ViewModel", path => path.EndsWith(".razor") || path.EndsWith(".razor.cs"), new Regex(@"\bTimeProvider\b|\.Humanize\(")),
    new("ERROR", "manual StateHasChanged: the reactive base class re-renders", path => path.EndsWith(".razor") || path.EndsWith(".razor.cs"), new Regex(@"\bStateHasChanged\s*\(")),
    new("WARN", "event bound to a ViewModel member: bind a component handler that calls the ViewModel", path => path.EndsWith(".razor"), new Regex(@"On[A-Z]\w*=""this\.ViewModel\.")),
    new("ERROR", "inline comment: rename, extract, or move the reason to the XML doc or the PR", path => path.EndsWith(".cs") || path.EndsWith(".razor") || path.EndsWith(".css") || path.EndsWith(".js"), new Regex(@"(^|[\s;{}])//(?!/)|@\*|/\*")),
    new("ERROR", "<inheritdoc /> is not used: write the summary", path => path.EndsWith(".cs"), new Regex(@"<inheritdoc")),
    new("ERROR", "file-scoped namespace: use a block-scoped namespace", path => path.EndsWith(".cs"), new Regex(@"^\s*namespace\s+[\w.]+\s*;")),
    new("ERROR", "#nullable enable: nullable reference types are disabled in Bloom", path => path.EndsWith(".cs"), new Regex(@"#nullable\s+enable")),
    new("ERROR", "literal style value: use a token of the Mycelium.Design.Bloom package", path => path.EndsWith(".css") && !path.Contains("wwwroot/css/app.css"), new Regex(@"#[0-9a-fA-F]{3,8}\b|\brgba?\(|\bhsla?\(|\b\d+(\.\d+)?px\b|!important")),
    new("ERROR", "legacy NUnit assertion: use Assert.That", path => path.Contains(".Tests/"), new Regex(@"\bAssert\.(IsTrue|IsFalse|AreEqual|AreNotEqual|IsNull|IsNotNull|Throws|ThrowsAsync)\b")),
    new("ERROR", "test double that is not a mock: use Moq, FakeTimeProvider or FakeLogger", path => path.Contains(".Tests/"), new Regex(@"\bNullLogger\b|Mock<TimeProvider>|class\s+\w*Stub\w*")),
    new("ERROR", "fixture inherits BunitContext: hold a private BunitContext field", path => path.Contains(".Tests/"), new Regex(@"class\s+\w+\s*:\s*BunitContext\b")),
    new("ERROR", "element found by CSS class: find it by component type, role, href or text", path => path.Contains(".Tests/"), new Regex(@"Find(All)?\(\s*""[^""]*\.mb-")),
};

var diff = RunGit(repository, "diff", "--unified=0", "--no-color", baseBranch, "--");
var untracked = RunGit(repository, "ls-files", "--others", "--exclude-standard").Split('\n', StringSplitOptions.RemoveEmptyEntries);
var addedLines = ParseAddedLines(diff).ToList();

foreach (var file in untracked.Where(IsChecked))
{
    var lines = File.ReadAllLines(Path.Combine(repository, file));
    addedLines.AddRange(lines.Select((text, index) => new AddedLine(file, index + 1, text)));
}

var findings = addedLines.Where(line => !IsHeaderLine(line.Text)).SelectMany(line => rules.Where(rule => rule.AppliesTo(line.Path) && rule.Pattern.IsMatch(line.Text)).Select(rule => new Finding(rule, line))).ToList();

var newModules = addedLines.Select(line => line.Path).Distinct().Where(path => path.EndsWith(".razor.js")).ToList();
var interopTests = Path.Combine(repository, "Mycelium.Bloom", "Tests", "JavaScript", "InteropModules.test.js");
var interopText = File.Exists(interopTests) ? File.ReadAllText(interopTests) : string.Empty;

foreach (var module in newModules.Where(module => !interopText.Contains(Path.GetFileName(module))))
{
    findings.Add(new Finding(new Rule("WARN", "JS module without cases in Tests/JavaScript/InteropModules.test.js", _ => true, new Regex(".")), new AddedLine(module, 1, string.Empty)));
}

foreach (var finding in findings.OrderBy(finding => finding.Line.Path, StringComparer.Ordinal).ThenBy(finding => finding.Line.Number))
{
    Console.WriteLine($"[{finding.Rule.Level}]{new string(' ', 6 - finding.Rule.Level.Length)}{finding.Line.Path}:{finding.Line.Number}");
    Console.WriteLine($"        {finding.Rule.Message}");
}

var errorCount = findings.Count(finding => finding.Rule.Level == "ERROR");
var warningCount = findings.Count - errorCount;
Console.WriteLine(findings.Count == 0 ? $"[OK]    {addedLines.Count} added lines checked against {baseBranch}" : $"{errorCount} error(s), {warningCount} warning(s) in {addedLines.Count} added lines against {baseBranch}");
Environment.Exit(errorCount == 0 ? 0 : 1);

static bool IsChecked(string path) => path.EndsWith(".cs") || path.EndsWith(".razor") || path.EndsWith(".css") || path.EndsWith(".js");

static bool IsHeaderLine(string text) => Regex.IsMatch(text, @"^\s*//\s*(-{10,}|<copyright|</copyright>|Copyright|SPDX-License-Identifier|$)") || Regex.IsMatch(text, @"^\s*///") || Regex.IsMatch(text, @"^\s*(@\*|/\*)\s*-{10,}\s*$");

static IEnumerable<AddedLine> ParseAddedLines(string diff)
{
    var path = string.Empty;
    var lineNumber = 0;

    foreach (var line in diff.Split('\n'))
    {
        if (line.StartsWith("+++ "))
        {
            path = line.StartsWith("+++ b/") ? line[6..].TrimEnd('\r') : string.Empty;
            continue;
        }

        var hunk = Regex.Match(line, @"^@@ -\d+(,\d+)? \+(\d+)(,\d+)? @@");

        if (hunk.Success)
        {
            lineNumber = int.Parse(hunk.Groups[2].Value);
            continue;
        }

        if (line.StartsWith('+') && path.Length > 0 && IsChecked(path))
        {
            yield return new AddedLine(path, lineNumber, line[1..].TrimEnd('\r'));
            lineNumber++;
        }
    }
}

static string RunGit(string repository, params string[] arguments)
{
    var startInfo = new ProcessStartInfo("git") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
    startInfo.ArgumentList.Add("-C");
    startInfo.ArgumentList.Add(repository);

    foreach (var argument in arguments)
    {
        startInfo.ArgumentList.Add(argument);
    }

    using var process = Process.Start(startInfo)!;
    var output = process.StandardOutput.ReadToEnd();
    var error = process.StandardError.ReadToEnd();
    process.WaitForExit();

    if (process.ExitCode != 0)
    {
        Console.Error.WriteLine($"Error: git {string.Join(' ', arguments)} failed: {error.Trim()}");
        Environment.Exit(1);
    }

    return output;
}

/// <summary>
/// A check applied to the added lines of the files it targets.
/// </summary>
/// <param name="Level">ERROR when the line must change, WARN when it must change or be explained.</param>
/// <param name="Message">What is wrong and what to do instead.</param>
/// <param name="AppliesTo">Whether the check targets a repository-relative path.</param>
/// <param name="Pattern">The text that triggers the check.</param>
internal sealed record Rule(string Level, string Message, Func<string, bool> AppliesTo, Regex Pattern);

/// <summary>
/// A line added by the pending change.
/// </summary>
/// <param name="Path">The repository-relative path of the file.</param>
/// <param name="Number">The line number in the new version of the file.</param>
/// <param name="Text">The text of the line.</param>
internal sealed record AddedLine(string Path, int Number, string Text);

/// <summary>
/// A rule triggered by an added line.
/// </summary>
/// <param name="Rule">The triggered rule.</param>
/// <param name="Line">The added line.</param>
internal sealed record Finding(Rule Rule, AddedLine Line);
