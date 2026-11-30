using AlphaMedicalAcademy.Server.Configuration;
using AlphaMedicalAcademy.Server.Services.Ai;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AlphaMedicalAcademy.Server.Tests;

[TestClass]
public sealed class ExternalAiProviderTests
{
    private static AiOptions BaseOptions(string provider) => new()
    {
        Provider = provider,
        ApiKey = "test-key",
        Endpoint = "https://example.test/v1/chat/completions",
        Model = "gpt-4o-mini",
        ApiVersion = "2024-10-21",
    };

    // ---- family resolution ----

    [TestMethod]
    public void ResolveFamily_MapsKnownProviders()
    {
        Assert.AreEqual(AiProviderFamily.OpenAi, ExternalAi.ResolveFamily("openai"));
        Assert.AreEqual(AiProviderFamily.OpenAi, ExternalAi.ResolveFamily("groq"));
        Assert.AreEqual(AiProviderFamily.AzureOpenAi, ExternalAi.ResolveFamily("azure"));
        Assert.AreEqual(AiProviderFamily.Anthropic, ExternalAi.ResolveFamily("anthropic"));
    }

    // ---- provider-specific validation ----

    [TestMethod]
    public void Validate_Heuristic_IsAlwaysValid()
    {
        Assert.IsNull(ExternalAi.Validate(new AiOptions { Provider = "heuristic" }));
    }

    [TestMethod]
    public void Validate_OpenAi_RequiresKeyAndEndpoint()
    {
        var missingKey = BaseOptions("openai");
        missingKey.ApiKey = "";
        Assert.IsNotNull(ExternalAi.Validate(missingKey));

        var missingEndpoint = BaseOptions("openai");
        missingEndpoint.Endpoint = "";
        Assert.IsNotNull(ExternalAi.Validate(missingEndpoint));

        Assert.IsNull(ExternalAi.Validate(BaseOptions("openai")));
    }

    [TestMethod]
    public void Validate_Azure_RequiresApiVersionAndDeployment()
    {
        var noVersion = BaseOptions("azure");
        noVersion.ApiVersion = "";
        Assert.IsNotNull(ExternalAi.Validate(noVersion));

        var noDeployment = BaseOptions("azure");
        noDeployment.Model = "";
        Assert.IsNotNull(ExternalAi.Validate(noDeployment));

        Assert.IsNull(ExternalAi.Validate(BaseOptions("azure")));
    }

    [TestMethod]
    public void Validate_Anthropic_ValidWithKeyAndEndpoint()
    {
        Assert.IsNull(ExternalAi.Validate(BaseOptions("anthropic")));
    }

    // ---- request building (provider-specific shapes) ----

    [TestMethod]
    public void BuildRequest_OpenAi_UsesBearerAndChatShape()
    {
        var prepared = ExternalAi.BuildRequest(BaseOptions("openai"), new AiRequest(Guid.NewGuid(), AiFeatures.Quiz, "Cardiology", null));
        Assert.IsTrue(prepared.Headers.ContainsKey("Authorization"));
        Assert.IsTrue(prepared.Body.Contains("\"messages\"", StringComparison.Ordinal));
        Assert.IsTrue(prepared.Body.Contains("\"model\"", StringComparison.Ordinal));
    }

    [TestMethod]
    public void BuildRequest_Azure_UsesDeploymentUrlAndApiKeyHeader()
    {
        var prepared = ExternalAi.BuildRequest(BaseOptions("azure"), new AiRequest(Guid.NewGuid(), AiFeatures.Quiz, "Cardiology", null));
        Assert.IsTrue(prepared.Url.Contains("/openai/deployments/gpt-4o-mini/chat/completions", StringComparison.Ordinal));
        Assert.IsTrue(prepared.Url.Contains("api-version=2024-10-21", StringComparison.Ordinal));
        Assert.IsTrue(prepared.Headers.ContainsKey("api-key"));
    }

    [TestMethod]
    public void BuildRequest_Anthropic_UsesApiKeyAndVersionHeaders()
    {
        var prepared = ExternalAi.BuildRequest(BaseOptions("anthropic"), new AiRequest(Guid.NewGuid(), AiFeatures.Quiz, "Cardiology", null));
        Assert.IsTrue(prepared.Headers.ContainsKey("x-api-key"));
        Assert.AreEqual("2023-06-01", prepared.Headers["anthropic-version"]);
        Assert.IsTrue(prepared.Body.Contains("\"system\"", StringComparison.Ordinal));
    }

    // ---- response parsing (provider-specific shapes) ----

    [TestMethod]
    public void ParseResponse_OpenAi_ExtractsTextAndUsage()
    {
        const string json = "{\"choices\":[{\"message\":{\"content\":\"Hello\"}}],\"usage\":{\"prompt_tokens\":10,\"completion_tokens\":5}}";
        var parsed = ExternalAi.ParseResponse(AiProviderFamily.OpenAi, json);
        Assert.IsNotNull(parsed);
        Assert.AreEqual("Hello", parsed!.Text);
        Assert.AreEqual(10, parsed.TokensIn);
        Assert.AreEqual(5, parsed.TokensOut);
    }

    [TestMethod]
    public void ParseResponse_Anthropic_ExtractsTextAndUsage()
    {
        const string json = "{\"content\":[{\"type\":\"text\",\"text\":\"Hi\"}],\"usage\":{\"input_tokens\":7,\"output_tokens\":3}}";
        var parsed = ExternalAi.ParseResponse(AiProviderFamily.Anthropic, json);
        Assert.IsNotNull(parsed);
        Assert.AreEqual("Hi", parsed!.Text);
        Assert.AreEqual(7, parsed.TokensIn);
        Assert.AreEqual(3, parsed.TokensOut);
    }

    [TestMethod]
    public void ParseResponse_EmptyText_ReturnsNull()
    {
        Assert.IsNull(ExternalAi.ParseResponse(AiProviderFamily.OpenAi, "{\"choices\":[{\"message\":{\"content\":\"\"}}]}"));
    }
}