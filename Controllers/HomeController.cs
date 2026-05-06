using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartTutor.Data;
using SmartTutor.Models;
using SmartTutor.Services;
using System.Security.Claims;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace SmartTutor.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly RecommendationService _recommendationService;

        public HomeController(ApplicationDbContext context, RecommendationService recommendationService)
        {
            _context = context;
            _recommendationService = recommendationService;
        }

        public async Task<IActionResult> Index(int? categoryId, string? searchQuery, int page = 1)
        {
            const int pageSize = 6;

            var coursesQuery = _context.Courses
                .Include(c => c.CategoryRef)
                .Include(c => c.CourseDiscounts)
                .Include(c => c.CourseReviews.Where(r => r.IsVisible))
                .Where(c => c.IsActive)
                .Where(c => c.Enrollments.Count(e => e.Status == EnrollmentStatus.Active) < c.MaxStudents);

            if (categoryId.HasValue)
                coursesQuery = coursesQuery.Where(c => c.CategoryID == categoryId);

            if (!string.IsNullOrEmpty(searchQuery))
                coursesQuery = coursesQuery.Where(c => c.CourseName.Contains(searchQuery));

            var totalCount = await coursesQuery.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            page = Math.Max(1, Math.Min(page, Math.Max(1, totalPages)));

            var courses = await coursesQuery
                .OrderBy(c => c.CourseID)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.Categories   = await _context.Categories.ToListAsync();
            ViewBag.CurrentPage  = page;
            ViewBag.TotalPages   = totalPages;
            ViewBag.TotalCount   = totalCount;
            ViewBag.SearchQuery  = searchQuery;
            ViewBag.CategoryId   = categoryId;

            var totalActiveCourses = await _context.Courses.CountAsync(c => c.IsActive
                && c.Enrollments.Count(e => e.Status == EnrollmentStatus.Active) < c.MaxStudents);
            ViewBag.StatCourses = totalActiveCourses;

            var allVisibleReviews = await _context.CourseReviews.Where(r => r.IsVisible).ToListAsync();
            if (allVisibleReviews.Any())
            {
                var satisfiedCount = allVisibleReviews.Count(r => r.Rating >= 4);
                ViewBag.StatSatisfaction = (int)Math.Round((double)satisfiedCount / allVisibleReviews.Count * 100);
            }
            else
            {
                ViewBag.StatSatisfaction = 0;
            }

            var totalStudents = await _context.Enrollments.Where(e => e.Status == EnrollmentStatus.Active)
                                        .Select(e => e.StudentID).Distinct().CountAsync();
            ViewBag.StatStudents = totalStudents;

            var topReviews = await _context.CourseReviews
                .Where(r => r.IsVisible && r.Rating >= 4)
                .Include(r => r.Student)
                .Include(r => r.Course)
                .OrderByDescending(r => r.Rating)
                .ThenByDescending(r => r.ReviewID)
                .Take(6)
                .ToListAsync();
            ViewBag.TopReviews = topReviews;

            return View(courses);
        }

        public async Task<IActionResult> CourseDetails(int id)
        {
            var course = await _context.Courses
                .Include(c => c.CategoryRef)
                .Include(c => c.Lessons)
                    .ThenInclude(l => l.Materials)
                .Include(c => c.CourseDiscounts)
                .Include(c => c.CourseReviews.Where(r => r.IsVisible))
                    .ThenInclude(r => r.Student)
                .Include(c => c.CourseAssignments.Where(ca => ca.Status == AssignmentStatus.Accepted))
                    .ThenInclude(ca => ca.Instructor)
                        .ThenInclude(i => i.User)
                .Include(c => c.Enrollments.Where(e => e.Status == EnrollmentStatus.Active))
                .FirstOrDefaultAsync(c => c.CourseID == id);

            if (course == null) return NotFound();

            if (!course.IsActive)
                return NotFound();

            var activeEnrollCount = course.Enrollments?.Count(e => e.Status == EnrollmentStatus.Active) ?? 0;
            if (activeEnrollCount >= course.MaxStudents)
            {
                TempData["ErrorMsg"] = "KhÃ³a há»c nÃ y Ä‘Ã£ Ä‘á»§ sá»‘ lÆ°á»£ng há»c viÃªn Ä‘Äƒng kÃ½.";
                return RedirectToAction(nameof(Index));
            }

            bool isEnrolled = false;
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (User.IsInRole("Student") && !string.IsNullOrEmpty(userIdStr) && int.TryParse(userIdStr, out int userId))
            {
                isEnrolled = await _context.Enrollments.AnyAsync(e => e.CourseID == id && e.StudentID == userId && e.Status == EnrollmentStatus.Active);
            }
            ViewBag.IsEnrolled = isEnrolled;

            if (course.CategoryID.HasValue)
            {
                ViewBag.RelatedCourses = await _recommendationService.GetRelatedCoursesAsync(course.CategoryID.Value, course.CourseID);
            }

            return View(course);
        }

        public async Task<IActionResult> PreviewLesson(int lessonId)
        {
            var lesson = await _context.Lessons
                .Include(l => l.Materials)
                .Include(l => l.Course)
                .FirstOrDefaultAsync(l => l.LessonID == lessonId);

            if (lesson == null) return NotFound();

            if (!lesson.IsPreview) return RedirectToAction(nameof(CourseDetails), new { id = lesson.CourseID });

            return View(lesson);
        }


        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new SmartTutor.Models.ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
