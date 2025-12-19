using System.Text.Json;
using BookSearch.Domain.DTOs;
using BookSearch.Services.Interfaces;
using Microsoft.Extensions.Logging;
using Google.GenAI;
using Google.GenAI.Types;
using Microsoft.Extensions.Configuration;

namespace BookSearch.Services;

/// <summary>
/// Service for AI-powered query extraction and analysis using Gemini
/// </summary>
public class GeminiAiService : IAiService
{
    private readonly ILogger<GeminiAiService> _logger;
    private readonly Client _client;
    private readonly string _model;
    private readonly PromptLoader _promptLoader;

    public GeminiAiService(
        ILogger<GeminiAiService> logger,
        IConfiguration configuration)
    {
        _logger = logger;

        var apiKey = configuration["Gemini:ApiKey"] ?? throw new ArgumentNullException("Gemini api key must be specified");
        _model = configuration["Gemini:Model"] ?? throw new ArgumentNullException("Gemini model must be specified");

        // Initialize Gemini client with API key
        _client = new Client(apiKey: apiKey);
        _promptLoader = new PromptLoader();
    }

    /// <summary>
    /// Extracts structured information (title, author, keywords) from a user query
    /// </summary>
    public async Task<ExtractedQueryInfo> ExtractQueryInformationAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Extracting query information from: {Query}", query);

            // Load and render the extraction prompt
            var prompt = _promptLoader.RenderPrompt("extraction", new Dictionary<string, string>
            {
                { "query", query }
            });

            var response = await _client.Models.GenerateContentAsync(
                model: _model,
                contents: prompt
            );

            var responseText = response.Candidates?[0]?.Content?.Parts?[0]?.Text?.Trim() ?? "";

            // Clean up response (remove markdown code blocks if present)
            responseText = responseText.Replace("```json", "").Replace("```", "").Trim();

            _logger.LogDebug("Gemini extraction response: {Response}", responseText);

            // Parse the JSON response
            var extractedInfo = JsonSerializer.Deserialize<ExtractedQueryInfo>(responseText, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            }) ?? new ExtractedQueryInfo();

            _logger.LogInformation(
                "Extracted - Title: {Title}, Author: {Author}, Keywords: {Keywords}",
                extractedInfo.Title ?? "none",
                extractedInfo.Author ?? "none",
                string.Join(", ", extractedInfo.Keywords));

            return extractedInfo;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting query information");

            // Return empty extraction rather than failing completely
            return new ExtractedQueryInfo
            {
                Title = null,
                Author = null,
                Keywords = new List<string>()
            };
        }
    }

    /// <summary>
    /// Generates a human-readable explanation for why a book matched the query
    /// </summary>
    public async Task<string> GenerateMatchExplanationAsync(
        string query,
        string bookTitle,
        string bookAuthor,
        string matchType,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Generating match explanation for book: {Title} by {Author}",
                bookTitle,
                bookAuthor);

            // Load and render the explanation prompt
            var prompt = _promptLoader.RenderPrompt("explanation", new Dictionary<string, string>
            {
                { "query", query },
                { "bookTitle", bookTitle },
                { "bookAuthor", bookAuthor },
                { "matchType", matchType }
            });

            var response = await _client.Models.GenerateContentAsync(
                model: _model,
                contents: prompt
            );

            var explanation = response.Candidates?[0]?.Content?.Parts?[0]?.Text?.Trim()
                ?? $"Matched based on {matchType}.";

            _logger.LogDebug("Generated explanation: {Explanation}", explanation);

            return explanation;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating match explanation");
            // Return a fallback explanation rather than throwing
            return $"This book matches your search based on {matchType}.";
        }
    }

    /// <summary>
    /// Re-ranks a list of book candidates based on relevance to the original query
    /// </summary>
    public async Task<List<BookMatch>> RerankCandidatesAsync(
        string query,
        List<BookMatch> candidates,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Re-ranking {Count} candidates", candidates.Count);

            if (candidates.Count <= 1)
            {
                // No need to re-rank with only one candidate
                if (candidates.Count == 1)
                    candidates[0].Rank = 1;
                return candidates;
            }

            // Create a list of books for the AI to rank
            var booksList = string.Join("\n", candidates.Select((c, i) =>
                $"{i + 1}. \"{c.Title}\" by {c.Author} ({c.FirstPublishYear?.ToString() ?? "year unknown"})"));

            // Load and render the reranking prompt
            var prompt = _promptLoader.RenderPrompt("reranking", new Dictionary<string, string>
            {
                { "query", query },
                { "booksList", booksList },
                { "count", candidates.Count.ToString() }
            });

            var response = await _client.Models.GenerateContentAsync(
                model: _model,
                contents: prompt
            );

            var responseText = response.Candidates?[0]?.Content?.Parts?[0]?.Text?.Trim() ?? "";

            // Clean up response
            responseText = responseText.Replace("```json", "").Replace("```", "").Trim();

            _logger.LogDebug("Gemini re-ranking response: {Response}", responseText);

            // Parse the ranking array
            var ranking = JsonSerializer.Deserialize<List<int>>(responseText);

            if (ranking != null && ranking.Count == candidates.Count)
            {
                // Reorder candidates based on AI ranking
                var rerankedCandidates = new List<BookMatch>();

                foreach (var originalIndex in ranking)
                {
                    if (originalIndex >= 1 && originalIndex <= candidates.Count)
                    {
                        var candidate = candidates[originalIndex - 1];
                        rerankedCandidates.Add(candidate);
                    }
                }

                // Update ranks
                for (int i = 0; i < rerankedCandidates.Count; i++)
                {
                    rerankedCandidates[i].Rank = i + 1;
                }

                _logger.LogInformation("Successfully re-ranked candidates using AI");
                return rerankedCandidates;
            }
            else
            {
                _logger.LogWarning("AI ranking was invalid, keeping original order");
                // Keep original order if AI response is invalid
                for (int i = 0; i < candidates.Count; i++)
                {
                    candidates[i].Rank = i + 1;
                }
                return candidates;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error re-ranking candidates");

            // Return original order if re-ranking fails
            for (int i = 0; i < candidates.Count; i++)
            {
                candidates[i].Rank = i + 1;
            }
            return candidates;
        }
    }
}
