using System.Text;

public class KnowledgeBase
{
    private readonly EmbeddingService _embeddings = new();
    private readonly List<(string Chunk, float[] Embedding)> _store = new();

    public int ChunkCount => _store.Count;

    public async Task AddDocumentAsync(string text)
    {
        foreach (var chunk in ChunkText(text, 600))
        {
            if (string.IsNullOrWhiteSpace(chunk)) continue;
            var embedding = await _embeddings.GetEmbeddingAsync(chunk);
            _store.Add((chunk, embedding));
        }
    }

    public async Task<string> SearchAsync(string query, int topK = 3)
    {
        if (_store.Count == 0)
            return "No documents have been loaded into the knowledge base.";

        var qEmbed = await _embeddings.GetEmbeddingAsync(query);

        var hits = _store
            .Select(e => (e.Chunk, Score: EmbeddingService.CosineSimilarity(qEmbed, e.Embedding)))
            .OrderByDescending(x => x.Score)
            .Take(topK)
            .Select(x => x.Chunk);

        return string.Join("\n\n---\n\n", hits);
    }

    public void Clear() => _store.Clear();

    private static IEnumerable<string> ChunkText(string text, int maxLen)
    {
        var paragraphs = text.Split(
            new[] { "\r\n\r\n", "\n\n" },
            StringSplitOptions.RemoveEmptyEntries);

        var sb = new StringBuilder();
        foreach (var para in paragraphs)
        {
            if (sb.Length > 0 && sb.Length + para.Length > maxLen)
            {
                yield return sb.ToString().Trim();
                sb.Clear();
            }
            sb.AppendLine(para);
        }
        if (sb.Length > 0)
            yield return sb.ToString().Trim();
    }
}
