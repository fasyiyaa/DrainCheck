using System.Net.Http.Json;
using System.Text.Json;

namespace DrainCheck.Services;

public class GeminiAssistantService
{
    private readonly HttpClient _httpClient = new();

    public async Task<string> AskGeminiAsync(string question, string sensorContext)
    {
        string apiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY") ?? "";

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return "API key Gemini belum terbaca. Pastikan environment variable GEMINI_API_KEY sudah diatur.";
        }

        string url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent?key={apiKey}";

        string prompt =
            "Kamu adalah AI Assistant untuk aplikasi DrainCheck.\n" +
            "DrainCheck adalah aplikasi monitoring drainase yang membaca data sensor dan membantu menganalisis risiko kondisi drainase.\n\n" +
            "Konteks data sensor dan hasil analisis saat ini:\n" +
            sensorContext + "\n\n" +
            "Pertanyaan pengguna:\n" +
            question;

        var requestBody = new
        {
            contents = new[]
            {
                new
                {
                    parts = new[]
                    {
                        new
                        {
                            text = prompt
                        }
                    }
                }
            }
        };

        try
        {
            HttpResponseMessage response = await _httpClient.PostAsJsonAsync(url, requestBody);

            if (!response.IsSuccessStatusCode)
            {
                if ((int)response.StatusCode == 503)
                {
                    return "AI Assistant sedang penuh atau sibuk. Coba kirim pertanyaan lagi beberapa saat lagi.";
                }

                return "AI Assistant belum bisa menjawab sekarang. Periksa koneksi internet atau API key Gemini.";
            }

            string json = await response.Content.ReadAsStringAsync();

            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;

            if (root.TryGetProperty("candidates", out JsonElement candidatesElement) &&
                candidatesElement.ValueKind == JsonValueKind.Array &&
                candidatesElement.GetArrayLength() > 0)
            {
                JsonElement firstCandidate = candidatesElement[0];

                if (firstCandidate.TryGetProperty("content", out JsonElement contentElement) &&
                    contentElement.TryGetProperty("parts", out JsonElement partsElement) &&
                    partsElement.ValueKind == JsonValueKind.Array &&
                    partsElement.GetArrayLength() > 0)
                {
                    JsonElement firstPart = partsElement[0];

                    if (firstPart.TryGetProperty("text", out JsonElement textElement))
                    {
                        string answer = textElement.GetString() ?? "";
                        return answer.Trim();
                    }
                }
            }

            return "AI Assistant tidak menerima jawaban yang valid dari Gemini.";
        }
        catch (TaskCanceledException)
        {
            return "AI Assistant terlalu lama merespons. Coba kirim pertanyaan lagi.";
        }
        catch (HttpRequestException)
        {
            return "AI Assistant belum bisa terhubung ke internet atau server Gemini.";
        }
        catch
        {
            return "AI Assistant mengalami kendala. Coba kirim pertanyaan lagi beberapa saat lagi.";
        }
    }
}