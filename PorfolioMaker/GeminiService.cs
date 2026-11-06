using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace PorfolioMaker;

public static class GeminiService
{
    // Model ke naam badalte rehte hain. 404 aaye to AI Studio mein current naam dekh lo.
    static readonly string[] Models =
    {
        "gemini-3.5-flash",
        "gemini-2.5-flash",
        "gemini-3-flash-preview"
    };

    const int AttemptsPerModel = 2;

    static readonly HttpClient client = new HttpClient
    {
        Timeout = TimeSpan.FromMinutes(5) // React/3D ka output lamba hota hai
    };

    public static async Task<Dictionary<string, string>> GeneratePortfolioAsync(
        string resumeText, PortfolioOptions options, Action<string>? onStatus = null)
    {
        string apiKey = Secrets.GeminiApiKey;
        if (string.IsNullOrWhiteSpace(apiKey) || apiKey.StartsWith("YAHAN"))
        {
            throw new Exception("Please add your Gemini API key in Secrets.cs");
        }

        string prompt = PromptBuilder.Build(resumeText, options);

        var body = new
        {
            contents = new[]
            {
                new { parts = new[] { new { text = prompt } } }
            },
            // Lamba code kat na jaye, is liye output ki limit barha di
            generationConfig = new { maxOutputTokens = 30000 }
        };
        string json = JsonSerializer.Serialize(body);

        string lastError = "";

        foreach (string model in Models)
        {
            string url = "https://generativelanguage.googleapis.com/v1beta/models/" + model + ":generateContent";

            for (int attempt = 1; attempt <= AttemptsPerModel; attempt++)
            {
                bool firstTry = (model == Models[0] && attempt == 1);
                onStatus?.Invoke(firstTry ? "Designing your portfolio with AI..." : "Server is busy, trying again...");

                try
                {
                    using var request = new HttpRequestMessage(HttpMethod.Post, url);
                    request.Headers.Add("x-goog-api-key", apiKey);
                    request.Content = new StringContent(json, Encoding.UTF8, "application/json");

                    using var response = await client.SendAsync(request);
                    string responseText = await response.Content.ReadAsStringAsync();

                    if (response.IsSuccessStatusCode)
                    {
                        return ParseFiles(responseText);
                    }

                    int code = (int)response.StatusCode;
                    lastError = "[" + model + "] API error " + code + ":\n" + responseText;

                    // Key ya request ghalat: dobara try ka faida nahi
                    if (code == 400 || code == 401 || code == 403)
                    {
                        throw new Exception(lastError);
                    }

                    // Model ka naam nahi mila: agle model par jao
                    if (code == 404) break;

                    // 429, 500, 503, 504: thora ruk ke dobara
                }
                catch (HttpRequestException ex)
                {
                    lastError = "[" + model + "] Network error: " + ex.Message;
                }
                catch (TaskCanceledException)
                {
                    lastError = "[" + model + "] Request timed out.";
                }

                await Task.Delay(attempt * 3000);
            }
        }

        throw new Exception("All AI models are busy right now. Please try again in a few minutes.\n\n" + lastError);
    }

    static Dictionary<string, string> ParseFiles(string responseText)
    {
        using var doc = JsonDocument.Parse(responseText);

        if (!doc.RootElement.TryGetProperty("candidates", out var candidates) || candidates.GetArrayLength() == 0)
        {
            throw new Exception("The AI returned no result. Please try again.");
        }

        var candidate = candidates[0];

        if (candidate.TryGetProperty("finishReason", out var reason) && reason.GetString() == "MAX_TOKENS")
        {
            throw new Exception("The generated website was too long and got cut off. Please try again, or choose a simpler option.");
        }

        var parts = candidate.GetProperty("content").GetProperty("parts");
        StringBuilder sb = new StringBuilder();
        foreach (var part in parts.EnumerateArray())
        {
            if (part.TryGetProperty("text", out var t))
            {
                sb.Append(t.GetString());
            }
        }
        string text = sb.ToString();

        var files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        var matches = Regex.Matches(text,
            @"=====FILE:\s*(?<name>[^\r\n=]+?)\s*=====\r?\n(?<body>.*?)(?=\r?\n=====FILE:|\r?\n=====END=====|\z)",
            RegexOptions.Singleline);

        foreach (Match m in matches)
        {
            // GetFileName: AI ne folder path likha ho to bhi sirf file ka naam rakho (security)
            string name = Path.GetFileName(m.Groups["name"].Value.Trim());
            string content = CleanCode(m.Groups["body"].Value);

            if (name.Length > 0 && content.Length > 0)
            {
                files[name] = content;
            }
        }

        // AI ne format na follow kiya ho to poora text index.html maan lo
        if (files.Count == 0)
        {
            files["index.html"] = CleanCode(text);
        }

        if (!files.ContainsKey("index.html"))
        {
            string? anyHtml = files.Keys.FirstOrDefault(k => k.EndsWith(".html", StringComparison.OrdinalIgnoreCase));
            if (anyHtml == null)
            {
                throw new Exception("The AI did not return a valid index.html. Please try again.");
            }
            files["index.html"] = files[anyHtml];
            files.Remove(anyHtml);
        }

        return files;
    }

    static string CleanCode(string text)
    {
        text = text.Trim();
        if (text.StartsWith("```"))
        {
            int firstNewLine = text.IndexOf('\n');
            if (firstNewLine >= 0) text = text.Substring(firstNewLine + 1);
        }
        if (text.EndsWith("```"))
        {
            text = text.Substring(0, text.Length - 3);
        }
        return text.Trim();
    }
}