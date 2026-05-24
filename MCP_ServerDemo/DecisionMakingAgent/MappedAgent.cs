using MCP_ServerDemo.MCPTool;
using Microsoft.SemanticKernel;
using ModelContextProtocol.Server;
using System.ComponentModel;
using System.Reflection;
using System.Text.RegularExpressions;

namespace MCP_ServerDemo.DecisionMakingAgent
{

    public static class MappedAgent
    {
        private static readonly List<ToolMetadata> _toolMetadata = new();
        private static Kernel? _kernel;
        private static readonly Regex NumberRegex = new(@"\d+", RegexOptions.Compiled);

        /// <summary>
        /// Initialize the agent with a Semantic Kernel instance
        /// </summary>
        public static void Init(Kernel kernel)
        {
            _kernel = kernel ?? throw new ArgumentNullException(nameof(kernel));
            BuildToolCache();
        }

        /// <summary>
        /// Build and cache tool metadata from MCPResponse class
        /// </summary>
        private static void BuildToolCache()
        {
            _toolMetadata.Clear();
            var methods = typeof(MCPResponse).GetMethods(
                BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance | BindingFlags.IgnoreCase);

            foreach (var method in methods)
            {
                var toolAttr = method.GetCustomAttribute<McpServerToolAttribute>();
                var descAttr = method.GetCustomAttribute<DescriptionAttribute>();

                if (toolAttr != null && descAttr != null)
                {
                    var keywords = descAttr.Description
                        .ToLowerInvariant()
                        .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                        .ToList();

                    _toolMetadata.Add(new ToolMetadata
                    {
                        Method = method,
                        Keywords = keywords,
                        Description = descAttr.Description,
                        ParameterCount = method.GetParameters().Length
                    });
                }
            }
        }

        /// <summary>
        /// Route a user query to the most appropriate tool or LLM
        /// </summary>
        public static async Task<string> RouteQueryAsync(string prompt)
        {
            if (string.IsNullOrWhiteSpace(prompt))
                throw new ArgumentException("Prompt cannot be empty", nameof(prompt));

            var promptLower = prompt.ToLowerInvariant();
            var bestTool = FindBestMatchingTool(promptLower);

            // If a tool matches, use it
            if (bestTool != null)
            {
                return await ExecuteToolAsync(bestTool, prompt);
            }

            // Fallback to LLM if no tool matches
            return await FallbackToLlmAsync(prompt);
        }

        /// <summary>
        /// Find the tool with the highest keyword match score using operation-aware matching
        /// </summary>
        private static ToolMetadata? FindBestMatchingTool(string promptLower)
        {
            ToolMetadata? bestTool = null;
            double bestScore = 0;
            const double MINIMUM_SCORE_THRESHOLD = 10; // Require confident match
            var promptWords = promptLower.Split(new[] { ' ', ',', '.', '?', '!', '\t', '\n' }, StringSplitOptions.RemoveEmptyEntries);

            // Define operation-specific keyword groups to prevent false matches
            var operationGroups = new Dictionary<string, string[]>
            {
                { "addition", new[] { "add", "addition", "plus", "sum" } },
                { "subtraction", new[] { "subtract", "subtraction", "minus", "difference" } },
                { "multiplication", new[] { "multiply", "multiplication", "times", "product" } },
                { "division", new[] { "divide", "division", "quotient" } },
                { "weather", new[] { "weather", "forecast", "temperature" } },
                { "datetime", new[] { "date", "time", "current", "now" } }
            };

            // Detect if prompt explicitly requests a specific operation
            string? requestedOperation = null;
            foreach (var opGroup in operationGroups)
            {
                foreach (var keyword in opGroup.Value)
                {
                    if (promptWords.Contains(keyword) || promptLower.Contains(keyword))
                    {
                        requestedOperation = opGroup.Key;
                        break;
                    }
                }
                if (requestedOperation != null) break;
            }

            foreach (var tool in _toolMetadata)
            {
                double score = 0;

                // If operation is explicitly requested, check if tool matches it
                if (requestedOperation != null)
                {
                    var requestedOpKeywords = operationGroups[requestedOperation];
                    bool toolHasRequestedOperation = requestedOpKeywords.Any(k => tool.Description.ToLowerInvariant().Contains(k));

                    if (!toolHasRequestedOperation)
                    {
                        // Strongly penalize mismatched operations
                        score = -50;
                    }
                }

                // Score based on keyword matches (with higher weight for operation keywords)
                if (score >= 0)
                {
                    foreach (var keyword in tool.Keywords)
                    {
                        if (promptWords.Contains(keyword))
                        {
                            // Check if this is an operation keyword
                            bool isOperationKeyword = operationGroups.Values.Any(ops => ops.Contains(keyword));
                            score += isOperationKeyword ? 15 : 10;
                        }
                    }
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    bestTool = tool;
                }
            }

            // Return tool only if it meets minimum confidence threshold
            return bestScore >= MINIMUM_SCORE_THRESHOLD ? bestTool : null;
        }

        /// <summary>
        /// Execute a matched tool with appropriate parameters
        /// </summary>
        private static async Task<string> ExecuteToolAsync(ToolMetadata tool, string prompt)
        {
            try
            {
                object?[] parameters = tool.ParameterCount switch
                {
                    0 => Array.Empty<object>(),
                    1 => new object?[] { prompt },
                    _ => ExtractNumberParameters(prompt)
                };

                var result = tool.Method.Invoke(null, parameters);
                return await UnwrapTaskResult(result);
            }
            catch (TargetInvocationException ex)
            {
                throw ex.InnerException ?? ex;
            }
        }

        /// <summary>
        /// Extract numeric parameters from prompt using compiled regex
        /// </summary>
        private static object?[] ExtractNumberParameters(string prompt)
        {
            var numbers = NumberRegex.Matches(prompt)
                .Select(m => int.Parse(m.Value))
                .ToList();

            return numbers.Count >= 2
                ? new object?[] { numbers[0], numbers[1] }
                : Array.Empty<object>();
        }

        /// <summary>
        /// Unwrap Task results to get actual values
        /// </summary>
        private static async Task<string> UnwrapTaskResult(object? result)
        {
            if (result == null)
                return string.Empty;

            if (result is Task<string> taskString)
                return await taskString;

            if (result is Task task)
            {
                await task;
                var property = task.GetType().GetProperty("Result");
                return property?.GetValue(task)?.ToString() ?? string.Empty;
            }

            return result.ToString() ?? string.Empty;
        }

        /// <summary>
        /// Fallback to Semantic Kernel LLM for unmatched queries
        /// </summary>
        private static async Task<string> FallbackToLlmAsync(string prompt)
        {
            if (_kernel == null)
                return "No matching tool found and kernel is not initialized.";

            try
            {
                var result = await _kernel.InvokePromptAsync(prompt);
                return result.ToString();
            }
            catch (Exception ex)
            {
                return $"Error invoking LLM: {ex.Message}";
            }
        }

        /// <summary>
        /// Metadata for cached tool information
        /// </summary>
        private class ToolMetadata
        {
            public required MethodInfo Method { get; init; }
            public required List<string> Keywords { get; init; }
            public required string Description { get; init; }
            public required int ParameterCount { get; init; }
        }
    }
}
