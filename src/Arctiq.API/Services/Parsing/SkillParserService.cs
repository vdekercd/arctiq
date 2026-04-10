using System.Text.Json;
using Arctiq.API.Helpers;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace Arctiq.API.Services.Parsing;

public record ParsedSkill(
    string Name,
    string Slug,
    string? Description,
    string Frontmatter,
    string MarkdownBody
);

public record ParsedEvalSuite(
    string RawJson,
    List<ParsedEvalCase> Cases
);

public record ParsedEvalCase(
    int Id,
    string? Name,
    string Prompt,
    string? ExpectedOutput,
    string? FilesJson,
    List<ParsedAssertion> Assertions
);

public record ParsedAssertion(
    string Id,
    string Text,
    double Weight
);

public class SkillParserService
{
    private static readonly IDeserializer YamlDeserializer = new DeserializerBuilder()
        .WithNamingConvention(HyphenatedNamingConvention.Instance)
        .IgnoreUnmatchedProperties()
        .Build();

    public ParsedSkill ParseSkillMd(string content)
    {
        var (frontmatterRaw, body) = SplitFrontmatter(content);

        var frontmatter = YamlDeserializer.Deserialize<Dictionary<string, object>>(frontmatterRaw)
            ?? throw new InvalidOperationException("SKILL.md has empty frontmatter.");

        var name = frontmatter.TryGetValue("name", out var n) ? n?.ToString() : null;
        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidOperationException("SKILL.md frontmatter must contain a 'name' field.");

        var description = frontmatter.TryGetValue("description", out var d) ? d?.ToString() : null;

        // Serialize frontmatter to JSON for storage
        var frontmatterJson = JsonSerializer.Serialize(frontmatter);

        return new ParsedSkill(
            Name: name,
            Slug: SlugHelper.Slugify(name),
            Description: description,
            Frontmatter: frontmatterJson,
            MarkdownBody: body.Trim()
        );
    }

    public ParsedEvalSuite ParseEvalsJson(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var cases = new List<ParsedEvalCase>();

        if (root.TryGetProperty("evals", out var evalsArray))
        {
            int order = 0;
            foreach (var eval in evalsArray.EnumerateArray())
            {
                var id = eval.GetProperty("id").GetInt32();
                var prompt = eval.GetProperty("prompt").GetString()!;
                var expectedOutput = eval.TryGetProperty("expected_output", out var eo) ? eo.GetString() : null;
                var name = eval.TryGetProperty("name", out var nm) ? nm.GetString() : null;

                string? filesJson = null;
                if (eval.TryGetProperty("files", out var files))
                    filesJson = files.GetRawText();

                var assertions = new List<ParsedAssertion>();
                if (eval.TryGetProperty("assertions", out var assertionsArray))
                {
                    foreach (var a in assertionsArray.EnumerateArray())
                    {
                        var aId = a.GetProperty("id").GetString()!;
                        var text = a.GetProperty("text").GetString()!;
                        var weight = a.TryGetProperty("weight", out var w) ? w.GetDouble() : 1.0;
                        assertions.Add(new ParsedAssertion(aId, text, weight));
                    }
                }

                cases.Add(new ParsedEvalCase(id, name, prompt, expectedOutput, filesJson, assertions));
                order++;
            }
        }

        return new ParsedEvalSuite(json, cases);
    }

    private static (string Frontmatter, string Body) SplitFrontmatter(string content)
    {
        const string delimiter = "---";
        var lines = content.Split('\n');

        if (lines.Length < 2 || lines[0].Trim() != delimiter)
            throw new InvalidOperationException("SKILL.md must start with YAML frontmatter (---).");

        var endIndex = -1;
        for (int i = 1; i < lines.Length; i++)
        {
            if (lines[i].Trim() == delimiter)
            {
                endIndex = i;
                break;
            }
        }

        if (endIndex < 0)
            throw new InvalidOperationException("SKILL.md frontmatter is not closed (missing second ---).");

        var frontmatter = string.Join('\n', lines[1..endIndex]);
        var body = string.Join('\n', lines[(endIndex + 1)..]);

        return (frontmatter, body);
    }
}
