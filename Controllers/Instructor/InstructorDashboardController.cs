using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartTutor.Data;
using SmartTutor.Models;
using SmartTutor.ViewModels;
using System.Linq;
using System.Threading.Tasks;

namespace SmartTutor.Controllers.Instructor
{
    [Authorize(Roles = "Instructor")]
    public class InstructorDashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public InstructorDashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        private async Task<int?> GetCurrentInstructorId()
        {
            var userEmail = User.Identity?.Name;
            var user = await _context.Users
                .Include(u => u.InstructorProfile)
                .FirstOrDefaultAsync(u => u.Email == userEmail);
            
            return user?.InstructorProfile?.InstructorID;
        }

        public async Task<IActionResult> Assignments()
        {
            var instructorId = await GetCurrentInstructorId();
            if (instructorId == null) return NotFound("Instructor profile not found.");

            var assignedCourseIds = await _context.CourseAssignments
                .Where(ca => ca.InstructorID == instructorId && ca.Status == AssignmentStatus.Accepted)
                .Select(ca => ca.CourseID)
                .ToListAsync();

            var assignments = await _context.StudentAssignments
                .Include(sa => sa.Lesson)
                .ThenInclude(l => l.Course)
                .Where(sa => assignedCourseIds.Contains(sa.Lesson.CourseID))
                .OrderByDescending(sa => sa.Deadline)
                .ToListAsync();

            return View(assignments);
        }

        public async Task<IActionResult> Submissions(int id)
        {
            var assignment = await _context.StudentAssignments
                .Include(a => a.QuizQuestions)
                .FirstOrDefaultAsync(a => a.AssignmentID == id);

            if (assignment == null) return NotFound();

            var submissions = await _context.Submissions
                .Include(s => s.Student)
                .Where(s => s.AssignmentID == id)
                .OrderByDescending(s => s.SubmissionDate)
                .ToListAsync();
            
            ViewBag.Assignment = assignment;
            return View(submissions);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GradeSubmission(int submissionId, decimal grade, string feedback)
        {
            var submission = await _context.Submissions
                .Include(s => s.Assignment)
                .ThenInclude(a => a.QuizQuestions)
                .FirstOrDefaultAsync(s => s.SubmissionID == submissionId);

            if (submission != null)
            {
                if ((int)submission.Assignment.Type != 1 || submission.Assignment.QuizQuestions.Any()) 
                {
                    TempData["Error"] = "â›” Lá»—i: BÃ i táº­p tráº¯c nghiá»‡m Ä‘Æ°á»£c cháº¥m tá»± Ä‘á»™ng, khÃ´ng thá»ƒ nháº­p Ä‘iá»ƒm thá»§ cÃ´ng.";
                    return RedirectToAction(nameof(Submissions), new { id = submission.AssignmentID });
                }

                submission.Grade = grade;
                submission.Feedback = feedback;
                await _context.SaveChangesAsync();
                TempData["Success"] = "âœ… ÄÃ£ lÆ°u Ä‘iá»ƒm vÃ  nháº­n xÃ©t thÃ nh cÃ´ng!";
            }

            return RedirectToAction(nameof(Submissions), new { id = submission?.AssignmentID });
        }

        public async Task<IActionResult> IncomeReport()
        {
            var instructorId = await GetCurrentInstructorId();
            if (instructorId == null) return NotFound("Instructor profile not found.");

            var assignments = await _context.CourseAssignments
                .Include(ca => ca.Course)
                .ThenInclude(c => c.Orders)
                .Where(ca => ca.InstructorID == instructorId && ca.Status == AssignmentStatus.Accepted)
                .ToListAsync();

            var userEmail = User.Identity?.Name;
            var instructor = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == userEmail);

            decimal totalIncome = 0;
            int totalStudents = 0;

            var incomeDetails = new List<IncomeDetailViewModel>();
            foreach (var ca in assignments)
            {
                var completedOrders = ca.Course.Orders.Where(o => o.PaymentStatus == PaymentStatus.Completed).ToList();
                var courseRevenue = completedOrders.Sum(o => o.TotalPrice);
                var earning = courseRevenue * (ca.CommissionRate / 100m);
                totalIncome += earning;
                totalStudents += completedOrders.Count;
                incomeDetails.Add(new IncomeDetailViewModel
                {
                    CourseName = ca.Course.CourseName,
                    Thumbnail = ca.Course.Thumbnail,
                    TotalOrders = completedOrders.Count,
                    CourseRevenue = courseRevenue,
                    CommissionRate = ca.CommissionRate,
                    Earnings = earning
                });
            }
            incomeDetails = incomeDetails.OrderByDescending(x => x.Earnings).ToList();

            var chartLabels = incomeDetails.Take(6).Select(x =>
                x.CourseName.Length > 18 ? x.CourseName.Substring(0, 18) + "..." : x.CourseName).ToList();
            var chartData = incomeDetails.Take(6).Select(x => x.Earnings).ToList();
            var maxEarning = incomeDetails.Any() ? incomeDetails.Max(x => x.Earnings) : 1;

            ViewBag.TotalIncome = totalIncome;
            ViewBag.TotalStudents = totalStudents;
            ViewBag.TotalCourses = assignments.Count;
            ViewBag.InstructorName = instructor?.FullName ?? "Giáº£ng viÃªn";
            ViewBag.MaxEarning = maxEarning;
            ViewBag.ChartLabels = System.Text.Json.JsonSerializer.Serialize(chartLabels);
            ViewBag.ChartData = System.Text.Json.JsonSerializer.Serialize(chartData);

            return View(incomeDetails);
        }
        [HttpGet]
        public async Task<IActionResult> GetInstructorRevenueGraph(System.DateTime? startDate, System.DateTime? endDate)
        {
            var instructorId = await GetCurrentInstructorId();
            if (instructorId == null) return Unauthorized();

            var start = startDate ?? new System.DateTime(System.DateTime.Now.Year, System.DateTime.Now.Month, 1);
            var end = endDate ?? System.DateTime.Now;

            var assignedCourses = await _context.CourseAssignments
                .Where(ca => ca.InstructorID == instructorId && ca.Status == AssignmentStatus.Accepted)
                .ToDictionaryAsync(ca => ca.CourseID, ca => ca.CommissionRate);

            var courseIds = assignedCourses.Keys.ToList();

            if (!courseIds.Any())
            {
                return Json(new string[] { });
            }

            var matchingOrders = await _context.Orders
                .Where(o => o.PaymentStatus == PaymentStatus.Completed
                    && o.OrderDate >= start && o.OrderDate <= end
                    && courseIds.Contains(o.CourseID))
                .ToListAsync();

            var dailyRevenue = matchingOrders
                .GroupBy(o => o.OrderDate.Date)
                .Select(g => new 
                { 
                    Date = g.Key, 
                    Revenue = g.Sum(o => o.TotalPrice * (assignedCourses[o.CourseID] / 100m)) 
                })
                .OrderBy(x => x.Date)
                .ToList();

            return Json(dailyRevenue.Select(d => new { date = d.Date.ToString("dd/MM/yyyy"), revenue = d.Revenue }));
        }
    }
}
