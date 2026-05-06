using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartTutor.Data;
using SmartTutor.Models;
using System.Linq;
using System.Threading.Tasks;
using ClosedXML.Excel;

namespace SmartTutor.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var totalRevenue = await _context.Orders
                .Where(o => o.PaymentStatus == Models.PaymentStatus.Completed)
                .SumAsync(o => o.TotalPrice);

            var pendingOrders = await _context.Orders
                .Include(o => o.Student)
                .Include(o => o.Course)
                .Where(o => o.PaymentStatus != Models.PaymentStatus.Completed)
                .ToListAsync();

            var currentYear = System.DateTime.Now.Year;
             var monthlyRevenue = await _context.Orders
                .Where(o => o.PaymentStatus == Models.PaymentStatus.Completed && o.OrderDate.Year == currentYear)
                .GroupBy(o => o.OrderDate.Month)
                .Select(g => new { Month = g.Key, Revenue = g.Sum(o => o.TotalPrice) })
                .ToDictionaryAsync(x => x.Month, x => x.Revenue);

            var revenueData = new System.Collections.Generic.Dictionary<int, decimal>();
            for (int i = 1; i <= 12; i++)
            {
                revenueData[i] = monthlyRevenue.ContainsKey(i) ? monthlyRevenue[i] : 0;
            }

            var courseSalesRaw = await _context.Orders
                .Where(o => o.PaymentStatus == PaymentStatus.Completed)
                .GroupBy(o => o.CourseID)
                .Select(g => new { CourseID = g.Key, SalesCount = g.Count(), LastPurchase = g.Max(o => o.OrderDate) })
                .ToListAsync();

            var courseIds = courseSalesRaw.Select(cs => cs.CourseID).ToList();
            var courses = await _context.Courses.Where(c => courseIds.Contains(c.CourseID)).ToListAsync();

            var courseSalesFull = courseSalesRaw.Select(cs => new 
            {
                CourseName = courses.FirstOrDefault(c => c.CourseID == cs.CourseID)?.CourseName ?? "KhÃ³a há»c bá»‹ xÃ³a",
                SalesCount = cs.SalesCount,
                LastPurchase = cs.LastPurchase
            }).ToList();

            ViewBag.TotalRevenue = totalRevenue;
            ViewBag.MonthlyRevenue = revenueData;
            var topSelling = courseSalesFull.OrderByDescending(c => c.SalesCount).Take(5).ToList();
            var topSellingNames = topSelling.Select(c => c.CourseName).ToHashSet();
            ViewBag.TopSellingCourses = topSelling;
            ViewBag.WorstSellingCourses = courseSalesFull
                .Where(c => !topSellingNames.Contains(c.CourseName))
                .OrderBy(c => c.SalesCount)
                .Take(5).ToList();

            var allCompletedOrders = await _context.Orders
                .Include(o => o.Course)
                    .ThenInclude(c => c.CourseAssignments)
                .Where(o => o.PaymentStatus == PaymentStatus.Completed)
                .ToListAsync();

            var totalInstructorPayment = allCompletedOrders
                .SelectMany(o => o.Course.CourseAssignments
                    .Where(ca => ca.Status == AssignmentStatus.Accepted)
                    .Select(ca => o.TotalPrice * (ca.CommissionRate / 100m)))
                .Sum();

            ViewBag.TotalInstructorPayment = totalInstructorPayment;
            ViewBag.NetProfit = totalRevenue - totalInstructorPayment;

            var instructorRevenueDetails = await _context.Orders
                .Include(o => o.Course)
                    .ThenInclude(c => c.CourseAssignments)
                        .ThenInclude(ca => ca.Instructor)
                            .ThenInclude(i => i.User)
                .Where(o => o.PaymentStatus == PaymentStatus.Completed)
                .ToListAsync();

            var instructorMonthlyData = instructorRevenueDetails
                .SelectMany(o => o.Course.CourseAssignments
                    .Where(ca => ca.Status == AssignmentStatus.Accepted)
                    .Select(ca => new 
                    {
                        Month = o.OrderDate.Month,
                        InstructorName = ca.Instructor.User.FullName,
                        CommissionRate = ca.CommissionRate,
                        Amount = o.TotalPrice * (ca.CommissionRate / 100m)
                    }))
                .GroupBy(x => new { x.Month, x.InstructorName, x.CommissionRate })
                .Select(g => new 
                {
                    Month = g.Key.Month,
                    InstructorName = g.Key.InstructorName,
                    CommissionRate = g.Key.CommissionRate,
                    Total = g.Sum(x => x.Amount)
                })
                .OrderByDescending(x => x.Month)
                .ThenBy(x => x.InstructorName)
                .ToList();

            ViewBag.InstructorMonthlyData = instructorMonthlyData;

            ViewBag.TotalUsers = await _context.Users.CountAsync();
            ViewBag.TotalCourses = await _context.Courses.CountAsync(c => c.IsActive);
            ViewBag.TotalEnrollments = await _context.Enrollments.CountAsync(e => e.Status == EnrollmentStatus.Active);
            
            ViewBag.RecentEnrollments = await _context.Enrollments
                .Include(e => e.Student)
                .Include(e => e.Course)
                .OrderByDescending(e => e.EnrolledAt)
                .Take(5)
                .ToListAsync();

            ViewBag.Instructors = await _context.Users
                .Where(u => u.Role == UserRole.Instructor)
                .OrderByDescending(u => u.UserID)
                .Take(5)
                .ToListAsync();

            return View();
        }

        [HttpGet]
        public async Task<IActionResult> GetRevenueData(DateTime? startDate, DateTime? endDate)
        {
            var start = startDate ?? new DateTime(DateTime.Now.Year, 1, 1);
            var end = endDate ?? DateTime.Now;

            var dailyRevenue = await _context.Orders
                .Where(o => o.PaymentStatus == PaymentStatus.Completed
                    && o.OrderDate >= start && o.OrderDate <= end)
                .GroupBy(o => o.OrderDate.Date)
                .Select(g => new { Date = g.Key, Revenue = g.Sum(o => o.TotalPrice) })
                .OrderBy(x => x.Date)
                .ToListAsync();

            return Json(dailyRevenue.Select(d => new { date = d.Date.ToString("dd/MM/yyyy"), revenue = d.Revenue }));
        }

        [HttpGet]
        public async Task<IActionResult> ExportInstructorRevenueExcel()
        {
            var orders = await _context.Orders
                .Include(o => o.Course)
                    .ThenInclude(c => c.CourseAssignments)
                        .ThenInclude(ca => ca.Instructor)
                            .ThenInclude(i => i.User)
                .Where(o => o.PaymentStatus == PaymentStatus.Completed)
                .ToListAsync();

            var data = orders
                .SelectMany(o => o.Course.CourseAssignments
                    .Where(ca => ca.Status == AssignmentStatus.Accepted)
                    .Select(ca => new
                    {
                        Month = o.OrderDate.Month,
                        Year = o.OrderDate.Year,
                        InstructorName = ca.Instructor.User.FullName,
                        CommissionRate = ca.CommissionRate,
                        Amount = o.TotalPrice * (ca.CommissionRate / 100m)
                    }))
                .GroupBy(x => new { x.Month, x.Year, x.InstructorName, x.CommissionRate })
                .Select(g => new
                {
                    g.Key.Year,
                    g.Key.Month,
                    g.Key.InstructorName,
                    g.Key.CommissionRate,
                    Total = g.Sum(x => x.Amount)
                })
                .OrderByDescending(x => x.Year).ThenByDescending(x => x.Month).ThenBy(x => x.InstructorName)
                .ToList();

            using var workbook = new XLWorkbook();
            var ws = workbook.Worksheets.Add("Thu nháº­p giáº£ng viÃªn");

            ws.Cell(1, 1).Value = "ThÃ¡ng";
            ws.Cell(1, 2).Value = "NÄƒm";
            ws.Cell(1, 3).Value = "TÃªn giáº£ng viÃªn";
            ws.Cell(1, 4).Value = "% Hoa há»“ng";
            ws.Cell(1, 5).Value = "Sá»‘ tiá»n (VNÄ)";
            ws.Range("A1:E1").Style.Font.Bold = true;
            ws.Range("A1:E1").Style.Fill.BackgroundColor = XLColor.LightBlue;

            for (int i = 0; i < data.Count; i++)
            {
                ws.Cell(i + 2, 1).Value = data[i].Month;
                ws.Cell(i + 2, 2).Value = data[i].Year;
                ws.Cell(i + 2, 3).Value = data[i].InstructorName;
                ws.Cell(i + 2, 4).Value = data[i].CommissionRate;
                ws.Cell(i + 2, 5).Value = data[i].Total;
                ws.Cell(i + 2, 5).Style.NumberFormat.Format = "#,##0";
            }

            ws.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            stream.Position = 0;
            return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"ThunhapGiangvien_{DateTime.Now:yyyyMMdd}.xlsx");
        }
 
        public async Task<IActionResult> InstructorPayments()
        {
            
            var completedOrders = await _context.Orders
                .Include(o => o.Course)
                .ThenInclude(c => c.CourseAssignments)
                .ThenInclude(ca => ca.Instructor)
                .ThenInclude(i => i.User)
                .Where(o => o.PaymentStatus == PaymentStatus.Completed)
                .ToListAsync();

            var instructorEarnings = completedOrders
                .SelectMany(o => o.Course.CourseAssignments
                    .Where(ca => ca.Status == AssignmentStatus.Accepted)
                    .Select(ca => new 
                    { 
                        InstructorName = ca.Instructor.User.FullName,
                        Earning = o.TotalPrice * (ca.CommissionRate / 100m)
                    }))
                .GroupBy(x => x.InstructorName)
                .Select(g => new 
                {
                    InstructorName = g.Key,
                    TotalEarnings = g.Sum(x => x.Earning)
                })
                .ToList();

            ViewBag.InstructorEarnings = instructorEarnings;

            return View();
        }

        public async Task<IActionResult> ManageReviews()
        {
            var reviews = await _context.CourseReviews
                .Include(r => r.Student)
                .Include(r => r.Course)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();
            return View(reviews);
        }

        [HttpPost]
        public async Task<IActionResult> ToggleReviewVisibility(int id)
        {
            var review = await _context.CourseReviews.FindAsync(id);
            if (review == null) return NotFound();

            review.IsVisible = !review.IsVisible;
            _context.Update(review);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"ÄÃ¡nh giÃ¡ #{id} Ä‘Ã£ Ä‘Æ°á»£c {(review.IsVisible ? "HIá»†N" : "áº¨N")}!";
            return RedirectToAction(nameof(ManageReviews));
        }

        [HttpPost]
        public async Task<IActionResult> DeleteReview(int id)
        {
            var review = await _context.CourseReviews.FindAsync(id);
            if (review == null) return NotFound();

            _context.CourseReviews.Remove(review);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"ÄÃ¡nh giÃ¡ #{id} Ä‘Ã£ Ä‘Æ°á»£c XÃ“A vÄ©nh viá»…n khá»i há»‡ thá»‘ng.";
            return RedirectToAction(nameof(ManageReviews));
        }
    }
}
