using System.Text.Json;
using Microsoft.Extensions.Options;
using AlphaMedicalAcademy.Server.Configuration;

namespace AlphaMedicalAcademy.Server.Services.Ai;

// Configured external AI provider supporting OpenAI, Azure OpenAI, and Anthropic.
// API keys stay server-side (configuration only). Network/parsing failures surface as
// AiUnavailableException. Output is always labeled AI-assisted and flagged for expert review.
public sealed class ConfiguredAiProvider : IAiProvider
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly AiOptions _options;

    public ConfiguredAiProvider(IHttpClientFactory httpClientFactory, IOptions<AiOptions> options)
    {
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
    }

    public string Name => string.IsNullOrWhiteSpace(_options.Provider) ? "openai" : _options.Provider;

    public async Task<AiResult> GenerateAsync(AiRequest request, CancellationToken cancellationToken)
    {
        var validationError = ExternalAi.Validate(_options);
        if (validationError is not null)
            throw new AiUnavailableException(validationError);

        var prepared = ExternalAi.BuildRequest(_options, request);
        var family = ExternalAi.ResolveFamily(_options.Provider);

        var client = _httpClientFactory.CreateClient("ai");
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, prepared.Url);
        foreach (var (name, value) in prepared.Headers)
            httpRequest.Headers.TryAddWithoutValidation(name, value);
        httpRequest.Content = new StringContent(prepared.Body, System.Text.Encoding.UTF8, "application/json");

        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(httpRequest, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            throw new AiUnavailableException("The external AI provider could not be reached.", exception);
        }

        if (!response.IsSuccessStatusCode)
        {
            var status = (int)response.StatusCode;
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new AiUnavailableException($"The external AI provider returned HTTP {status}. {Truncate(body, 300)}");
        }

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        ExternalAi.ParsedResponse? parsed;
        try
        {
            parsed = ExternalAi.ParseResponse(family, json);
        }
        catch (JsonException exception)
        {
            throw new AiUnavailableException("The external AI provider returned an unreadable response.", exception);
        }

        if (parsed is null)
            throw new AiUnavailableException("The external AI provider returned an empty response.");

        return new AiResult(parsed.Text, Name, AiAssisted: true, RequiresExpertReview: true, ExternalAi.Disclaimer, parsed.TokensIn, parsed.TokensOut);
    }

    private static string Truncate(string value, int max)
        => value.Length <= max ? value : value[..max];
}