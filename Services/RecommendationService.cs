using Microsoft.EntityFrameworkCore;
using SmartTutor.Data;
using SmartTutor.Models;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SmartTutor.Services
{
    public class RecommendationService
    {
        private readonly ApplicationDbContext _context;
        private readonly GeminiService _geminiService;

        public RecommendationService(ApplicationDbContext context, GeminiService geminiService)
        {
            _context = context;
            _geminiService = geminiService;
        }

        
        public async Task<List<Course>> GetAIRecommendationsAsync(string userQuery, string userProfile = "", int limit = 3)
        {
            var courses = await _context.Courses
                .Include(c => c.CategoryRef)
                .Where(c => c.IsActive)
                .Select(c => new { c.CourseID, c.CourseName, c.AI_SearchMap, CategoryName = c.CategoryRef.CategoryName })
                .ToListAsync();

            if (!courses.Any()) return new List<Course>();

            var courseCatalog = string.Join("\n", courses.Select(c => 
                $"- ID: {c.CourseID} | TÃªn: {c.CourseName} | Danh má»¥c: {c.CategoryName} | MÃ´ táº£ chuyÃªn sÃ¢u: {c.AI_SearchMap}"));

            var profileContext = string.IsNullOrEmpty(userProfile) ? "" : $"\nHá»’ SÆ  NGÆ¯á»œI DÃ™NG: {userProfile}\n";

            var prompt = $"Dá»±a trÃªn yÃªu cáº§u há»c táº­p: \"{userQuery}\" {profileContext}\n\n" +
                         "HÃ£y chá»n ra cÃ¡c khÃ³a há»c THá»°C Sá»° PHÃ™ Há»¢P nháº¥t tá»« danh sÃ¡ch phÃ­a dÆ°á»›i. " +
                         "\nQUY Táº®C NGHIÃŠM NGáº¶T:" +
                         "\n- Sá»‘ lÆ°á»£ng: Chá»n tá»‘i thiá»ƒu 1 vÃ  Tá»I ÄA 3 khÃ³a há»c. Náº¿u chá»‰ cÃ³ 1 hoáº·c 2 khÃ³a phÃ¹ há»£p thÃ¬ CHá»ˆ láº¥y báº¥y nhiÃªu, khÃ´ng láº¥y thÃªm cho Ä‘á»§ sá»‘ lÆ°á»£ng." +
                         "\n- Äá»™ chÃ­nh xÃ¡c: CHá»ˆ chá»n nhá»¯ng khÃ³a há»c mÃ  tÃªn hoáº·c ná»™i dung thá»±c sá»± liÃªn quan Ä‘áº¿n yÃªu cáº§u. KHÃ”NG chá»n cÃ¡c khÃ³a há»c 'gáº§n giá»‘ng' náº¿u nÃ³ khÃ´ng giáº£i quyáº¿t Ä‘Æ°á»£c nhu cáº§u ngÆ°á»i há»c." +
                         "\n- Äá»‹nh dáº¡ng: CHá»ˆ TRáº¢ Vá»€ DANH SÃCH ID, CÃCH NHAU Báº°NG Dáº¤U PHáº¨Y (VÃ­ dá»¥: 1,5). Náº¿u khÃ´ng cÃ³ khÃ³a nÃ o phÃ¹ há»£p 100%, hÃ£y tráº£ vá» chuá»—i 'NULL'." +
                         "\n\nDANH SÃCH KHÃ“A Há»ŒC:\n" +
                         courseCatalog;

            var response = await _geminiService.GenerateResponseAsync(prompt);
            
            if (string.IsNullOrWhiteSpace(response) || response.Trim().ToUpper() == "NULL")
                return new List<Course>();

            var matches = System.Text.RegularExpressions.Regex.Matches(response, @"\d+");
            var recommendedIds = matches
                .Select(m => int.TryParse(m.Value, out int id) ? id : 0)
                .Where(id => id > 0)
                .Distinct()
                .ToList();

            if (!recommendedIds.Any()) return new List<Course>();

            return await _context.Courses
                .Include(c => c.CategoryRef)
                .Include(c => c.CourseDiscounts)
                .Where(c => recommendedIds.Contains(c.CourseID))
                .ToListAsync();
        }

        public async Task<List<Course>> GetRelatedCoursesAsync(int categoryId, int excludeCourseId, int limit = 3)
        {
            return await _context.Courses
                .Include(c => c.CategoryRef)
                .Include(c => c.CourseDiscounts)
                .Where(c => c.IsActive && c.CategoryID == categoryId && c.CourseID != excludeCourseId)
                .Where(c => c.Enrollments.Count(e => e.Status == EnrollmentStatus.Active) < c.MaxStudents)
                .OrderByDescending(c => c.Orders.Count) // Rank by popularity
                .Take(limit)
                .ToListAsync();
        }

        public async Task<List<Course>> GetRecommendationsForStudentAsync(int studentId, int limit = 3)
        {
            var enrolledCategoryIds = await _context.Enrollments
                .Where(e => e.StudentID == studentId && e.Status == EnrollmentStatus.Active)
                .Select(e => e.Course.CategoryID)
                .Distinct()
                .ToListAsync();

            var recommendations = await _context.Courses
                .Include(c => c.CategoryRef)
                .Include(c => c.CourseDiscounts)
                .Where(c => c.IsActive 
                            && enrolledCategoryIds.Contains(c.CategoryID) 
                            && !c.Enrollments.Any(e => e.StudentID == studentId && e.Status == EnrollmentStatus.Active))
                .Where(c => c.Enrollments.Count(e => e.Status == EnrollmentStatus.Active) < c.MaxStudents)
                .OrderByDescending(c => c.Orders.Count) // Rank by popularity
                .Take(limit)
                .ToListAsync();

            if (!recommendations.Any())
            {
                recommendations = await _context.Courses
                    .Include(c => c.CategoryRef)
                    .Include(c => c.CourseDiscounts)
                    .Where(c => c.IsActive && !c.Enrollments.Any(e => e.StudentID == studentId && e.Status == EnrollmentStatus.Active))
                    .Where(c => c.Enrollments.Count(e => e.Status == EnrollmentStatus.Active) < c.MaxStudents)
                    .OrderByDescending(c => c.Orders.Count)
                    .Take(limit)
                    .ToListAsync();
            }

            return recommendations;
        }
    }
}
