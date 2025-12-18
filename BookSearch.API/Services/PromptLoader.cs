using System.Text.RegularExpressions;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace BookSearch.Services;

/// <summary>
/// Service for loading and processing prompt templates from YAML files
/// </summary>
public class PromptLoader
{
    private readonly string _pluginsPath;
    private readonly IDeserializer _yamlDeserializer;
    private readonly Dictionary<string, PromptTemplate> _cachedPrompts;

    public PromptLoader(string? pluginsPath = null)
    {
        // Default to Plugins directory in the executing assembly's location
        _pluginsPath = pluginsPath ?? Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory,
            "Plugins");

        _yamlDeserializer = new DeserializerBuilder()
            .WithNamingConvention(CamelCaseNamingConvention.Instance)
            .Build();

        _cachedPrompts = new Dictionary<string, PromptTemplate>();
    }

    /// <summary>
    /// Loads a prompt template from a YAML file
    /// </summary>
    public PromptTemplate LoadPrompt(string promptName)
    {
        // Check cache first
        if (_cachedPrompts.TryGetValue(promptName, out var cachedPrompt))
        {
            return cachedPrompt;
        }

        var filePath = Path.Combine(_pluginsPath, $"{promptName}.yaml");

        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"Prompt file not found: {filePath}");
        }

        var yamlContent = File.ReadAllText(filePath);
        var template = _yamlDeserializer.Deserialize<PromptTemplate>(yamlContent);

        // Cache the template
        _cachedPrompts[promptName] = template;

        return template;
    }

    /// <summary>
    /// Loads a prompt and substitutes variables
    /// </summary>
    public string RenderPrompt(string promptName, Dictionary<string, string> variables)
    {
        var template = LoadPrompt(promptName);
        return template.Render(variables);
    }

    /// <summary>
    /// Clears the prompt cache (useful for development/testing)
    /// </summary>
    public void ClearCache()
    {
        _cachedPrompts.Clear();
    }
}

/// <summary>
/// Represents a prompt template loaded from YAML
/// </summary>
public class PromptTemplate
{
    public string Description { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string Prompt { get; set; } = string.Empty;
    public List<PromptVariable> Variables { get; set; } = new();

    /// <summary>
    /// Renders the prompt by substituting variables
    /// </summary>
    public string Render(Dictionary<string, string> variables)
    {
        var rendered = Prompt;

        // Validate required variables
        foreach (var variable in Variables.Where(v => v.Required))
        {
            if (!variables.ContainsKey(variable.Name))
            {
                throw new ArgumentException($"Required variable '{variable.Name}' not provided");
            }
        }

        // Substitute variables using {{variableName}} syntax
        foreach (var kvp in variables)
        {
            var pattern = $"{{{{{kvp.Key}}}}}";
            rendered = rendered.Replace(pattern, kvp.Value);
        }

        return rendered;
    }
}

/// <summary>
/// Represents a variable in a prompt template
/// </summary>
public class PromptVariable
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool Required { get; set; } = true;
}