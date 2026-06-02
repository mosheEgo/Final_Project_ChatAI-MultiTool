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
                _client = new ImageClient("gpt-image-1", key);
            }
            return _client;
        }
    }

    public async Task<string> GenerateAsync(string prompt)
    {
        var options = new ImageGenerationOptions
        {
            Size = GeneratedImageSize.W1024xH1024
        };
        var result = await Client.GenerateImageAsync(prompt, options);
        var img = result.Value;

        // gpt-image-1 returns bytes directly
        var imgBytes = img.ImageBytes?.ToArray();
        if (imgBytes is { Length: > 0 })
            return Convert.ToBase64String(imgBytes);

        // fallback: download from URL
        using var http = new HttpClient();
        var downloaded = await http.GetByteArrayAsync(img.ImageUri);
        return Convert.ToBase64String(downloaded);
    }
}
