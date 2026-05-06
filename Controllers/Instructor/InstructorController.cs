using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartTutor.Data;
using SmartTutor.Models;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace SmartTutor.Controllers.Instructor
{
    [Authorize(Roles = "Instructor")]
    public class InstructorController : Controller
    {
        private readonly ApplicationDbContext _context;

        public InstructorController(ApplicationDbContext context)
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

        public async Task<IActionResult> Index()
        {
            var instructorId = await GetCurrentInstructorId();
            if (instructorId == null)
            {
                return NotFound("Instructor profile not found.");
            }

            var assignments = await _context.CourseAssignments
                .Include(ca => ca.Course)
                .ThenInclude(c => c.CategoryRef)
                .Where(ca => ca.InstructorID == instructorId)
                .ToListAsync();

            return View(assignments);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateAssignmentStatus(int assignmentId, AssignmentStatus status, string? declineReason)
        {
            var instructorId = await GetCurrentInstructorId();
            var assignment = await _context.CourseAssignments
                .FirstOrDefaultAsync(ca => ca.AssignmentID == assignmentId && ca.InstructorID == instructorId);

            if (assignment != null)
            {
                assignment.Status = status;
                if (status == AssignmentStatus.Declined)
                {
                    assignment.DeclineReason = declineReason;
                }
                else
                {
                    assignment.DeclineReason = null;
                }
                
                await _context.SaveChangesAsync();
                TempData["Success"] = status == AssignmentStatus.Accepted ? "ÄÃ£ cháº¥p nháº­n giáº£ng dáº¡y khÃ³a há»c!" : "ÄÃ£ tá»« chá»‘i giáº£ng dáº¡y.";
            }
            else
            {
                TempData["Error"] = "KhÃ´ng tÃ¬m tháº¥y thÃ´ng tin phÃ¢n cÃ´ng giáº£ng dáº¡y.";
            }

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> CourseDetails(int id)
        {
            var instructorId = await GetCurrentInstructorId();
            
            var assignment = await _context.CourseAssignments
                .FirstOrDefaultAsync(ca => ca.CourseID == id && ca.InstructorID == instructorId && ca.Status == AssignmentStatus.Accepted);

            if (assignment == null)
            {
                return Forbid();
            }

            var course = await _context.Courses
                .Include(c => c.CategoryRef)
                .FirstOrDefaultAsync(c => c.CourseID == id);

            if (course == null) return NotFound();

            course.Lessons = await _context.Lessons
                .Where(l => l.CourseID == id)
                .OrderBy(l => l.OrderNumber)
                .ToListAsync();

            var lessonIds = course.Lessons.Select(l => l.LessonID).ToList();

            var materials = await _context.Materials
                .Where(m => lessonIds.Contains(m.LessonID))
                .ToListAsync();

            var assignmentsList = await _context.StudentAssignments
                .Where(a => lessonIds.Contains(a.LessonID))
                .ToListAsync();

            foreach (var lesson in course.Lessons)
            {
                lesson.Materials = materials.Where(m => m.LessonID == lesson.LessonID).ToList();
                lesson.StudentAssignments = assignmentsList.Where(a => a.LessonID == lesson.LessonID).ToList();
            }

            return View(course);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadMaterial(int lessonId, int courseId, string title, IFormFile file)
        {
            if (file != null && file.Length > 0)
            {
                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "materials");
                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }

                var uniqueFileName = System.Guid.NewGuid().ToString() + "_" + file.FileName;
                var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                var material = new Material
                {
                    LessonID = lessonId,
                    Title = string.IsNullOrEmpty(title) ? file.FileName : title,
                    FilePath = "/uploads/materials/" + uniqueFileName,
                    Type = MaterialType.Document
                };

                _context.Materials.Add(material);
                await _context.SaveChangesAsync();
            }

            TempData["ActiveLessonId"] = lessonId;
            TempData["ActiveTab"] = "materials";
            return RedirectToAction(nameof(CourseDetails), new { id = courseId });
        }

        public async Task<IActionResult> StudentProgress(int id)
        {
            var instructorId = await GetCurrentInstructorId();
            var assignment = await _context.CourseAssignments
                .FirstOrDefaultAsync(ca => ca.CourseID == id && ca.InstructorID == instructorId && ca.Status == AssignmentStatus.Accepted);

            if (assignment == null) return Forbid();

            var course = await _context.Courses.FindAsync(id);
            ViewBag.CourseName = course?.CourseName;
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

            return View(enrollments);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateAssignment(int lessonId, int courseId, string title, AssignmentType type, DateTime? deadline, string description)
        {
            var instructorId = await GetCurrentInstructorId();
            var assignment = new StudentAssignment
            {
                LessonID = lessonId,
                Title = title,
                Type = type,
                Deadline = deadline,
                Description = description
            };

            _context.StudentAssignments.Add(assignment);
            await _context.SaveChangesAsync();

            TempData["Success"] = "ÄÃ£ thÃªm bÃ i táº­p/kiá»ƒm tra thÃ nh cÃ´ng!";
            TempData["ActiveLessonId"] = lessonId;
            TempData["ActiveTab"] = "assignments";
            return RedirectToAction(nameof(CourseDetails), new { id = courseId });
        }

        public async Task<IActionResult> AssignmentDetails(int id)
        {
            var assignment = await _context.StudentAssignments
                .Include(a => a.Lesson)
                .ThenInclude(l => l.Course)
                .Include(a => a.QuizQuestions)
                .Include(a => a.Submissions)
                .ThenInclude(s => s.Student)
                .FirstOrDefaultAsync(a => a.AssignmentID == id);

            if (assignment == null) return NotFound();

            return View(assignment);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddQuizQuestion(int assignmentId, string questionText, string optionA, string optionB, string optionC, string optionD, QuizOption correctOption)
        {
            var question = new QuizQuestion
            {
                AssignmentID = assignmentId,
                QuestionText = questionText,
                OptionA = optionA,
                OptionB = optionB,
                OptionC = optionC,
                OptionD = optionD,
                CorrectOption = correctOption
            };

            _context.QuizQuestions.Add(question);
            await _context.SaveChangesAsync();
            
            TempData["Success"] = "ÄÃ£ thÃªm cÃ¢u há»i tráº¯c nghiá»‡m!";
            return RedirectToAction(nameof(AssignmentDetails), new { id = assignmentId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteQuizQuestion(int id, int assignmentId)
        {
            var q = await _context.QuizQuestions.FindAsync(id);
            if (q != null)
            {
                _context.QuizQuestions.Remove(q);
                await _context.SaveChangesAsync();
                TempData["Success"] = "ÄÃ£ xÃ³a cÃ¢u há»i!";
            }
            return RedirectToAction(nameof(AssignmentDetails), new { id = assignmentId });
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAssignment(int id, int courseId)
        {
            var assignment = await _context.StudentAssignments.FindAsync(id);
            if (assignment != null)
            {
                TempData["ActiveLessonId"] = assignment.LessonID;
                TempData["ActiveTab"] = "assignments";
                _context.StudentAssignments.Remove(assignment);
                await _context.SaveChangesAsync();
                TempData["Success"] = "ÄÃ£ xÃ³a BÃ i táº­p/Kiá»ƒm tra!";
            }
            return RedirectToAction(nameof(CourseDetails), new { id = courseId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GradeSubmission(int submissionId, decimal grade, string feedback, int assignmentId)
        {
            var submission = await _context.Submissions
                .Include(s => s.Assignment)
                .FirstOrDefaultAsync(s => s.SubmissionID == submissionId);

            if (submission != null)
            {
                if ((int)submission.Assignment.Type != 1 || submission.Assignment.QuizQuestions.Any()) 
                {
                    TempData["Error"] = "â›” Lá»—i: Há»‡ thá»‘ng nháº­n diá»‡n Ä‘Ã¢y lÃ  bÃ i táº­p tráº¯c nghiá»‡m (cÃ³ cÃ¢u há»i tráº¯c nghiá»‡m). Vui lÃ²ng Ä‘á»ƒ há»‡ thá»‘ng tá»± Ä‘á»™ng cháº¥m Ä‘iá»ƒm.";
                    return RedirectToAction(nameof(AssignmentDetails), new { id = assignmentId });
                }

                submission.Grade = grade;
                submission.Feedback = feedback;
                await _context.SaveChangesAsync();
                TempData["Success"] = "âœ… ÄÃ£ lÆ°u Ä‘iá»ƒm vÃ  nháº­n xÃ©t bÃ i Tá»± luáº­n thÃ nh cÃ´ng!";
            }
            return RedirectToAction(nameof(AssignmentDetails), new { id = assignmentId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteMaterial(int id, int courseId)
        {
            var instructorId = await GetCurrentInstructorId();
            
            var assignment = await _context.CourseAssignments
                .FirstOrDefaultAsync(ca => ca.CourseID == courseId && ca.InstructorID == instructorId && ca.Status == AssignmentStatus.Accepted);

            if (assignment == null) return Forbid();

            var material = await _context.Materials.FindAsync(id);
            if (material != null)
            {
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", material.FilePath.TrimStart('/'));
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }

                TempData["ActiveLessonId"] = material.LessonID;
                TempData["ActiveTab"] = "materials";
                _context.Materials.Remove(material);
                await _context.SaveChangesAsync();
                TempData["Success"] = "ÄÃ£ xÃ³a tÃ i liá»‡u thÃ nh cÃ´ng!";
            }
            
            return RedirectToAction(nameof(CourseDetails), new { id = courseId });
        }
        public async Task<IActionResult> TeachingSchedule()
        {
            var instructorId = await GetCurrentInstructorId();
            if (instructorId == null) return NotFound("Instructor profile not found.");

            var lessons = await _context.Lessons
                .Include(l => l.Course)
                .Where(l => l.LessonDate != null
                    && l.Course.CourseAssignments.Any(ca => ca.InstructorID == instructorId && ca.Status == AssignmentStatus.Accepted))
                .OrderBy(l => l.LessonDate)
                .ToListAsync();

            return View(lessons);
        }
    }
}
