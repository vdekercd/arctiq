using Arctiq.API.Services.Parsing;

namespace Arctiq.API.Tests.Services.Parsing;

public class SkillParserServiceTests
{
    private readonly SkillParserService _parser = new();

    // ── ParseSkillMd ────────────────────────────────────────

    [Fact]
    public void ParseSkillMd_ValidInput_ExtractsFields()
    {
        var content = """
            ---
            name: customer-support
            description: Handles customer support queries
            ---
            You are a helpful assistant.
            """;

        var result = _parser.ParseSkillMd(content);

        Assert.Equal("customer-support", result.Name);
        Assert.Equal("customer-support", result.Slug);
        Assert.Equal("Handles customer support queries", result.Description);
        Assert.Equal("You are a helpful assistant.", result.MarkdownBody);
    }

    [Fact]
    public void ParseSkillMd_NameWithSpaces_SlugifiesCorrectly()
    {
        var content = """
            ---
            name: My Cool Skill
            ---
            Body content here.
            """;

        var result = _parser.ParseSkillMd(content);

        Assert.Equal("My Cool Skill", result.Name);
        Assert.Equal("my-cool-skill", result.Slug);
    }

    [Fact]
    public void ParseSkillMd_NoDescription_ReturnsNull()
    {
        var content = """
            ---
            name: simple
            ---
            Body.
            """;

        var result = _parser.ParseSkillMd(content);

        Assert.Null(result.Description);
    }

    [Fact]
    public void ParseSkillMd_NoFrontmatterDelimiter_Throws()
    {
        var content = "Just a body with no frontmatter.";

        Assert.Throws<InvalidOperationException>(() => _parser.ParseSkillMd(content));
    }

    [Fact]
    public void ParseSkillMd_UnclosedFrontmatter_Throws()
    {
        var content = """
            ---
            name: incomplete
            body without closing delimiter
            """;

        Assert.Throws<InvalidOperationException>(() => _parser.ParseSkillMd(content));
    }

    [Fact]
    public void ParseSkillMd_NoName_Throws()
    {
        var content = """
            ---
            description: no name field
            ---
            Body.
            """;

        Assert.Throws<InvalidOperationException>(() => _parser.ParseSkillMd(content));
    }

    [Fact]
    public void ParseSkillMd_FrontmatterSerializedAsJson()
    {
        var content = """
            ---
            name: test
            version: 1
            ---
            Body.
            """;

        var result = _parser.ParseSkillMd(content);

        Assert.Contains("\"name\"", result.Frontmatter);
        Assert.Contains("\"test\"", result.Frontmatter);
    }

    [Fact]
    public void ParseSkillMd_MultilineBody_PreservesContent()
    {
        var content = "---\nname: test\n---\nLine 1\nLine 2\nLine 3";

        var result = _parser.ParseSkillMd(content);

        Assert.Contains("Line 1", result.MarkdownBody);
        Assert.Contains("Line 2", result.MarkdownBody);
        Assert.Contains("Line 3", result.MarkdownBody);
    }

    // ── ParseEvalsJson ──────────────────────────────────────

    [Fact]
    public void ParseEvalsJson_ValidInput_ParsesCases()
    {
        var json = """
            {
              "evals": [
                {
                  "id": 1,
                  "name": "greeting",
                  "prompt": "Say hello",
                  "assertions": [
                    { "id": "a1", "text": "Contains hello", "weight": 1.0 }
                  ]
                }
              ]
            }
            """;

        var result = _parser.ParseEvalsJson(json);

        Assert.Single(result.Cases);
        Assert.Equal(1, result.Cases[0].Id);
        Assert.Equal("greeting", result.Cases[0].Name);
        Assert.Equal("Say hello", result.Cases[0].Prompt);
        Assert.Single(result.Cases[0].Assertions);
        Assert.Equal("Contains hello", result.Cases[0].Assertions[0].Text);
    }

    [Fact]
    public void ParseEvalsJson_MultipleAssertions_AllParsed()
    {
        var json = """
            {
              "evals": [
                {
                  "id": 1,
                  "prompt": "test",
                  "assertions": [
                    { "id": "a1", "text": "First", "weight": 1.0 },
                    { "id": "a2", "text": "Second", "weight": 2.0 },
                    { "id": "a3", "text": "Third" }
                  ]
                }
              ]
            }
            """;

        var result = _parser.ParseEvalsJson(json);
        var assertions = result.Cases[0].Assertions;

        Assert.Equal(3, assertions.Count);
        Assert.Equal(1.0, assertions[0].Weight);
        Assert.Equal(2.0, assertions[1].Weight);
        Assert.Equal(1.0, assertions[2].Weight); // default weight
    }

    [Fact]
    public void ParseEvalsJson_OptionalFields_HandledGracefully()
    {
        var json = """
            {
              "evals": [
                {
                  "id": 1,
                  "prompt": "minimal"
                }
              ]
            }
            """;

        var result = _parser.ParseEvalsJson(json);

        Assert.Single(result.Cases);
        Assert.Null(result.Cases[0].Name);
        Assert.Null(result.Cases[0].ExpectedOutput);
        Assert.Null(result.Cases[0].FilesJson);
        Assert.Empty(result.Cases[0].Assertions);
    }

    [Fact]
    public void ParseEvalsJson_WithFiles_IncludesRawJson()
    {
        var json = """
            {
              "evals": [
                {
                  "id": 1,
                  "prompt": "test",
                  "files": [{"path": "main.py", "content": "print('hi')"}]
                }
              ]
            }
            """;

        var result = _parser.ParseEvalsJson(json);

        Assert.NotNull(result.Cases[0].FilesJson);
        Assert.Contains("main.py", result.Cases[0].FilesJson);
    }

    [Fact]
    public void ParseEvalsJson_EmptyEvals_ReturnsEmptyList()
    {
        var json = """{ "evals": [] }""";

        var result = _parser.ParseEvalsJson(json);

        Assert.Empty(result.Cases);
    }

    [Fact]
    public void ParseEvalsJson_NoEvalsKey_ReturnsEmptyList()
    {
        var json = """{ "other": "data" }""";

        var result = _parser.ParseEvalsJson(json);

        Assert.Empty(result.Cases);
    }

    [Fact]
    public void ParseEvalsJson_PreservesRawJson()
    {
        var json = """{ "evals": [{ "id": 1, "prompt": "hi" }] }""";

        var result = _parser.ParseEvalsJson(json);

        Assert.Equal(json, result.RawJson);
    }
}
