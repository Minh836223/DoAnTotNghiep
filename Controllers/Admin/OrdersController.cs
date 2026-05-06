using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartTutor.Data;
using SmartTutor.Models;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace SmartTutor.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    public class OrdersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public OrdersController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var orders = await _context.Orders
                .Include(o => o.Student)
                .Include(o => o.Course)
                .Where(o => o.PaymentStatus != PaymentStatus.Pending)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            ViewBag.WaitingCount = orders.Count(o => o.PaymentStatus == PaymentStatus.Partial);
            return View(orders);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int orderId)
        {
            var order = await _context.Orders.FindAsync(orderId);
            if (order == null) return NotFound();

            order.PaymentStatus = PaymentStatus.Completed;
            order.PaidAmount = order.TotalPrice;

            var existingEnrollment = await _context.Enrollments
                .FirstOrDefaultAsync(e => e.StudentID == order.StudentID && e.CourseID == order.CourseID);

            if (existingEnrollment == null)
            {
                _context.Enrollments.Add(new Enrollment
                {
                    StudentID = order.StudentID,
                    CourseID = order.CourseID,
                    OrderID = order.OrderID,
                    EnrolledAt = DateTime.Now,
                    Status = EnrollmentStatus.Active
                });
            }
            else
            {
                existingEnrollment.Status = EnrollmentStatus.Active;
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = $"âœ… ÄÃ£ duyá»‡t Ä‘Æ¡n hÃ ng #{orderId}. Há»c viÃªn Ä‘Ã£ Ä‘Æ°á»£c kÃ­ch hoáº¡t quyá»n há»c!";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int orderId)
        {
            var order = await _context.Orders.FindAsync(orderId);
            if (order == null) return NotFound();

            order.PaymentStatus = PaymentStatus.Rejected;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"âŒ ÄÃ£ tá»« chá»‘i Ä‘Æ¡n hÃ ng #{orderId}. Tráº¡ng thÃ¡i Ä‘Ã£ Ä‘Æ°á»£c Ä‘áº·t láº¡i.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RecordPayment(int orderId, decimal amountPaid)
        {
            var order = await _context.Orders.FindAsync(orderId);
            if (order != null && amountPaid > 0)
            {
                order.PaidAmount += amountPaid;

                if (order.PaidAmount >= order.TotalPrice)
                {
                    order.PaymentStatus = PaymentStatus.Completed;
                    order.PaidAmount = order.TotalPrice;
                }
                else
                {
                    order.PaymentStatus = PaymentStatus.Partial;
                }

                if (order.PaymentStatus == PaymentStatus.Completed)
                {
                    var existingEnrollment = await _context.Enrollments
                        .AnyAsync(e => e.OrderID == order.OrderID);
                    if (!existingEnrollment)
                    {
                        _context.Enrollments.Add(new Enrollment
                        {
                            StudentID = order.StudentID,
                            CourseID = order.CourseID,
                            OrderID = order.OrderID,
                            Status = EnrollmentStatus.Active,
                            EnrolledAt = DateTime.Now
                        });
                    }
                }

                var adminUserIdStr = User.Claims.FirstOrDefault(c => c.Type == "UserId")?.Value;
                int adminId = int.Parse(adminUserIdStr ?? "0");

                _context.Payments.Add(new Payment
                {
                    OrderID = order.OrderID,
                    Amount = amountPaid,
                    PaymentMethod = "Manual Transfer",
                    Note = "Recorded by Admin in Order Mgmt",
                    PaidAt = DateTime.Now,
                    CreatedBy = adminId > 0 ? adminId : order.StudentID
                });

                await _context.SaveChangesAsync();
                TempData["Success"] = $"ðŸ’° ÄÃ£ ghi nháº­n thanh toÃ¡n {amountPaid:N0} VNÄ cho Ä‘Æ¡n hÃ ng #{orderId}.";
            }

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Invoice(int id)
        {
            var order = await _context.Orders
                .Include(o => o.Student)
                .Include(o => o.Course)
                    .ThenInclude(c => c.CategoryRef)
                .Include(o => o.Payments)
                .FirstOrDefaultAsync(o => o.OrderID == id);

            if (order == null) return NotFound();

            if (string.IsNullOrEmpty(order.InvoiceNumber))
            {
                order.InvoiceNumber = $"ST-{order.OrderDate:yyyyMMdd}-{order.OrderID:D4}";
                order.ExportedDate = DateTime.Now;
                await _context.SaveChangesAsync();
            }

            var settings = await _context.SystemSettings.ToDictionaryAsync(s => s.Key, s => s.Value);
            ViewBag.CompanyName = settings.GetValueOrDefault("CompanyName", "SmartTutor Education Center");
            ViewBag.CompanyAddress = settings.GetValueOrDefault("CompanyAddress", "123 ÄÆ°á»ng ABC, HÃ  Ná»™i");
            ViewBag.CompanyPhone = settings.GetValueOrDefault("CompanyPhone", "0912.345.678");

            return View(order);
        }
    }
}
