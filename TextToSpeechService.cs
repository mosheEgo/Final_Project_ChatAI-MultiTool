using OpenAI.Audio;

public class TextToSpeechService
{
    private AudioClient? _client;

    private AudioClient Client
    {
        get
        {
            if (_client == null)
            {
                var key = Environment.GetEnvironmentVariable("OPENAI_API_KEY")
                    ?? throw new InvalidOperationException("Missing environment variable: OPENAI_API_KEY");
                _client = new AudioClient("tts-1", key);
            }
            return _client;
        }
    }

    public async Task SpeakAsync(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;

        var result = await Client.GenerateSpeechAsync(text, GeneratedSpeechVoice.Alloy);
        var tempFile = Path.Combine(Path.GetTempPath(), "chat_tts_output.mp3");
        await File.WriteAllBytesAsync(tempFile, result.Value.ToArray());

        var psi = new System.Diagnostics.ProcessStartInfo(tempFile) { UseShellExecute = true };
        System.Diagnostics.Process.Start(psi);
    }
}
