using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartTutor.Data;
using SmartTutor.Models;
using SmartTutor.Services;
using System.Linq;
using System.Threading.Tasks;

namespace SmartTutor.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    public class SettingsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly GeminiService _geminiService;

        public SettingsController(ApplicationDbContext context, GeminiService geminiService)
        {
            _context = context;
            _geminiService = geminiService;
        }

        public async Task<IActionResult> Index()
        {
            var settings = await _context.SystemSettings.ToListAsync();
            
            ViewBag.SenderEmail = settings.FirstOrDefault(s => s.Key == "EmailSettings:SenderEmail")?.Value;
            ViewBag.Password = settings.FirstOrDefault(s => s.Key == "EmailSettings:Password")?.Value;
            
            ViewBag.GeminiApiKey = settings.FirstOrDefault(s => s.Key == "Gemini_ApiKey")?.Value;
            ViewBag.GeminiSystemPrompt = settings.FirstOrDefault(s => s.Key == "Gemini_SystemPrompt")?.Value;
            
            ViewBag.BankName = settings.FirstOrDefault(s => s.Key == "BankName")?.Value;
            ViewBag.BankAccountNumber = settings.FirstOrDefault(s => s.Key == "BankAccountNumber")?.Value;
            ViewBag.BankAccountHolder = settings.FirstOrDefault(s => s.Key == "BankAccountHolder")?.Value;

            ViewBag.CompanyName = settings.FirstOrDefault(s => s.Key == "CompanyName")?.Value;
            ViewBag.CompanyAddress = settings.FirstOrDefault(s => s.Key == "CompanyAddress")?.Value;
            ViewBag.CompanyPhone = settings.FirstOrDefault(s => s.Key == "CompanyPhone")?.Value;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateEmailSettings(string senderEmail, string password)
        {
            await UpsertSetting("EmailSettings:SenderEmail", senderEmail, "Email gá»­i thÃ´ng bÃ¡o chÃ­nh");
            await UpsertSetting("EmailSettings:Password", password, "Máº­t kháº©u á»©ng dá»¥ng cá»§a Gmail");

            await _context.SaveChangesAsync();
            TempData["Success"] = "ÄÃ£ cáº­p nháº­t cáº¥u hÃ¬nh Email thÃ nh cÃ´ng!";
            
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateAISettings(string apiKey, string systemPrompt)
        {
            await UpsertSetting("Gemini_ApiKey", apiKey, "Google Gemini API Key");
            await UpsertSetting("Gemini_SystemPrompt", systemPrompt, "CÃ¢u lá»‡nh chá»‰ thá»‹ cho AI");

            await _context.SaveChangesAsync();
            TempData["Success"] = "ÄÃ£ cáº­p nháº­t cáº¥u hÃ¬nh AI thÃ nh cÃ´ng!";
            
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateBankSettings(string bankName, string accountNumber, string accountHolder)
        {
            await UpsertSetting("BankName", bankName, "TÃªn ngÃ¢n hÃ ng (vd: Vietcombank)");
            await UpsertSetting("BankAccountNumber", accountNumber, "Sá»‘ tÃ i khoáº£n ngÃ¢n bank");
            await UpsertSetting("BankAccountHolder", accountHolder, "TÃªn chá»§ tÃ i khoáº£n");

            await _context.SaveChangesAsync();
            TempData["Success"] = "ÄÃ£ cáº­p nháº­t thÃ´ng tin ngÃ¢n hÃ ng thÃ nh cÃ´ng!";
            
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateCompanySettings(string companyName, string companyAddress, string companyPhone)
        {
            await UpsertSetting("CompanyName", companyName, "TÃªn trung tÃ¢m/cÃ´ng ty");
            await UpsertSetting("CompanyAddress", companyAddress, "Äá»‹a chá»‰ trá»¥ sá»Ÿ chÃ­nh");
            await UpsertSetting("CompanyPhone", companyPhone, "Sá»‘ Ä‘iá»‡n thoáº¡i hotline");

            await _context.SaveChangesAsync();
            TempData["Success"] = "ÄÃ£ cáº­p nháº­t thÃ´ng tin trung tÃ¢m thÃ nh cÃ´ng!";
            
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SyncAICourses()
        {
            var courses = await _context.Courses
                .Include(c => c.CategoryRef)
                .ToListAsync();

            foreach (var course in courses)
            {
                course.AI_SearchMap = $"KhÃ³a há»c: {course.CourseName}. " +
                                     $"Danh má»¥c: {course.CategoryRef?.CategoryName}. " +
                                     $"MÃ´ táº£: {course.Description}. " +
                                     $"Tháº»: {course.Tags}.";
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = $"ÄÃ£ Ä‘á»“ng bá»™ dá»¯ liá»‡u AI cho {courses.Count} khÃ³a há»c thÃ nh cÃ´ng!";
            
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CheckAIStatus()
        {
            var result = await _geminiService.ListModelsAsync();
            return Json(new { success = true, data = result });
        }

        private async Task UpsertSetting(string key, string value, string description)
        {
            var setting = await _context.SystemSettings.FirstOrDefaultAsync(s => s.Key == key);
            if (setting == null)
            {
                _context.SystemSettings.Add(new SystemSetting 
                { 
                    Key = key, 
                    Value = value, 
                    Description = description 
                });
            }
            else
            {
                setting.Value = value;
                setting.Description = description;
            }
        }
    }
}
