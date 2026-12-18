using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// This is a conservative source audit, NOT an Udon compiler or SDK allow-list.
// Roslyn can accept APIs and constructs that UdonSharp cannot emit. A clean audit
// must never be reported as a real Udon compilation result.
internal static class CompatibilityAudit
{
    public static int Run(string directory)
    {
        string[] files = Directory.GetFiles(directory, "*.cs", SearchOption.AllDirectories);
        int errors = 0;
        int reviews = 0;
        var runtimeTypes = new HashSet<string>();
        var trees = new List<SyntaxTree>();
        foreach (string file in files)
        {
            SyntaxTree tree = CSharpSyntaxTree.ParseText(File.ReadAllText(file),
                new CSharpParseOptions(LanguageVersion.CSharp9), file);
            trees.Add(tree);
            foreach (ClassDeclarationSyntax type in tree.GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>())
                runtimeTypes.Add(type.Identifier.Text);
        }
        foreach (SyntaxTree tree in trees)
        {
            foreach (Diagnostic diagnostic in tree.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error))
            {
                Console.WriteLine("AUDIT ERROR " + diagnostic);
                errors++;
            }
            foreach (SyntaxNode node in tree.GetRoot().DescendantNodes())
            {
                string issue = null;
                bool error = true;
                if (node is ClassDeclarationSyntax type)
                {
                    if (type.TypeParameterList != null) issue = "Generic runtime class requires unsupported Udon generic emission.";
                    else if (type.BaseList != null && type.BaseList.Types.Any(t => t.Type.ToString() != "UdonSharpBehaviour"))
                        issue = "Custom runtime inheritance needs real Udon verification.";
                }
                else if (node is GenericNameSyntax generic && generic.Identifier.Text != "GetComponent" && generic.Identifier.Text != "GetComponentInParent")
                    issue = "Generic API/type requires explicit SDK/Udon allow-list review.";
                else if (node is ArrayTypeSyntax array && array.RankSpecifiers.Any(r => r.Rank > 1))
                    issue = "Multidimensional array is outside the supported flat-array runtime contract.";
                else if (node is ArrayTypeSyntax jagged && jagged.ElementType is ArrayTypeSyntax)
                    issue = "Jagged array requires real Udon verification.";
                else if (node is ParameterSyntax parameter && parameter.Modifiers.Any(m => m.IsKind(SyntaxKind.RefKeyword) || m.IsKind(SyntaxKind.OutKeyword) || m.IsKind(SyntaxKind.InKeyword)))
                    issue = "Custom ref/out/in parameter requires unsupported Udon by-reference emission.";
                else if (node is ArgumentSyntax argument && argument.RefKindKeyword.Kind() != SyntaxKind.None)
                {
                    string invocation = (argument.Parent?.Parent as InvocationExpressionSyntax)?.Expression.ToString() ?? "";
                    if (!(argument.RefKindKeyword.IsKind(SyntaxKind.OutKeyword) &&
                        (invocation.StartsWith("PlayerData.TryGet", StringComparison.Ordinal) || invocation.EndsWith("TryParse", StringComparison.Ordinal))))
                        issue = "By-reference call is not a reviewed persistence/parser API.";
                }
                else if (node is RefExpressionSyntax || node is RefTypeSyntax || node is StackAllocArrayCreationExpressionSyntax || node is UnsafeStatementSyntax || node is PointerTypeSyntax)
                    issue = "Reference/pointer/unsafe construct is outside Udon runtime support.";
                else if (node is LambdaExpressionSyntax || node is AnonymousMethodExpressionSyntax || node is YieldStatementSyntax || node is AwaitExpressionSyntax || node is QueryExpressionSyntax || node is TryStatementSyntax)
                    issue = "Delegate/iterator/async/LINQ/exception runtime construct requires unsupported Udon emission.";
                else if (node is InvocationExpressionSyntax call && call.Expression is MemberAccessExpressionSyntax member && runtimeTypes.Contains(member.Expression.ToString()))
                    issue = "Static call on custom runtime type requires Udon dispatch support; prefer an instance call.";
                else if (node is ObjectCreationExpressionSyntax creation && runtimeTypes.Contains(creation.Type.ToString()))
                    issue = "Cannot construct UdonSharpBehaviour with new inside runtime.";
                else if (node is InterpolatedStringExpressionSyntax)
                {
                    issue = "Interpolated string formatting: inspect generated Udon support.";
                    error = false;
                }
                if (issue == null) continue;
                FileLinePositionSpan location = node.GetLocation().GetLineSpan();
                Console.WriteLine("AUDIT " + (error ? "ERROR " : "REVIEW ") + Path.GetFileName(tree.FilePath) + ":" + (location.StartLinePosition.Line + 1) + " " + issue);
                if (error) errors++; else reviews++;
            }
        }
        Console.WriteLine("Source audit: " + files.Length + " runtime files; " + errors + " blocked constructs; " + reviews + " review notes. This is not Udon compilation.");
        return errors;
    }

    public static int RunEditorSyntax(string directory)
    {
        string[] files = Directory.GetFiles(directory, "*.cs", SearchOption.AllDirectories);
        int errors = 0;
        foreach (string file in files)
        {
            SyntaxTree tree = CSharpSyntaxTree.ParseText(File.ReadAllText(file),
                new CSharpParseOptions(LanguageVersion.CSharp9), file);
            foreach (Diagnostic diagnostic in tree.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error))
            {
                Console.WriteLine("EDITOR SYNTAX ERROR " + diagnostic);
                errors++;
            }
        }
        Console.WriteLine("Editor syntax audit: " + files.Length + " files; " + errors + " C# syntax errors. This does not resolve Unity or SDK APIs.");
        return errors;
    }
}
