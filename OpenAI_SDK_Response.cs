#pragma warning disable OPENAI001
using OpenAI.Responses;
using System.Text;
using System.Text.Json;

public class OpenAI_SDK_Response
{
    // Marker prefix yielded inside CallStream to signal a generated image (base64 PNG).
    public const string ImageMarker = "\x00IMG\x00";

    private readonly ResponsesClient GPTModel;
    private readonly List<ResponseItem> history = new();
    private readonly CreateResponseOptions config;
    private readonly DateTimeTools? _tools;
    private readonly KnowledgeBase? _knowledgeBase;
    private readonly ImageGenerationTool _imageTool = new();

    public OpenAI_SDK_Response(
        string model,
        string? systemPrompt = null,
        DateTimeTools? tools = null,
        KnowledgeBase? knowledgeBase = null)
    {
        string? openAIKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY");
        if (string.IsNullOrWhiteSpace(openAIKey))
            throw new InvalidOperationException("Missing environment variable: OPENAI_API_KEY");

        GPTModel = new ResponsesClient(openAIKey);

        config = new CreateResponseOptions
        {
            Model = model,
            TruncationMode = ResponseTruncationMode.Auto,
            EndUserId = "user-1234"
        };

        bool isGpt5 = model.StartsWith("gpt-5", StringComparison.OrdinalIgnoreCase);
        if (isGpt5)
        {
            config.ReasoningOptions = new ResponseReasoningOptions
            {
                ReasoningEffortLevel = ResponseReasoningEffortLevel.Medium,
                ReasoningSummaryVerbosity = ResponseReasoningSummaryVerbosity.Auto
            };
        }
        else
        {
            config.Temperature = 0.7f;
            config.TopP = 0.95f;
        }

        if (!string.IsNullOrEmpty(systemPrompt))
            config.Instructions = systemPrompt;

        _tools = tools;
        _knowledgeBase = knowledgeBase;

        var noParams = BinaryData.FromString(
            """{"type":"object","properties":{},"required":[],"additionalProperties":false}""");

        if (tools != null)
        {
            config.Tools.Add(ResponseTool.CreateFunctionTool("GetDate", noParams, true, "Get today's date"));
            config.Tools.Add(ResponseTool.CreateFunctionTool("GetTime", noParams, true, "Get the current time"));
        }

        // Image generation — client-side function tool backed by DALL·E 3
        var imgSchema = BinaryData.FromString("""
            {
              "type": "object",
              "properties": {
                "prompt": {
                  "type": "string",
                  "description": "Detailed description of the image to generate"
                }
              },
              "required": ["prompt"],
              "additionalProperties": false
            }
            """);
        config.Tools.Add(ResponseTool.CreateFunctionTool(
            "GenerateImage", imgSchema, true,
            "Generate an image from a text description. Call this when the user asks to draw, create, or generate an image."));

        // RAG — semantic search over loaded documents
        var searchSchema = BinaryData.FromString("""
            {
              "type": "object",
              "properties": {
                "query": {
                  "type": "string",
                  "description": "The search query to retrieve relevant information from loaded documents"
                }
              },
              "required": ["query"],
              "additionalProperties": false
            }
            """);
        config.Tools.Add(ResponseTool.CreateFunctionTool(
            "SearchKnowledge", searchSchema, true,
            "Search documents loaded by the user. Use this when asked about a loaded document or when the user wants information that might be in a document they uploaded."));
    }

    public async Task<string> Call(string userMessage)
    {
        history.Add(ResponseItem.CreateUserMessageItem(userMessage));

        config.InputItems.Clear();
        foreach (var item in history)
            config.InputItems.Add(item);

        ResponseResult response = await GPTModel.CreateResponseAsync(config);

        foreach (var item in response.OutputItems)
            history.Add(item);

        return response.GetOutputText() ?? string.Empty;
    }

    public async IAsyncEnumerable<string> CallStream(string userMessage)
    {
        history.Add(ResponseItem.CreateUserMessageItem(userMessage));

        // All requests use the tool loop (image gen + optional datetime + knowledge search)
        config.StreamingEnabled = false;
        const int maxSteps = 6;

        for (int step = 0; step < maxSteps; step++)
        {
            config.InputItems.Clear();
            foreach (var item in history)
                config.InputItems.Add(item);

            var response = (await GPTModel.CreateResponseAsync(config)).Value;

            foreach (var item in response.OutputItems)
                history.Add(item);

            var toolCalls = response.OutputItems.OfType<FunctionCallResponseItem>().ToList();

            if (toolCalls.Count == 0)
            {
                var text = response.GetOutputText() ?? string.Empty;
                if (!string.IsNullOrEmpty(text))
                    yield return text;
                yield break;
            }

            foreach (var tc in toolCalls)
            {
                var result = await ExecuteToolAsync(tc);

                // Image: yield the marker and give the model a success message
                if (result.StartsWith(ImageMarker))
                {
                    yield return result;
                    history.Add(ResponseItem.CreateFunctionCallOutputItem(tc.CallId, "Image generated successfully."));
                }
                else
                {
                    history.Add(ResponseItem.CreateFunctionCallOutputItem(tc.CallId, result));
                }
            }
        }
    }

    private async Task<string> ExecuteToolAsync(FunctionCallResponseItem tc)
    {
        switch (tc.FunctionName)
        {
            case "GetDate":
            case "GetTime":
                return _tools?.Execute(tc.FunctionName) ?? $"Tool {tc.FunctionName} not available.";

            case "GenerateImage":
            {
                var prompt = ExtractArg(tc.FunctionArguments, "prompt");
                var b64 = await _imageTool.GenerateAsync(prompt);
                return ImageMarker + b64;
            }

            case "SearchKnowledge":
            {
                if (_knowledgeBase == null) return "Knowledge base is not available.";
                var query = ExtractArg(tc.FunctionArguments, "query");
                return await _knowledgeBase.SearchAsync(query);
            }

            default:
                return $"Unknown tool: {tc.FunctionName}";
        }
    }

    private static string ExtractArg(BinaryData json, string key)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.TryGetProperty(key, out var val)
                ? val.GetString() ?? string.Empty
                : string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }

    public void ClearHistory()
    {
        history.Clear();
        config.InputItems.Clear();
    }
}
