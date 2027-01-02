using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

namespace Werk.Scripts;

file static partial class Program
{
    private const string CodepointsRelativePath = "resources/MaterialSymbolsRounded.codepoints";
    private const string OutputRelativePath = "src/Werk.UI.Maui/Theme/MaterialGlyphs.cs";
    private const string NamespaceName = "Werk.UI.Maui.Theme";
    private const string ClassName = "MaterialGlyphs";
    private const int MaxUnicodeScalar = 0x10FFFF;

    private static readonly HashSet<string> _forbiddenIdentifiers =
    [
        "Equals",
        "Finalize",
        "GetHashCode",
        "GetType",
        "MemberwiseClone",
        "ReferenceEquals",
        "ToString",
    ];

    private static int Main(string[] args)
    {
        bool checkOnly = args is ["--check"];
        if (args.Length > 0 && !checkOnly)
        {
            Console.Error.WriteLine(
                "Usage: dotnet run scripts/GenerateMaterialGlyphs.cs [-- --check]"
            );
            return 1;
        }

        try
        {
            string repoRoot = FindRepoRoot();
            string codepointsPath = Path.GetFullPath(
                Path.Combine(repoRoot, CodepointsRelativePath)
            );
            string outputPath = Path.GetFullPath(Path.Combine(repoRoot, OutputRelativePath));

            List<(string Identifier, int Codepoint)> glyphs = ReadCodepoints(codepointsPath);
            byte[] generatedBytes = new UTF8Encoding(
                encoderShouldEmitUTF8Identifier: false
            ).GetBytes(RenderSource(glyphs));

            return checkOnly
                ? VerifyUpToDate(outputPath, generatedBytes, glyphs.Count)
                : WriteOutput(outputPath, generatedBytes, glyphs.Count);
        }
        catch (Exception ex)
            when (ex is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Error: {ex.Message}");
            return 1;
        }
    }

    private static string FindRepoRoot([CallerFilePath] string callerPath = "")
    {
        DirectoryInfo? dir =
            !string.IsNullOrWhiteSpace(callerPath) && File.Exists(callerPath)
                ? new FileInfo(callerPath).Directory
                : new DirectoryInfo(Environment.CurrentDirectory);

        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "global.json")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new InvalidDataException("Could not locate repository root ('global.json').");
    }

    private static List<(string Identifier, int Codepoint)> ReadCodepoints(string path)
    {
        if (!File.Exists(path))
        {
            throw new InvalidDataException($"Codepoints file not found: '{path}'.");
        }

        HashSet<string> seenIdentifiers = [];
        List<(string Identifier, int Codepoint)> glyphs = [];
        int lineNumber = 0;

        foreach (string rawLine in File.ReadLines(path))
        {
            lineNumber++;
            if (string.IsNullOrWhiteSpace(rawLine))
            {
                continue;
            }

            string[] parts = rawLine.Split(
                ' ',
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries
            );
            if (
                parts.Length != 2
                || !int.TryParse(
                    parts[1],
                    NumberStyles.AllowHexSpecifier,
                    CultureInfo.InvariantCulture,
                    out int codepoint
                )
                || codepoint is <= 0 or > MaxUnicodeScalar
                || !Rune.IsValid(codepoint)
            )
            {
                throw new InvalidDataException(
                    $"Invalid codepoints entry at line {lineNumber}: '{rawLine}'."
                );
            }

            string identifier = ToPascalCaseIdentifier(parts[0], lineNumber);
            if (!seenIdentifiers.Add(identifier))
            {
                throw new InvalidDataException(
                    $"Duplicate identifier '{identifier}' at line {lineNumber}."
                );
            }

            glyphs.Add((identifier, codepoint));
        }

        if (glyphs.Count == 0)
        {
            throw new InvalidDataException($"No entries found in '{path}'.");
        }

        glyphs.Sort(
            static (left, right) => string.CompareOrdinal(left.Identifier, right.Identifier)
        );
        return glyphs;
    }

    private static string ToPascalCaseIdentifier(string rawName, int lineNumber)
    {
        StringBuilder builder = new(rawName.Length + 4);
        bool capitalizeNext = true;

        foreach (char ch in rawName)
        {
            if (ch == '_')
            {
                capitalizeNext = true;
                continue;
            }

            if (!char.IsAsciiLetterOrDigit(ch))
            {
                throw new InvalidDataException(
                    $"Unsupported character '{ch}' in glyph '{rawName}' at line {lineNumber}."
                );
            }

            _ = builder.Append(capitalizeNext ? char.ToUpperInvariant(ch) : ch);
            capitalizeNext = false;
        }

        if (builder.Length == 0)
        {
            throw new InvalidDataException($"Empty glyph identifier at line {lineNumber}.");
        }

        if (rawName[0] == '_' || char.IsAsciiDigit(builder[0]))
        {
            _ = builder.Insert(0, "Icon");
        }

        string identifier = builder.ToString();
        return _forbiddenIdentifiers.Contains(identifier)
            ? throw new InvalidDataException(
                $"Glyph '{rawName}' at line {lineNumber} collides with reserved name '{identifier}'."
            )
            : identifier;
    }

    private static string RenderSource(List<(string Identifier, int Codepoint)> glyphs)
    {
        StringBuilder builder = new(glyphs.Count * 128);
        _ = builder
            .Append("// <auto-generated />\n\n")
            .Append("namespace ")
            .Append(NamespaceName)
            .Append(";\n\n")
            .Append(
                "/// <summary>Codepoint constants for the bundled Material Symbols Rounded icon fonts.</summary>\n"
            )
            .Append("public static partial class ")
            .Append(ClassName)
            .Append("\n{\n");

        foreach ((string identifier, int codepoint) in glyphs)
        {
            string escaped =
                codepoint <= 0xFFFF
                    ? string.Create(CultureInfo.InvariantCulture, $"\\u{codepoint:X4}")
                    : string.Create(CultureInfo.InvariantCulture, $"\\U{codepoint:X8}");
            string unicodeHex = string.Create(CultureInfo.InvariantCulture, $"U+{codepoint:X4}");

            _ = builder
                .Append("    /// <summary>Material Symbols Rounded glyph for <c>")
                .Append(identifier)
                .Append("</c> (<c>")
                .Append(unicodeHex)
                .Append("</c>).</summary>\n")
                .Append("    public const string ")
                .Append(identifier)
                .Append(" = \"")
                .Append(escaped)
                .Append("\";\n");
        }

        _ = builder.Append("}\n");
        return builder.ToString();
    }

    private static int VerifyUpToDate(string outputPath, byte[] generatedBytes, int count)
    {
        if (!File.Exists(outputPath))
        {
            Console.Error.WriteLine(
                $"Out of date: '{outputPath}' does not exist. Re-run 'dotnet run scripts/GenerateMaterialGlyphs.cs'."
            );
            return 1;
        }

        byte[] existingBytes = File.ReadAllBytes(outputPath);
        if (existingBytes.AsSpan().SequenceEqual(generatedBytes))
        {
            Console.WriteLine($"OK: '{outputPath}' is up to date ({count} glyphs).");
            return 0;
        }

        int diffLine = FindFirstDifferingLine(existingBytes, generatedBytes);
        Console.Error.WriteLine(
            $"Out of date: '{outputPath}' differs from '{CodepointsRelativePath}' (line {diffLine}). Re-run 'dotnet run scripts/GenerateMaterialGlyphs.cs'."
        );
        return 1;
    }

    private static int WriteOutput(string outputPath, byte[] generatedBytes, int count)
    {
        if (
            File.Exists(outputPath)
            && File.ReadAllBytes(outputPath).AsSpan().SequenceEqual(generatedBytes)
        )
        {
            Console.WriteLine($"Up to date: '{outputPath}' ({count} glyphs).");
            return 0;
        }

        if (Path.GetDirectoryName(outputPath) is { Length: > 0 } dir)
        {
            _ = Directory.CreateDirectory(dir);
        }

        File.WriteAllBytes(outputPath, generatedBytes);
        Console.WriteLine(
            $"Generated '{outputPath}': {count} glyphs from '{CodepointsRelativePath}'."
        );
        return 0;
    }

    private static int FindFirstDifferingLine(ReadOnlySpan<byte> left, ReadOnlySpan<byte> right)
    {
        int limit = Math.Min(left.Length, right.Length);
        int line = 1;
        for (int i = 0; i < limit; i++)
        {
            if (left[i] != right[i])
            {
                return line;
            }

            if (left[i] == (byte)'\n')
            {
                line++;
            }
        }

        return line;
    }
}
