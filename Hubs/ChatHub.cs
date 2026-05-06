using Microsoft.AspNetCore.SignalR;
using SmartTutor.Services;
using System.Threading.Tasks;

namespace SmartTutor.Hubs
{
    public class ChatHub : Hub
    {
        private readonly GeminiService _geminiService;

        public ChatHub(GeminiService geminiService)
        {
            _geminiService = geminiService;
        }

        public async Task SendMessageToAI(string userMessage, string courseContext)
        {
            await Clients.Caller.SendAsync("ReceiveMessage", "Báº¡n", userMessage);

            var aiResponse = await _geminiService.GenerateResponseAsync(userMessage, courseContext);

            await Clients.Caller.SendAsync("ReceiveMessage", "SmartTutor AI", aiResponse);
        }
    }
}
