using Microsoft.EntityFrameworkCore;
using SmartTutor.Data;
using SmartTutor.Models;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;

namespace SmartTutor.Services
{
    public class GeminiService
    {
        private readonly HttpClient _httpClient;
        private readonly ApplicationDbContext _context;
        private const string GroqApiUrl = "https://api.groq.com/openai/v1/chat/completions";
        private const string GroqModel = "llama-3.3-70b-versatile";

        public GeminiService(HttpClient httpClient, ApplicationDbContext context)
        {
            _httpClient = httpClient;
            _context = context;
        }

        public async Task<string> GenerateResponseAsync(string prompt, string context = "", List<ChatHistory>? history = null, UserRole role = UserRole.Student)
        {
            var settings = await _context.SystemSettings.ToListAsync();
            var apiKey = settings.FirstOrDefault(s => s.Key == "Gemini_ApiKey")?.Value;
            
            string settingKey = role == UserRole.Instructor ? "Gemini_InstructorPrompt" : "Gemini_SystemPrompt";
            var systemInstructions = settings.FirstOrDefault(s => s.Key == settingKey)?.Value;

            if (string.IsNullOrEmpty(systemInstructions))
            {
                systemInstructions = role == UserRole.Instructor 
                    ? "Báº¡n lÃ  Trá»£ lÃ½ Giáº£ng dáº¡y cá»§a SmartTutor. HÃ£y há»— trá»£ giáº£ng viÃªn nhiá»‡t tÃ¬nh trong viá»‡c soáº¡n bÃ i vÃ  quáº£n lÃ½ lá»›p há»c."
                    : "Báº¡n lÃ  trá»£ lÃ½ há»c táº­p thÃ´ng minh cá»§a SmartTutor. HÃ£y tráº£ lá»i chuyÃªn nghiá»‡p, thÃ¢n thiá»‡n báº±ng tiáº¿ng Viá»‡t.";
            }

            if (string.IsNullOrEmpty(apiKey))
            {
                return "[Há»‡ thá»‘ng] ChÆ°a cáº¥u hÃ¬nh API Key trong pháº§n Cáº¥u hÃ¬nh há»‡ thá»‘ng.";
            }

            var systemMessage = systemInstructions;
            
            systemMessage += "\n\nQUY Táº®C QUAN TRá»ŒNG (Báº®T BUá»˜C TUÃ‚N THá»¦):" +
                             "\n- TUYá»†T Äá»I KHÃ”NG sá»­ dá»¥ng dáº¥u sao (**) Ä‘á»ƒ bÃ´i Ä‘áº­m. Tuyá»‡t Ä‘á»‘i khÃ´ng!" +
                             "\n- Äá»‹nh dáº¡ng danh sÃ¡ch: LuÃ´n sá»­ dá»¥ng dáº¥u gáº¡ch ngang (-) á»Ÿ Ä‘áº§u dÃ²ng cho má»—i má»¥c." +
                             "\n- TiÃªu Ä‘á» má»¥c: Viáº¿t hoa toÃ n bá»™ tiÃªu Ä‘á» (VÃ­ dá»¥: 1. GIá»šI THIá»†U KHÃ“A Há»ŒC:)." +
                             "\n- Gá»¢I Ã KHÃ“A Há»ŒC: Báº¥t cá»© khi nÃ o báº¡n ká»ƒ tÃªn hoáº·c gá»£i Ã½ cÃ¡c khÃ³a há»c cá»¥ thá»ƒ, báº¡n Báº®T BUá»˜C pháº£i thÃªm tag [RECOMMEND: chá»§ Ä‘á» hoáº·c tÃªn khÃ³a há»c] á»Ÿ cuá»‘i cÃ¢u tráº£ lá»i cá»§a mÃ¬nh." +
                             "\n- CÃ¡c chÃ­nh sÃ¡ch: Chá»‰ tÃ³m táº¯t cÃ¡c chÃ­nh sÃ¡ch khi ngÆ°á»i dÃ¹ng thá»±c hiá»‡n cÃ¡c thao tÃ¡c há»i tháº³ng vá» quyá»n lá»£i bÃ i há»c hoáº·c quy Ä‘á»‹nh chung cá»§a SmartTutor." +
                             "\n- Tuyá»‡t Ä‘á»‘i khÃ´ng bá»‹a Ä‘áº·t sá»‘ liá»‡u tÃ i chÃ­nh hoáº·c chÃ­nh sÃ¡ch báº£o máº­t cá»§a giáº£ng viÃªn cho há»c viÃªn.";

            if (role == UserRole.Instructor)
            {
                systemMessage += "\n- Trá»£ lÃ½ Giáº£ng dáº¡y: DÃ¹ng Ä‘Ãºng sá»‘ liá»‡u 'NGá»® Cáº¢NH Há»† THá»NG', KHÃ”NG tá»± cháº¿ hoa há»“ng/doanh thu. CÃ´ng thá»©c: [Doanh thu]*[% Hoa há»“ng].";
            }
            else
            {
                systemMessage += "\n- Báº£o máº­t: KHÃ”NG tráº£ lá»i vá» lÆ°Æ¡ng/hoa há»“ng/chÃ­nh sÃ¡ch giáº£ng viÃªn cho há»c viÃªn.";
            }

            if (!string.IsNullOrEmpty(context))
            {
                systemMessage += $"\n\nNGá»® Cáº¢NH Dá»® LIá»†U CÃ NHÃ‚N:\n{context}";
            }

            var messages = new List<object>
            {
                new { role = "system", content = systemMessage }
            };

            if (history != null && history.Any())
            {
                foreach (var chat in history.OrderBy(h => h.CreatedAt).TakeLast(10))
                {
                    messages.Add(new { role = "user", content = chat.Question });
                    messages.Add(new { role = "assistant", content = chat.Answer });
                }
            }

            messages.Add(new { role = "user", content = prompt });

            var requestBody = new
            {
                model = GroqModel,
                messages = messages.ToArray(),
                max_tokens = 2048,
                temperature = 0.7
            };

            var jsonContent = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");

            _httpClient.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);

            var response = await _httpClient.PostAsync(GroqApiUrl, jsonContent);

            if (response.IsSuccessStatusCode)
            {
                var responseString = await response.Content.ReadAsStringAsync();

                using var jsonDoc = JsonDocument.Parse(responseString);
                var root = jsonDoc.RootElement;

                if (root.TryGetProperty("choices", out var choices) && choices.GetArrayLength() > 0)
                {
                    var firstChoice = choices[0];
                    if (firstChoice.TryGetProperty("message", out var message) &&
                        message.TryGetProperty("content", out var content))
                    {
                        return content.GetString() ?? "AI khÃ´ng cÃ³ cÃ¢u tráº£ lá»i.";
                    }
                }
                return "Lá»—i phÃ¢n tÃ­ch dá»¯ liá»‡u AI.";
            }

            var errorBody = await response.Content.ReadAsStringAsync();
            return $"[Lá»—i AI]: {response.StatusCode} - {errorBody}";
        }

        public async Task<string> ListModelsAsync()
        {
            var settings = await _context.SystemSettings.ToListAsync();
            var apiKey = settings.FirstOrDefault(s => s.Key == "Gemini_ApiKey")?.Value;
            if (string.IsNullOrEmpty(apiKey)) return "ChÆ°a cÃ³ API Key.";

            _httpClient.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);

            var url = "https://api.groq.com/openai/v1/models";
            var response = await _httpClient.GetAsync(url);
            return await response.Content.ReadAsStringAsync();
        }
    }
}
