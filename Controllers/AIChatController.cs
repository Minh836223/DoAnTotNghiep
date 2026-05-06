using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartTutor.Data;
using SmartTutor.Models;
using SmartTutor.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Security.Claims;
using System.Text.RegularExpressions;

namespace SmartTutor.Controllers
{
    public class ChatRequest
    {
        public string Message { get; set; } = "";
        public int? CourseId { get; set; }
    }

    public class AIChatController : Controller
    {
        private readonly GeminiService _geminiService;
        private readonly RecommendationService _recommendationService;
        private readonly ApplicationDbContext _context;

        public AIChatController(GeminiService geminiService, RecommendationService recommendationService, ApplicationDbContext context)
        {
            _geminiService = geminiService;
            _recommendationService = recommendationService;
            _context = context;
        }

        [HttpPost]
        public async Task<IActionResult> SendMessage([FromBody] ChatRequest request)
        {
            string message = request.Message;
            int? courseId = request.CourseId;

            if (string.IsNullOrWhiteSpace(message)) return Json(new { success = false });

            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("UserId");
            User? currentUser = null;
            if (userIdStr != null && int.TryParse(userIdStr, out int userId))
            {
                currentUser = await _context.Users.FindAsync(userId);
            }

            var history = currentUser != null 
                ? await _context.ChatHistories
                    .Where(h => h.UserID == currentUser.UserID)
                    .OrderByDescending(h => h.CreatedAt)
                    .Take(10)
                    .ToListAsync()
                : new List<ChatHistory>();

            string context = "";
            if (currentUser != null)
            {
                var profileParts = new List<string>();
                var missingParts = new List<string>();

                if (currentUser.Age.HasValue) profileParts.Add($"{currentUser.Age} tuá»•i");
                else missingParts.Add("Äá»™ tuá»•i");

                if (!string.IsNullOrEmpty(currentUser.Occupation)) profileParts.Add(currentUser.Occupation);
                else missingParts.Add("Nghá» nghiá»‡p");

                if (profileParts.Any())
                    context += $"THÃ”NG TIN Há»ŒC VIÃŠN HIá»†N Táº I: {string.Join(", ", profileParts)}.\n";
                
                if (missingParts.Any())
                    context += $"THÃ”NG TIN Há»’ SÆ  CÃ’N THIáº¾U: {string.Join(", ", missingParts)} (HÃ£y há»i ngÆ°á»i dÃ¹ng náº¿u cáº§n tÆ° váº¥n).\n";

                
                var enrolledCourseNames = await _context.Enrollments
                    .Where(e => e.StudentID == currentUser.UserID && e.Status == EnrollmentStatus.Active)
                    .Include(e => e.Course)
                    .Select(e => e.Course.CourseName)
                    .ToListAsync();
                
                if (enrolledCourseNames.Any())
                    context += $"CÃC KHÃ“A Há»ŒC ÄÃƒ ÄÄ‚NG KÃ: {string.Join(", ", enrolledCourseNames)}.\n";
            }

            
            UserRole currentRole = currentUser?.Role ?? UserRole.Student;
            if (currentRole == UserRole.Instructor)
            {
                var instructorProfile = await _context.Instructors
                    .Include(i => i.CourseAssignments)
                        .ThenInclude(ca => ca.Course)
                            .ThenInclude(c => c.Orders)
                    .FirstOrDefaultAsync(i => i.UserID == currentUser.UserID);

                if (instructorProfile != null)
                {
                    var assignedCourseIds = instructorProfile.CourseAssignments
                        .Where(ca => ca.Status == AssignmentStatus.Accepted)
                        .Select(ca => ca.CourseID)
                        .ToList();

                    decimal totalIncome = 0;
                    int totalStudents = 0;
                    foreach (var ca in instructorProfile.CourseAssignments.Where(ca => ca.Status == AssignmentStatus.Accepted))
                    {
                        var completedOrders = ca.Course.Orders.Where(o => o.PaymentStatus == PaymentStatus.Completed).ToList();
                        totalIncome += completedOrders.Sum(o => o.TotalPrice) * (ca.CommissionRate / 100m);
                        totalStudents += completedOrders.Count;
                    }

                    var assignments = await _context.StudentAssignments
                        .Where(sa => assignedCourseIds.Contains(sa.Lesson.CourseID))
                        .ToListAsync();
                    
                    var allSubmissions = await _context.Submissions
                        .Where(s => assignments.Select(a => a.AssignmentID).Contains(s.AssignmentID))
                        .ToListAsync();

                    int pendingSubmissions = allSubmissions.Count(s => s.Grade == null);
                    decimal avgGrade = allSubmissions.Where(s => s.Grade.HasValue).Any() 
                        ? (decimal)allSubmissions.Where(s => s.Grade.HasValue).Average(s => (double)s.Grade!.Value) 
                        : 0;

                    context += "\n--- NGá»® Cáº¢NH Há»† THá»NG (DÃ nh cho Giáº£ng viÃªn) ---\n" +
                               $"- Tá»•ng sá»‘ há»c viÃªn Ä‘ang quáº£n lÃ½: {totalStudents}\n" +
                               $"- Thu nháº­p cá»™ng dá»“n (thÃ¡ng nÃ y): {totalIncome:N0} VNÄ\n" +
                               $"- Sá»‘ bÃ i táº­p há»c viÃªn chÆ°a cháº¥m: {pendingSubmissions}\n" +
                               $"- Äiá»ƒm trung bÃ¬nh cá»§a cÃ¡c lá»›p: {avgGrade:N1}/10\n" +
                               $"- Tá»•ng sá»‘ khÃ³a há»c Ä‘ang dáº¡y: {assignedCourseIds.Count}\n";

                    if (instructorProfile.CourseAssignments.Any(ca => ca.Status == AssignmentStatus.Accepted))
                    {
                        var courseInfo = instructorProfile.CourseAssignments
                            .Where(ca => ca.Status == AssignmentStatus.Accepted)
                            .Select(ca => $"- {ca.Course.CourseName} (MÃ£: {ca.Course.CourseCode})")
                            .ToList();
                        context += $"CHI TIáº¾T CÃC Lá»šP Cá»¦A Báº N:\n{string.Join("\n", courseInfo)}\n";
                    }
                }
            }

            if (courseId.HasValue)
            {
                var course = await _context.Courses.FindAsync(courseId.Value);
                if (course != null)
                    context += $"Há»c viÃªn Ä‘ang xem khÃ³a há»c: {course.CourseName} (MÃ£: {course.CourseCode}). MÃ´ táº£: {course.Description}.\n";
            }

            
            var allAvailableCourses = await _context.Courses
                .Where(c => c.IsActive)
                .Where(c => c.Enrollments.Count(e => e.Status == EnrollmentStatus.Active) < c.MaxStudents)
                .Select(c => c.CourseName)
                .ToListAsync();
            
            if (allAvailableCourses.Any())
                context += $"\nDANH SÃCH KHÃ“A Há»ŒC THá»°C Táº¾ TRÃŠN Há»† THá»NG (Chá»‰ Ä‘Æ°á»£c tÆ° váº¥n trong danh sÃ¡ch nÃ y):\n- {string.Join("\n- ", allAvailableCourses)}\n";

            var aiResponse = await _geminiService.GenerateResponseAsync(message, context, history, currentRole);

            object? recommendedCourses = null;
            string finalReply = aiResponse;

            
            var profileMatch = System.Text.RegularExpressions.Regex.Match(aiResponse, @"\[UPDATE_PROFILE: Age=(\d+)?,?\s*Occupation=([^\]]+)?\]");
            if (profileMatch.Success && currentUser != null)
            {
                if (int.TryParse(profileMatch.Groups[1].Value, out int age)) currentUser.Age = age;
                var occ = profileMatch.Groups[2].Value.Trim();
                if (!string.IsNullOrEmpty(occ) && occ != "null") currentUser.Occupation = occ;
                
                _context.Users.Update(currentUser);
                await _context.SaveChangesAsync();
            }

            
            var recommendMatch = System.Text.RegularExpressions.Regex.Match(aiResponse, @"\[RECOMMEND:\s*([^\]]+)\]");
            if (recommendMatch.Success)
            {
                var topic = recommendMatch.Groups[1].Value.Trim();
                var courses = await _recommendationService.GetAIRecommendationsAsync(topic, context);
                recommendedCourses = courses.Select(c => new { 
                    c.CourseID, 
                    c.CourseName, 
                    c.Price, 
                    c.Thumbnail 
                }).ToList();
            }
            else
            {
                var lowercaseMsg = message.ToLower();
                bool isAskingForAdvice = lowercaseMsg.Contains("gá»£i Ã½") || lowercaseMsg.Contains("tÆ° váº¥n") || 
                                       lowercaseMsg.Contains("khÃ³a há»c") || lowercaseMsg.Contains("nÃªn há»c") ||
                                       lowercaseMsg.Contains("tiáº¿p theo") || lowercaseMsg.Contains("giá»›i thiá»‡u");
                
                if (isAskingForAdvice || allAvailableCourses.Any(cName => finalReply.Contains(cName, StringComparison.OrdinalIgnoreCase)))
                {
                    var searchTopic = isAskingForAdvice ? message : finalReply;
                    var courses = await _recommendationService.GetAIRecommendationsAsync(searchTopic, context);
                    recommendedCourses = courses.Select(c => new { 
                        c.CourseID, 
                        c.CourseName, 
                        c.Price, 
                        c.Thumbnail 
                    }).ToList();
                }
            }

            
            finalReply = finalReply.Replace("**", "");
            
            finalReply = System.Text.RegularExpressions.Regex.Replace(finalReply, @"\[UPDATE_PROFILE:.*?\]", "").Trim();
            finalReply = System.Text.RegularExpressions.Regex.Replace(finalReply, @"\[RECOMMEND:.*?\]", "").Trim();

            if (currentUser != null)
            {
                var historyRecord = new ChatHistory
                {
                    UserID = currentUser.UserID,
                    CourseID = courseId,
                    Question = message,
                    Answer = finalReply,
                    CreatedAt = DateTime.Now
                };
                _context.ChatHistories.Add(historyRecord);
                await _context.SaveChangesAsync();
            }

            return Json(new { 
                success = true, 
                reply = finalReply, 
                recommendations = recommendedCourses 
            });
        }
    }
}
