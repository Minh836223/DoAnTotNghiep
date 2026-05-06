using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SmartTutor.Data;
using SmartTutor.Models;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace SmartTutor.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    public class CoursesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CoursesController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var courses = _context.Courses
                .Include(c => c.CategoryRef)
                .Include(c => c.Enrollments.Where(e => e.Status == EnrollmentStatus.Active));
            return View(await courses.ToListAsync());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var course = await _context.Courses.FindAsync(id);
            if (course != null)
            {
                course.IsActive = !course.IsActive;
                await _context.SaveChangesAsync();
                TempData["Success"] = $"ÄÃ£ {(course.IsActive ? "HIá»†N" : "áº¨N")} khÃ³a há»c thÃ nh cÃ´ng!";
            }
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> CourseProgress(int id)
        {
            var course = await _context.Courses.FindAsync(id);
            if (course == null) return NotFound();
            
            ViewBag.CourseName = course.CourseName;
            ViewBag.CourseId = id;

            var enrollments = await _context.Enrollments
                .Include(e => e.Student)
                .Where(e => e.CourseID == id && e.Status == EnrollmentStatus.Active)
                .ToListAsync();

            var courseAssignments = await _context.StudentAssignments
                .Include(a => a.Lesson)
                .Where(a => a.Lesson.CourseID == id)
                .ToListAsync();
            
            var assignmentIds = courseAssignments.Select(a => a.AssignmentID).ToList();

            var submissions = await _context.Submissions
                .Where(s => assignmentIds.Contains(s.AssignmentID))
                .ToListAsync();

            var lessonIds = await _context.Lessons.Where(l => l.CourseID == id).Select(l => l.LessonID).ToListAsync();
            var allCompletions = await _context.LessonCompletions.Where(c => lessonIds.Contains(c.LessonID)).ToListAsync();
            
            ViewBag.TotalLessons = lessonIds.Count;
            ViewBag.AllCompletions = allCompletions;
            ViewBag.Assignments = courseAssignments;
            ViewBag.Submissions = submissions;

            return View("~/Views/Instructor/StudentProgress.cshtml", enrollments);
        }

        public IActionResult Create()
        {
            ViewData["CategoryID"] = new SelectList(_context.Categories, "CategoryID", "CategoryName");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("CourseID,CategoryID,CourseCode,CourseName,Description,Price,IsActive,MaxStudents")] Course course, IFormFile thumbnailFile)
        {
            ModelState.Remove("CategoryRef");
            ModelState.Remove("Category");
            ModelState.Remove("Tags");
            ModelState.Remove("Thumbnail");
            ModelState.Remove("Lessons");
            ModelState.Remove("CourseDiscounts");
            ModelState.Remove("CourseAssignments");
            ModelState.Remove("Orders");
            ModelState.Remove("Enrollments");
            ModelState.Remove("CourseReviews");

            if (ModelState.IsValid)
            {
                if (!string.IsNullOrEmpty(course.CourseCode) && _context.Courses.Any(c => c.CourseCode == course.CourseCode))
                {
                    ModelState.AddModelError("CourseCode", "MÃ£ khÃ³a há»c nÃ y Ä‘Ã£ tá»“n táº¡i trong há»‡ thá»‘ng. Vui lÃ²ng chá»n mÃ£ khÃ¡c!");
                    ViewData["CategoryID"] = new SelectList(_context.Categories, "CategoryID", "CategoryName", course.CategoryID);
                    TempData["Error"] = "Lá»—i: MÃ£ khÃ³a há»c bá»‹ trÃ¹ng láº·p.";
                    return View(course);
                }

                try
                {
                    if (thumbnailFile != null && thumbnailFile.Length > 0)
                    {
                        var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "courses");
                        if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

                        var uniqueFileName = Guid.NewGuid().ToString() + "_" + thumbnailFile.FileName;
                        var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await thumbnailFile.CopyToAsync(stream);
                        }
                        course.Thumbnail = "/uploads/courses/" + uniqueFileName;
                    }

                    _context.Add(course);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "ThÃªm khÃ³a há»c má»›i thÃ nh cÃ´ng!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    TempData["Error"] = "CÃ³ lá»—i xáº£y ra khi lÆ°u khÃ³a há»c: " + ex.Message;
                }
            }
            
            ViewData["CategoryID"] = new SelectList(_context.Categories, "CategoryID", "CategoryName", course.CategoryID);
            TempData["Error"] = "Vui lÃ²ng kiá»ƒm tra láº¡i thÃ´ng tin nháº­p vÃ o.";
            return View(course);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var course = await _context.Courses.FindAsync(id);
            if (course == null)
            {
                return NotFound();
            }
            ViewData["CategoryID"] = new SelectList(_context.Categories, "CategoryID", "CategoryName", course.CategoryID);
            return View(course);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("CourseID,CategoryID,CourseCode,CourseName,Description,Thumbnail,Price,IsActive,MaxStudents")] Course course, IFormFile thumbnailFile)
        {
            if (id != course.CourseID)
            {
                return NotFound();
            }

            ModelState.Remove("CategoryRef");
            ModelState.Remove("Category");
            ModelState.Remove("Tags");
            ModelState.Remove("Lessons");
            ModelState.Remove("CourseDiscounts");
            ModelState.Remove("CourseAssignments");
            ModelState.Remove("Orders");
            ModelState.Remove("Enrollments");
            ModelState.Remove("CourseReviews");
            ModelState.Remove("thumbnailFile");

            if (ModelState.IsValid)
            {
                if (!string.IsNullOrEmpty(course.CourseCode) && _context.Courses.Any(c => c.CourseCode == course.CourseCode && c.CourseID != id))
                {
                    ModelState.AddModelError("CourseCode", "MÃ£ khÃ³a há»c nÃ y Ä‘Ã£ tá»“n táº¡i trong há»‡ thá»‘ng. Vui lÃ²ng chá»n mÃ£ khÃ¡c!");
                    ViewData["CategoryID"] = new SelectList(_context.Categories, "CategoryID", "CategoryName", course.CategoryID);
                    TempData["Error"] = "Lá»—i: MÃ£ khÃ³a há»c bá»‹ trÃ¹ng láº·p.";
                    return View(course);
                }

                try
                {
                    var existingCourse = await _context.Courses.FindAsync(id);
                    if (existingCourse == null)
                    {
                        return NotFound();
                    }

                    existingCourse.CourseName = course.CourseName;
                    existingCourse.CategoryID = course.CategoryID;
                    existingCourse.Description = course.Description;
                    existingCourse.Price = course.Price;
                    existingCourse.IsActive = course.IsActive;
                    existingCourse.MaxStudents = course.MaxStudents;
                    existingCourse.CourseCode = course.CourseCode;

                    if (thumbnailFile != null && thumbnailFile.Length > 0)
                    {
                        var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "courses");
                        if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

                        var uniqueFileName = Guid.NewGuid().ToString() + "_" + thumbnailFile.FileName;
                        var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await thumbnailFile.CopyToAsync(stream);
                        }
                        existingCourse.Thumbnail = "/uploads/courses/" + uniqueFileName;
                    }

                    _context.Update(existingCourse);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Cáº­p nháº­t khÃ³a há»c thÃ nh cÃ´ng!";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!CourseExists(course.CourseID))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                catch (Exception ex)
                {
                    TempData["Error"] = "CÃ³ lá»—i xáº£y ra: " + ex.Message;
                }
            }
            
            ViewData["CategoryID"] = new SelectList(_context.Categories, "CategoryID", "CategoryName", course.CategoryID);
            TempData["Error"] = "Vui lÃ²ng kiá»ƒm tra láº¡i thÃ´ng tin nháº­p vÃ o.";
            return View(course);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var course = await _context.Courses.FindAsync(id);
            if (course != null)
            {
                _context.Courses.Remove(course);
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "ÄÃ£ xÃ³a khÃ³a há»c thÃ nh cÃ´ng!";
            return RedirectToAction(nameof(Index));
        }

        private bool CourseExists(int id)
        {
            return _context.Courses.Any(e => e.CourseID == id);
        }
    }
}
