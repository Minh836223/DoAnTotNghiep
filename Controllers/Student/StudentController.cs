using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartTutor.Data;
using SmartTutor.Models;
using SmartTutor.Services;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace SmartTutor.Controllers.Student
{
    [Authorize(Roles = "Student")]
    public class StudentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly RecommendationService _recommendationService;

        public StudentController(ApplicationDbContext context, RecommendationService recommendationService)
        {
            _context = context;
            _recommendationService = recommendationService;
        }

        private int GetCurrentUserId()
        {
            var userIdStr = User.Claims.FirstOrDefault(c => c.Type == "UserId")?.Value;
            return int.Parse(userIdStr ?? "0");
        }

        public async Task<IActionResult> Checkout(int courseId)
        {
            var course = await _context.Courses.FindAsync(courseId);
            if (course == null) return NotFound();

            var studentId = GetCurrentUserId();
            
            var existingOrder = await _context.Orders
                .FirstOrDefaultAsync(o => o.StudentID == studentId && o.CourseID == courseId);

            if (existingOrder != null)
            {
                if (existingOrder.PaymentStatus == PaymentStatus.Completed)
                {
                    TempData["Message"] = "Báº¡n Ä‘Ã£ sá»Ÿ há»¯u khÃ³a há»c nÃ y.";
                    return RedirectToAction(nameof(MyLearning));
                }

                var existingSettings = await _context.SystemSettings.ToDictionaryAsync(s => s.Key, s => s.Value);
                ViewBag.BankName = existingSettings.ContainsKey("BankName") ? existingSettings["BankName"] : "ChÆ°a cáº¥u hÃ¬nh";
                ViewBag.BankAccountNumber = existingSettings.ContainsKey("BankAccountNumber") ? existingSettings["BankAccountNumber"] : "ChÆ°a cáº¥u hÃ¬nh";
                ViewBag.BankAccountHolder = existingSettings.ContainsKey("BankAccountHolder") ? existingSettings["BankAccountHolder"] : "ChÆ°a cáº¥u hÃ¬nh";

                return View("CheckoutConfirm", existingOrder);
            }

            var currentEnrollmentCount = await _context.Enrollments
                .CountAsync(e => e.CourseID == courseId && e.Status == EnrollmentStatus.Active);
            
            if (currentEnrollmentCount >= course.MaxStudents)
            {
                TempData["ErrorMsg"] = $"Ráº¥t tiáº¿c! KhÃ³a há»c nÃ y Ä‘Ã£ Ä‘áº¡t giá»›i háº¡n tá»‘i Ä‘a ({course.MaxStudents}) há»c viÃªn. Vui lÃ²ng chá»n khÃ³a há»c khÃ¡c.";
                return RedirectToAction("CourseDetails", "Home", new { id = courseId });
            }

            var order = new Order
            {
                StudentID = studentId,
                CourseID = courseId,
                TotalPrice = course.Price,
                OrderDate = DateTime.Now
            };

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            var settings = await _context.SystemSettings.ToDictionaryAsync(s => s.Key, s => s.Value);
            ViewBag.BankName = settings.ContainsKey("BankName") ? settings["BankName"] : "ChÆ°a cáº¥u hÃ¬nh";
            ViewBag.BankAccountNumber = settings.ContainsKey("BankAccountNumber") ? settings["BankAccountNumber"] : "ChÆ°a cáº¥u hÃ¬nh";
            ViewBag.BankAccountHolder = settings.ContainsKey("BankAccountHolder") ? settings["BankAccountHolder"] : "ChÆ°a cáº¥u hÃ¬nh";

            return View("CheckoutConfirm", order);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmPayment(int orderId)
        {
            var studentId = GetCurrentUserId();
            var order = await _context.Orders
                .FirstOrDefaultAsync(o => o.OrderID == orderId && o.StudentID == studentId);

            if (order == null) return NotFound();

            if (order.PaymentStatus != PaymentStatus.Completed)
            {
                order.PaymentStatus = PaymentStatus.Partial;
                await _context.SaveChangesAsync();
                TempData["SuccessMsg"] = "Cáº£m Æ¡n! ChÃºng tÃ´i Ä‘Ã£ ghi nháº­n yÃªu cáº§u xÃ¡c nháº­n thanh toÃ¡n cá»§a báº¡n. Admin sáº½ kiá»ƒm tra trong thá»i gian sá»›m nháº¥t.";
            }

            var settings = await _context.SystemSettings.ToDictionaryAsync(s => s.Key, s => s.Value);
            ViewBag.BankName = settings.ContainsKey("BankName") ? settings["BankName"] : "ChÆ°a cáº¥u hÃ¬nh";
            ViewBag.BankAccountNumber = settings.ContainsKey("BankAccountNumber") ? settings["BankAccountNumber"] : "ChÆ°a cáº¥u hÃ¬nh";
            ViewBag.BankAccountHolder = settings.ContainsKey("BankAccountHolder") ? settings["BankAccountHolder"] : "ChÆ°a cáº¥u hÃ¬nh";

            return View("CheckoutConfirm", order);
        }

        public async Task<IActionResult> MyLearning()
        {
            var studentId = GetCurrentUserId();

            var enrollments = await _context.Enrollments
                .Include(e => e.Course)
                .ThenInclude(c => c.Lessons)
                .ThenInclude(l => l.StudentAssignments)
                .Where(e => e.StudentID == studentId && e.Status == EnrollmentStatus.Active)
                .ToListAsync();

            var courseProgressDict = new System.Collections.Generic.Dictionary<int, double>();
            var allCompletions = await _context.LessonCompletions.Where(c => c.StudentID == studentId).ToListAsync();
            var allSubmissions = await _context.Submissions.Where(s => s.StudentID == studentId).ToListAsync();

            foreach(var enrollment in enrollments)
            {
                var lessons = enrollment.Course.Lessons;
                int totalLessonsAndAssignments = lessons.Count + lessons.Sum(l => l.StudentAssignments.Count);
                if (totalLessonsAndAssignments == 0) {
                    courseProgressDict[enrollment.CourseID] = 0;
                    continue;
                }
                
                var lessonIds = lessons.Select(l => l.LessonID).ToList();
                int completedLessons = allCompletions.Count(c => lessonIds.Contains(c.LessonID));
                
                var assignmentIds = lessons.SelectMany(l => l.StudentAssignments.Select(sa => sa.AssignmentID)).ToList();
                int submittedAssignments = allSubmissions.Count(s => assignmentIds.Contains(s.AssignmentID));
                
                courseProgressDict[enrollment.CourseID] = ((double)(completedLessons + submittedAssignments) / totalLessonsAndAssignments) * 100;
            }
            ViewBag.CourseProgress = courseProgressDict;

            ViewBag.Recommendations = await _recommendationService.GetRecommendationsForStudentAsync(studentId);

            return View(enrollments);
        }

        public async Task<IActionResult> Study(int id, int? lessonId)
        {
            var studentId = GetCurrentUserId();
            var enrollment = await _context.Enrollments
                .Include(e => e.Course)
                .FirstOrDefaultAsync(e => e.StudentID == studentId && e.CourseID == id && e.Status == EnrollmentStatus.Active);

            if (enrollment == null) return Forbid();

            var lessons = await _context.Lessons
                .Include(l => l.Materials)
                .Include(l => l.StudentAssignments)
                .Where(l => l.CourseID == id)
                .OrderBy(l => l.OrderNumber)
                .ToListAsync();
            
            enrollment.Course.Lessons = lessons;


            var currentLesson = lessonId.HasValue 
                ? lessons.FirstOrDefault(l => l.LessonID == lessonId.Value) 
                : lessons.FirstOrDefault();

            ViewBag.CurrentLesson = currentLesson;

            var order = await _context.Orders.FirstOrDefaultAsync(o => o.StudentID == studentId && o.CourseID == id);
            ViewBag.IsLocked = false;
            if (order != null && order.PaidAmount < order.TotalPrice)
            {
                ViewBag.DebtAmount = order.TotalPrice - order.PaidAmount;
                int lessonIndex = currentLesson != null ? lessons.IndexOf(currentLesson) : 0;
                if (lessonIndex >= 2) 
                {
                    ViewBag.IsLocked = true;
                }
            }
            
            if (currentLesson != null)
            {
                var assignmentIds = currentLesson.StudentAssignments.Select(sa => sa.AssignmentID).ToList();
                var submissions = await _context.Submissions
                    .Where(s => s.StudentID == studentId && assignmentIds.Contains(s.AssignmentID))
                    .ToListAsync();
                ViewBag.Submissions = submissions;

                var quizAssignments = currentLesson.StudentAssignments
                    .Where(sa => sa.Type == AssignmentType.Quiz).ToList();
                if (quizAssignments.Any())
                {
                    bool allQuizzesPassed = quizAssignments.All(qa =>
                        submissions.Any(s => s.AssignmentID == qa.AssignmentID && s.Grade == 10));
                    ViewBag.CanComplete = allQuizzesPassed;
                }
                else
                {
                    ViewBag.CanComplete = true; // KhÃ´ng cÃ³ quiz â†’ tá»± do Ä‘iá»ƒm danh
                }
            }

            var completions = await _context.LessonCompletions.Where(c => c.StudentID == studentId && lessons.Select(l => l.LessonID).Contains(c.LessonID)).ToListAsync();
            ViewBag.Completions = completions.Select(c => c.LessonID).ToList();

            int totalItems = lessons.Count;
            int completedItems = completions.Count;
            double progress = totalItems > 0 ? (double)completedItems / totalItems * 100 : 0;
            ViewBag.Progress = progress;

            var existingReview = await _context.CourseReviews.FirstOrDefaultAsync(r => r.StudentID == studentId && r.CourseID == id);
            ViewBag.ExistingReview = existingReview;

            return View(enrollment.Course);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleLessonCompletion(int lessonId, int courseId)
        {
            var studentId = GetCurrentUserId();
            var existing = await _context.LessonCompletions.FirstOrDefaultAsync(c => c.StudentID == studentId && c.LessonID == lessonId);
            
            if (existing != null)
            {
                _context.LessonCompletions.Remove(existing);
            }
            else
            {
                var quizAssignments = await _context.StudentAssignments
                    .Where(sa => sa.LessonID == lessonId && sa.Type == AssignmentType.Quiz)
                    .Select(sa => sa.AssignmentID)
                    .ToListAsync();

                if (quizAssignments.Any())
                {
                    var allPassed = await _context.Submissions
                        .Where(s => s.StudentID == studentId && quizAssignments.Contains(s.AssignmentID))
                        .AllAsync(s => s.Grade == 10);

                    var submittedCount = await _context.Submissions
                        .CountAsync(s => s.StudentID == studentId && quizAssignments.Contains(s.AssignmentID));

                    if (submittedCount < quizAssignments.Count || !allPassed)
                    {
                        TempData["ErrorMsg"] = "Báº¡n cáº§n Ä‘áº¡t Ä‘iá»ƒm tá»‘i Ä‘a (10/10) táº¥t cáº£ bÃ i tráº¯c nghiá»‡m trÆ°á»›c khi Ä‘iá»ƒm danh hoÃ n thÃ nh bÃ i há»c.";
                        return RedirectToAction(nameof(Study), new { id = courseId, lessonId = lessonId });
                    }
                }

                _context.LessonCompletions.Add(new LessonCompletion { StudentID = studentId, LessonID = lessonId, CompletedAt = DateTime.Now });
            }
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Study), new { id = courseId, lessonId = lessonId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitAssignment(int assignmentId, int courseId, int lessonId, IFormFile file, string submittedLink)
        {
            var studentId = GetCurrentUserId();
            var filePathToSave = string.Empty;

            if (file != null && file.Length > 0)
            {
                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "submissions");
                if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

                var uniqueFileName = Guid.NewGuid().ToString() + "_" + file.FileName;
                var absolutePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var stream = new FileStream(absolutePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }
                filePathToSave = "/uploads/submissions/" + uniqueFileName;
            }
            else if (!string.IsNullOrWhiteSpace(submittedLink))
            {
                filePathToSave = submittedLink.Trim();
            }

            if (!string.IsNullOrEmpty(filePathToSave))
            {
                var existingSubmission = await _context.Submissions
                    .FirstOrDefaultAsync(s => s.StudentID == studentId && s.AssignmentID == assignmentId);

                if (existingSubmission != null)
                {
                    existingSubmission.FilePath = filePathToSave;
                    existingSubmission.SubmissionDate = DateTime.Now;
                    existingSubmission.Grade = null; // Reset grade on resubmit
                    existingSubmission.Feedback = null;
                }
                else
                {
                    var submission = new Submission
                    {
                        AssignmentID = assignmentId,
                        StudentID = studentId,
                        FilePath = filePathToSave,
                        SubmissionDate = DateTime.Now
                    };
                    _context.Submissions.Add(submission);
                }
                
                await _context.SaveChangesAsync();
                TempData["SuccessMsg"] = "Ná»™p bÃ i thÃ nh cÃ´ng!";
            }
            else
            {
                TempData["ErrorMsg"] = "Vui lÃ²ng Ä‘Ã­nh kÃ¨m file hoáº·c nháº­p Ä‘Æ°á»ng dáº«n ná»™p bÃ i!";
            }

            return RedirectToAction(nameof(Study), new { id = courseId, lessonId = lessonId });
        }
        
        public async Task<IActionResult> TakeQuiz(int assignmentId, int courseId, int lessonId)
        {
            var studentId = GetCurrentUserId();
            var assignment = await _context.StudentAssignments
                .Include(a => a.QuizQuestions)
                .FirstOrDefaultAsync(a => a.AssignmentID == assignmentId);

            if (assignment == null || assignment.Type != AssignmentType.Quiz) return NotFound();

            var existingSubmission = await _context.Submissions
                .FirstOrDefaultAsync(s => s.StudentID == studentId && s.AssignmentID == assignmentId);

            var previousAnswers = await _context.QuizAnswers
                .Where(qa => qa.StudentID == studentId && qa.Question.AssignmentID == assignmentId)
                .ToDictionaryAsync(qa => qa.QuestionID, qa => qa.SelectedOption);

            ViewBag.CourseId = courseId;
            ViewBag.LessonId = lessonId;
            ViewBag.ExistingSubmission = existingSubmission;
            ViewBag.PreviousAnswers = previousAnswers;

            return View(assignment);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitQuiz(int assignmentId, int courseId, int lessonId, IFormCollection form)
        {
            var studentId = GetCurrentUserId();
            var assignment = await _context.StudentAssignments
                .Include(a => a.QuizQuestions)
                .FirstOrDefaultAsync(a => a.AssignmentID == assignmentId);

            if (assignment == null) return NotFound();

            int correctCount = 0;
            var newAnswers = new System.Collections.Generic.List<QuizAnswer>();

            foreach (var question in assignment.QuizQuestions)
            {
                var inputName = $"question_{question.QuestionID}";
                if (form.TryGetValue(inputName, out var selectedValue))
                {
                    if (Enum.TryParse<QuizOption>(selectedValue.ToString(), out var selectedOption))
                    {
                        bool isCorrect = selectedOption == question.CorrectOption;
                        if (isCorrect) correctCount++;

                        newAnswers.Add(new QuizAnswer
                        {
                            QuestionID = question.QuestionID,
                            StudentID = studentId,
                            SelectedOption = selectedOption,
                            IsCorrect = isCorrect
                        });
                    }
                }
            }

            decimal grade = 0;
            if (assignment.QuizQuestions.Any())
            {
                grade = (decimal)correctCount / assignment.QuizQuestions.Count * 10;
            }

            var oldAnswers = await _context.QuizAnswers
                .Where(qa => qa.StudentID == studentId && qa.Question.AssignmentID == assignmentId)
                .ToListAsync();
            _context.QuizAnswers.RemoveRange(oldAnswers);

            _context.QuizAnswers.AddRange(newAnswers);

            var submission = await _context.Submissions
                .FirstOrDefaultAsync(s => s.StudentID == studentId && s.AssignmentID == assignmentId);

            if (submission != null)
            {
                submission.SubmissionDate = DateTime.Now;
                submission.Grade = grade;
                submission.FilePath = "Há»‡ thá»‘ng tá»± Ä‘á»™ng cháº¥m tráº¯c nghiá»‡m";
            }
            else
            {
                submission = new Submission
                {
                    AssignmentID = assignmentId,
                    StudentID = studentId,
                    SubmissionDate = DateTime.Now,
                    Grade = grade,
                    FilePath = "Há»‡ thá»‘ng tá»± Ä‘á»™ng cháº¥m tráº¯c nghiá»‡m"
                };
                _context.Submissions.Add(submission);
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMsg"] = $"Ná»™p bÃ i tráº¯c nghiá»‡m thÃ nh cÃ´ng! Äiá»ƒm sá»‘: {Math.Round(grade, 2)}/10.";
            return RedirectToAction(nameof(Study), new { id = courseId, lessonId = lessonId });
        }
        
        public async Task<IActionResult> Profile()
        {
            var studentId = GetCurrentUserId();
            var user = await _context.Users.FindAsync(studentId);
            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile([Bind("UserID,FullName,Phone,Bio,Age,Occupation")] User model)
        {
            var studentId = GetCurrentUserId();
            if (model.UserID != studentId) return Forbid();

            var user = await _context.Users.FindAsync(studentId);
            if (user != null)
            {
                user.FullName = model.FullName;
                user.Phone = model.Phone;
                user.Bio = model.Bio;
                user.Age = model.Age;
                user.Occupation = model.Occupation;
                await _context.SaveChangesAsync();
                TempData["SuccessMsg"] = "Cáº­p nháº­t há»“ sÆ¡ thÃ nh cÃ´ng!";
            }
            return RedirectToAction(nameof(Profile));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitReview(int courseId, byte rating, string comment, string? fromPage = null)
        {
            var studentId = GetCurrentUserId();
            
            var review = await _context.CourseReviews
                .FirstOrDefaultAsync(r => r.StudentID == studentId && r.CourseID == courseId);
            
            if (review == null)
            {
                review = new CourseReview
                {
                    StudentID = studentId,
                    CourseID = courseId,
                    Rating = rating,
                    Comment = comment,
                    CreatedAt = DateTime.Now
                };
                _context.CourseReviews.Add(review);
            }
            else
            {
                review.Rating = rating;
                review.Comment = comment;
                review.CreatedAt = DateTime.Now;
                review.IsVisible = false; // LuÃ´n áº©n khi cÃ³ thay Ä‘á»•i Ä‘á»ƒ chá» duyá»‡t láº¡i
                _context.CourseReviews.Update(review);
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMsg"] = "Cáº£m Æ¡n báº¡n Ä‘Ã£ gá»­i Ä‘Ã¡nh giÃ¡ cho khÃ³a há»c!";

            if (fromPage == "MyReviews")
            {
                return RedirectToAction(nameof(MyReviews));
            }
            
            return RedirectToAction(nameof(Study), new { id = courseId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteReview(int id)
        {
            var studentId = GetCurrentUserId();
            var review = await _context.CourseReviews
                .FirstOrDefaultAsync(r => r.ReviewID == id && r.StudentID == studentId);

            if (review == null) return NotFound();

            _context.CourseReviews.Remove(review);
            await _context.SaveChangesAsync();

            TempData["SuccessMsg"] = "ÄÃ£ xÃ³a Ä‘Ã¡nh giÃ¡ cá»§a báº¡n thÃ nh cÃ´ng.";
            return RedirectToAction(nameof(MyReviews));
        }
        public async Task<IActionResult> MyReviews()
        {
            var studentId = int.Parse(User.FindFirst("UserId")?.Value ?? "0");
            if (studentId == 0) return RedirectToAction("Login", "Account");

            var enrollments = await _context.Enrollments
                .Include(e => e.Course)
                    .ThenInclude(c => c.CourseReviews)
                .Include(e => e.Course)
                    .ThenInclude(c => c.Lessons)
                .Where(e => e.StudentID == studentId)
                .ToListAsync();

            var lessonCompletions = await _context.LessonCompletions
                .Where(lc => lc.StudentID == studentId)
                .ToListAsync();

            var enrollmentData = enrollments.Select(e => new {
                Enrollment = e,
                TotalLessons = e.Course.Lessons.Count,
                CompletedLessons = lessonCompletions.Count(lc => e.Course.Lessons.Any(l => l.LessonID == lc.LessonID)),
                ExistingReview = e.Course.CourseReviews.FirstOrDefault(r => r.StudentID == studentId)
            }).ToList();

            ViewBag.EnrollmentData = enrollmentData;
            return View();
        }
    }
}
