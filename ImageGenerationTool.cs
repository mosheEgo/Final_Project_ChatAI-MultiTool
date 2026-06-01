using OpenAI.Images;

public class ImageGenerationTool
{
    private ImageClient? _client;

    private ImageClient Client
    {
        get
        {
            if (_client == null)
            {
                var key = Environment.GetEnvironmentVariable("OPENAI_API_KEY")
                    ?? throw new InvalidOperationException("Missing environment variable: OPENAI_API_KEY");
                _client = new ImageClient("dall-e-3", key);
            }
            return _client;
        }
    }

    public async Task<string> GenerateAsync(string prompt)
    {
        var options = new ImageGenerationOptions
        {
            ResponseFormat = GeneratedImageFormat.Bytes,
            Size = GeneratedImageSize.W1024xH1024
        };
        var result = await Client.GenerateImageAsync(prompt, options);
        return Convert.ToBase64String(result.Value.ImageBytes.ToArray());
    }
}
