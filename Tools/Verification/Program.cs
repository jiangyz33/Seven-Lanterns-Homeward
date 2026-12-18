using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

[AttributeUsage(AttributeTargets.Method)]
internal sealed class ScenarioAttribute : Attribute { public string Name; public ScenarioAttribute(string name) { Name = name; } }
internal static class Check
{
    public static int Count;
    public static void True(bool condition, string reason) { Count++; if (!condition) throw new InvalidOperationException(reason); }
    public static void Equal<T>(T expected, T actual, string reason) { True(EqualityComparer<T>.Default.Equals(expected, actual), reason + " expected=" + expected + " actual=" + actual); }
    public static void Near(double expected, double actual, string reason, double tolerance = 0.001) { True(Math.Abs(expected - actual) <= tolerance, reason + " expected=" + expected + " actual=" + actual); }
    public static void Position(UnityEngine.Vector3 expected, UnityEngine.Vector3 actual, string reason) { Near(0, UnityEngine.Vector3.Distance(expected, actual), reason); }
}
internal static class Program
{
    public static int Main(string[] arguments)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        string sourceDirectory = typeof(Program).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "RuntimeSourceDirectory").Value;
        string filter = Option(arguments, "--filter");
        var sources = Directory.GetFiles(sourceDirectory, "*.cs").OrderBy(p => p).Select(p => new { path = Path.GetFullPath(p), sha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p))).ToLowerInvariant() }).ToArray();
        Console.WriteLine("Seven Lanterns independent verification — actual linked runtime");
        Console.WriteLine("C#9 / .NET7 against limited Unity/VRC stubs. NO real Unity/Udon/ClientSim/client validation.");
        foreach (var source in sources) Console.WriteLine("SOURCE " + Path.GetFileName(source.path) + " sha256=" + source.sha256);
        int auditErrors = CompatibilityAudit.Run(sourceDirectory);
        int editorSyntaxErrors = CompatibilityAudit.RunEditorSyntax(Path.GetFullPath(Path.Combine(sourceDirectory, "..", "Editor")));
        int failed = 0;
        var results = new List<object>();
        if (!arguments.Contains("--audit-only"))
        {
            foreach (MethodInfo method in typeof(ScenarioSuite).GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
            {
                ScenarioAttribute scenario = method.GetCustomAttribute<ScenarioAttribute>();
                if (scenario == null || (filter != null && scenario.Name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0)) continue;
                Check.Count = 0;
                try
                {
                    method.Invoke(null, null);
                    Console.WriteLine("PASS " + scenario.Name + " (" + Check.Count + " assertions)");
                    results.Add(new { scenario = scenario.Name, passed = true, assertions = Check.Count, error = (string)null });
                }
                catch (Exception failure)
                {
                    Exception error = failure is TargetInvocationException && failure.InnerException != null ? failure.InnerException : failure;
                    Console.WriteLine("FAIL " + scenario.Name + " (" + Check.Count + " assertions) " + error.Message);
                    Console.WriteLine(error.StackTrace);
                    results.Add(new { scenario = scenario.Name, passed = false, assertions = Check.Count, error = error.ToString() });
                    failed++;
                }
            }
            if (results.Count == 0) { Console.WriteLine("FAIL no scenario selected/executed"); failed++; }
        }
        Console.WriteLine("RESULT " + (results.Count - failed) + "/" + results.Count + " scenarios passed; " + auditErrors + " runtime audit errors; " + editorSyntaxErrors + " Editor C# syntax errors.");
        string output = Option(arguments, "--results");
        if (output != null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
            File.WriteAllText(output, JsonSerializer.Serialize(new
            {
                generatedUtc = DateTime.UtcNow,
                evidence = "Actual C# runtime linked into .NET7 console; limited Unity/VRC stubs",
                realUnityCompile = false, realUdonCompile = false, clientSim = false, vrchatClient = false,
                auditErrors, editorSyntaxErrors, scenarioCount = results.Count, failures = failed, sources, results
            }, new JsonSerializerOptions { WriteIndented = true }));
        }
        return failed > 0 || auditErrors > 0 || editorSyntaxErrors > 0 ? 1 : 0;
    }
    private static string Option(string[] args, string key) { int index = Array.IndexOf(args, key); return index >= 0 && index + 1 < args.Length ? args[index + 1] : null; }
}
