using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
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
    public class LessonsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public LessonsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(int courseId)
        {
            var course = await _context.Courses.FindAsync(courseId);
            if (course == null) return NotFound();

            ViewBag.CourseId = courseId;
            ViewBag.CourseName = course.CourseName;

            var lessons = await _context.Lessons
                .Where(l => l.CourseID == courseId)
                .OrderBy(l => l.OrderNumber)
                .ToListAsync();

            return View(lessons);
        }

        public IActionResult Create(int courseId)
        {
            ViewBag.CourseId = courseId;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("LessonID,CourseID,Title,Description,OrderNumber,MeetingLink,RecordLink,LessonDate,IsPreview")] Lesson lesson, IEnumerable<IFormFile> materialFiles)
        {
            ModelState.Remove("Course");
            ModelState.Remove("Materials");
            ModelState.Remove("StudentAssignments");
            ModelState.Remove("StudentProgresses");

            if (ModelState.IsValid)
            {
                _context.Add(lesson);
                await _context.SaveChangesAsync();

                if (materialFiles != null && materialFiles.Any())
                {
                    var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "materials");
                    if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

                    foreach (var file in materialFiles)
                    {
                        if (file.Length > 0)
                        {
                            var uniqueFileName = Guid.NewGuid().ToString() + "_" + file.FileName;
                            var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                            using (var stream = new FileStream(filePath, FileMode.Create))
                            {
                                await file.CopyToAsync(stream);
                            }

                            var material = new Material
                            {
                                LessonID = lesson.LessonID,
                                Title = file.FileName,
                                FilePath = "/uploads/materials/" + uniqueFileName,
                                Type = MaterialType.Document
                            };
                            _context.Materials.Add(material);
                        }
                    }
                    await _context.SaveChangesAsync();
                }

                TempData["Success"] = "ThÃªm bÃ i há»c vÃ  tÃ i liá»‡u thÃ nh cÃ´ng!";
                return RedirectToAction(nameof(Index), new { courseId = lesson.CourseID });
            }
            ViewBag.CourseId = lesson.CourseID;
            TempData["Error"] = "Vui lÃ²ng kiá»ƒm tra láº¡i thÃ´ng tin bÃ i há»c.";
            return View(lesson);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var lesson = await _context.Lessons.Include(l => l.Materials).FirstOrDefaultAsync(l => l.LessonID == id);
            if (lesson == null) return NotFound();

            ViewBag.CourseId = lesson.CourseID;
            return View(lesson);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("LessonID,CourseID,Title,Description,OrderNumber,MeetingLink,RecordLink,LessonDate,IsPreview")] Lesson lesson, IEnumerable<IFormFile> materialFiles)
        {
            if (id != lesson.LessonID) return NotFound();

            ModelState.Remove("Course");
            ModelState.Remove("Materials");
            ModelState.Remove("StudentAssignments");
            ModelState.Remove("StudentProgresses");
            ModelState.Remove("materialFiles");

            if (ModelState.IsValid)
            {
                try
                {
                    var existingLesson = await _context.Lessons.FindAsync(id);
                    if (existingLesson == null) return NotFound();

                    existingLesson.Title = lesson.Title;
                    existingLesson.Description = lesson.Description;
                    existingLesson.OrderNumber = lesson.OrderNumber;
                    existingLesson.MeetingLink = lesson.MeetingLink;
                    existingLesson.RecordLink = lesson.RecordLink;
                    existingLesson.LessonDate = lesson.LessonDate;
                    existingLesson.CourseID = lesson.CourseID;
                    existingLesson.IsPreview = lesson.IsPreview;
                    
                    if (materialFiles != null && materialFiles.Any())
                    {
                        var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "materials");
                        if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

                        foreach (var file in materialFiles)
                        {
                            if (file.Length > 0)
                            {
                                var uniqueFileName = Guid.NewGuid().ToString() + "_" + file.FileName;
                                var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                                using (var stream = new FileStream(filePath, FileMode.Create))
                                {
                                    await file.CopyToAsync(stream);
                                }

                                var material = new Material
                                {
                                    LessonID = existingLesson.LessonID,
                                    Title = file.FileName,
                                    FilePath = "/uploads/materials/" + uniqueFileName,
                                    Type = MaterialType.Document
                                };
                                _context.Materials.Add(material);
                            }
                        }
                    }

                    _context.Update(existingLesson);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Cáº­p nháº­t bÃ i há»c thÃ nh cÃ´ng!";
                    return RedirectToAction(nameof(Index), new { courseId = existingLesson.CourseID });
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!LessonExists(lesson.LessonID)) return NotFound();
                    else throw;
                }
                catch (Exception ex)
                {
                    TempData["Error"] = "CÃ³ lá»—i xáº£y ra: " + ex.Message;
                }
            }
            ViewBag.CourseId = lesson.CourseID;
            TempData["Error"] = "Vui lÃ²ng kiá»ƒm tra láº¡i thÃ´ng tin bÃ i há»c.";
            return View(lesson);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var lesson = await _context.Lessons.FindAsync(id);
            var courseId = lesson?.CourseID;
            if (lesson != null)
            {
                _context.Lessons.Remove(lesson);
                await _context.SaveChangesAsync();
                TempData["Success"] = "XÃ³a bÃ i há»c thÃ nh cÃ´ng!";
            }
            return RedirectToAction(nameof(Index), new { courseId = courseId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteMaterial(int id)
        {
            var material = await _context.Materials.FindAsync(id);
            if (material != null)
            {
                var lessonId = material.LessonID;

                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", material.FilePath.TrimStart('/'));
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }

                _context.Materials.Remove(material);
                await _context.SaveChangesAsync();
                TempData["Success"] = "XÃ³a tÃ i liá»‡u thÃ nh cÃ´ng!";
                return RedirectToAction(nameof(Edit), new { id = lessonId });
            }
            return NotFound();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TogglePreview(int id, int courseId)
        {
            var lesson = await _context.Lessons.FindAsync(id);
            if (lesson == null) return NotFound();

            if (!lesson.IsPreview)
            {
                var previewCount = await _context.Lessons
                    .CountAsync(l => l.CourseID == lesson.CourseID && l.IsPreview);

                if (previewCount >= 2)
                {
                    TempData["Error"] = "Má»—i khÃ³a há»c chá»‰ Ä‘Æ°á»£c phÃ©p tá»‘i Ä‘a 2 bÃ i há»c thá»­. Vui lÃ²ng bá» Ä‘Ã¡nh dáº¥u bÃ i hiá»‡n táº¡i trÆ°á»›c.";
                    return RedirectToAction(nameof(Index), new { courseId });
                }
            }

            lesson.IsPreview = !lesson.IsPreview;
            _context.Update(lesson);
            await _context.SaveChangesAsync();

            TempData["Success"] = lesson.IsPreview
                ? $"BÃ i '{lesson.Title}' Ä‘Ã£ Ä‘Æ°á»£c Ä‘áº·t lÃ m há»c thá»­."
                : $"BÃ i '{lesson.Title}' Ä‘Ã£ bá» cháº¿ Ä‘á»™ há»c thá»­.";

            return RedirectToAction(nameof(Index), new { courseId });
        }

        private bool LessonExists(int id)
        {
            return _context.Lessons.Any(e => e.LessonID == id);
        }
    }
}
