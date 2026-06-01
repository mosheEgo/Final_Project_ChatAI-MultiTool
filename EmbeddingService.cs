using OpenAI.Embeddings;

public class EmbeddingService
{
    private EmbeddingClient? _client;

    private EmbeddingClient Client
    {
        get
        {
            if (_client == null)
            {
                var key = Environment.GetEnvironmentVariable("OPENAI_API_KEY")
                    ?? throw new InvalidOperationException("Missing environment variable: OPENAI_API_KEY");
                _client = new EmbeddingClient("text-embedding-3-small", key);
            }
            return _client;
        }
    }

    public async Task<float[]> GetEmbeddingAsync(string text)
    {
        var result = await Client.GenerateEmbeddingAsync(text);
        return result.Value.ToFloats().ToArray();
    }

    public static float CosineSimilarity(float[] a, float[] b)
    {
        float dot = 0f, magA = 0f, magB = 0f;
        int len = Math.Min(a.Length, b.Length);
        for (int i = 0; i < len; i++)
        {
            dot  += a[i] * b[i];
            magA += a[i] * a[i];
            magB += b[i] * b[i];
        }
        float denom = MathF.Sqrt(magA) * MathF.Sqrt(magB);
        return denom < 1e-8f ? 0f : dot / denom;
    }
}
