using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SmartTutor.Data;
using SmartTutor.Models;
using System;
using System.Linq;
using System.Threading.Tasks;
using SmartTutor.Services;

namespace SmartTutor.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    public class CourseAssignmentsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService;

        public CourseAssignmentsController(ApplicationDbContext context, IEmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        public async Task<IActionResult> Index(int courseId)
        {
            var course = await _context.Courses.FindAsync(courseId);
            if (course == null) return NotFound();

            ViewBag.CourseId = courseId;
            ViewBag.CourseName = course.CourseName;

            var assignments = await _context.CourseAssignments
                .Include(c => c.Instructor)
                .ThenInclude(i => i.User)
                .Where(c => c.CourseID == courseId)
                .ToListAsync();

            return View(assignments);
        }

        public IActionResult Create(int courseId)
        {
            ViewBag.CourseId = courseId;
            
            var instructors = _context.Instructors
                .Include(i => i.User)
                .Select(i => new {
                    InstructorID = i.InstructorID,
                    FullName = i.User.FullName + " (" + i.User.Email + ")"
                }).ToList();

            ViewData["InstructorID"] = new SelectList(instructors, "InstructorID", "FullName");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("AssignmentID,CourseID,InstructorID,CommissionRate")] CourseAssignment assignment)
        {
            ModelState.Remove("Course");
            ModelState.Remove("Instructor");

            if (ModelState.IsValid)
            {
                if (await _context.CourseAssignments.AnyAsync(ca => ca.CourseID == assignment.CourseID && ca.InstructorID == assignment.InstructorID))
                {
                    ModelState.AddModelError("", "Giáº£ng viÃªn nÃ y Ä‘Ã£ Ä‘Æ°á»£c phÃ¢n cÃ´ng vÃ o khÃ³a há»c.");
                }
                else
                {
                    assignment.AssignedAt = DateTime.Now;
                    assignment.Status = AssignmentStatus.Pending; // Tráº¡ng thÃ¡i chá» xÃ¡c nháº­n
                    _context.Add(assignment);
                    await _context.SaveChangesAsync();

                    var instructor = await _context.Instructors.Include(i => i.User).FirstOrDefaultAsync(i => i.InstructorID == assignment.InstructorID);
                    var course = await _context.Courses.FindAsync(assignment.CourseID);
                    if (instructor != null && course != null)
                    {
                        var subject = "Lá»i má»i giáº£ng dáº¡y khÃ³a há»c má»›i: " + course.CourseName;
                        var loginUrl = Url.Action("Login", "Portal", null, Request.Scheme);
                        var body = $@"
                            <h3>Xin chÃ o {instructor.User.FullName},</h3>
                            <p>Báº¡n vá»«a nháº­n Ä‘Æ°á»£c lá»i má»i giáº£ng dáº¡y khÃ³a há»c: <strong>{course.CourseName}</strong></p>
                            <p>Vui lÃ²ng Ä‘Äƒng nháº­p vÃ o há»‡ thá»‘ng Ä‘á»ƒ xÃ¡c nháº­n hoáº·c tá»« chá»‘i:</p>
                            <a href='{loginUrl}' style='padding: 10px 20px; background-color: #0d6efd; color: white; text-decoration: none; border-radius: 5px;'>Äi Ä‘áº¿n trang quáº£n trá»‹</a>
                            <br/><br/>
                            <p>TrÃ¢n trá»ng,<br/>SmartTutor Team</p>";
                        
                        await _emailService.SendEmailAsync(instructor.User.Email, subject, body);
                    }
                    
                    TempData["Success"] = "ÄÃ£ gÃ¡n vÃ  gá»­i email thÃ´ng bÃ¡o cho giáº£ng viÃªn!";
                    return RedirectToAction("Index", "Courses");
                }
            }

            ViewBag.CourseId = assignment.CourseID;
            var instructors = _context.Instructors.Include(i => i.User).Select(i => new { InstructorID = i.InstructorID, FullName = i.User.FullName }).ToList();
            ViewData["InstructorID"] = new SelectList(instructors, "InstructorID", "FullName", assignment.InstructorID);
            
            return View(assignment);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var assignment = await _context.CourseAssignments.FindAsync(id);
            var courseId = assignment?.CourseID;
            if (assignment != null)
            {
                _context.CourseAssignments.Remove(assignment);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index), new { courseId = courseId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResendInvitation(int id)
        {
            var assignment = await _context.CourseAssignments
                .Include(ca => ca.Instructor)
                .ThenInclude(i => i.User)
                .Include(ca => ca.Course)
                .FirstOrDefaultAsync(ca => ca.AssignmentID == id);

            if (assignment == null) return NotFound();

            var subject = "Gá»­i láº¡i: Lá»i má»i giáº£ng dáº¡y khÃ³a há»c: " + assignment.Course.CourseName;
            var loginUrl = Url.Action("Login", "Portal", null, Request.Scheme);
            var body = $@"
                <h3>Xin chÃ o {assignment.Instructor.User.FullName},</h3>
                <p>ChÃºng tÃ´i gá»­i láº¡i lá»i má»i giáº£ng dáº¡y khÃ³a há»c: <strong>{assignment.Course.CourseName}</strong></p>
                <p>Vui lÃ²ng Ä‘Äƒng nháº­p vÃ o há»‡ thá»‘ng Ä‘á»ƒ xÃ¡c nháº­n hoáº·c tá»« chá»‘i:</p>
                <a href='{loginUrl}' style='padding: 10px 20px; background-color: #0d6efd; color: white; text-decoration: none; border-radius: 5px;'>Äi Ä‘áº¿n trang quáº£n trá»‹</a>
                <br/><br/>
                <p>TrÃ¢n trá»ng,<br/>SmartTutor Team</p>";
            
            await _emailService.SendEmailAsync(assignment.Instructor.User.Email, subject, body);

            TempData["Success"] = "ÄÃ£ gá»­i láº¡i email thÃ´ng bÃ¡o tá»›i: " + assignment.Instructor.User.Email;
            return RedirectToAction(nameof(Index), new { courseId = assignment.CourseID });
        }
        [HttpGet]
        public async Task<IActionResult> CheckScheduleConflict(int courseId, int instructorId)
        {
            var newCourseLessons = await _context.Lessons
                .Where(l => l.CourseID == courseId && l.LessonDate != null)
                .Select(l => new { l.LessonID, l.Title, l.LessonDate })
                .ToListAsync();

            if (!newCourseLessons.Any())
                return Json(new { hasConflict = false, conflicts = Array.Empty<object>() });

            var newDates = newCourseLessons.Select(l => l.LessonDate!.Value.Date).ToList();

            var conflictingLessons = await _context.Lessons
                .Include(l => l.Course)
                .Where(l => l.LessonDate != null
                    && l.CourseID != courseId
                    && l.Course.CourseAssignments.Any(ca => ca.InstructorID == instructorId
                        && (ca.Status == AssignmentStatus.Accepted || ca.Status == AssignmentStatus.Pending)))
                .ToListAsync();

            var conflicts = new System.Collections.Generic.List<object>();
            foreach (var newLesson in newCourseLessons)
            {
                var matchingConflicts = conflictingLessons
                    .Where(cl => cl.LessonDate!.Value.Date == newLesson.LessonDate!.Value.Date)
                    .ToList();

                foreach (var conflict in matchingConflicts)
                {
                    conflicts.Add(new
                    {
                        date = newLesson.LessonDate!.Value.ToString("dd/MM/yyyy"),
                        newTime = newLesson.LessonDate!.Value.ToString("HH:mm"),
                        existingTime = conflict.LessonDate!.Value.ToString("HH:mm"),
                        newLesson = newLesson.Title,
                        existingLesson = conflict.Title,
                        existingCourse = conflict.Course?.CourseName
                    });
                }
            }

            return Json(new { hasConflict = conflicts.Any(), conflicts });
        }
    }
}
