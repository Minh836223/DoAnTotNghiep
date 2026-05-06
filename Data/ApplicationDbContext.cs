using Microsoft.EntityFrameworkCore;
using SmartTutor.Models;

namespace SmartTutor.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Instructor> Instructors { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Course> Courses { get; set; }
        public DbSet<CourseDiscount> CourseDiscounts { get; set; }
        public DbSet<Lesson> Lessons { get; set; }
        public DbSet<Material> Materials { get; set; }
        public DbSet<CourseAssignment> CourseAssignments { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<Enrollment> Enrollments { get; set; }
        public DbSet<StudentProgress> StudentProgresses { get; set; }
        public DbSet<LessonCompletion> LessonCompletions { get; set; }
        public DbSet<StudentAssignment> StudentAssignments { get; set; }
        public DbSet<QuizQuestion> QuizQuestions { get; set; }
        public DbSet<QuizAnswer> QuizAnswers { get; set; }
        public DbSet<Submission> Submissions { get; set; }
        public DbSet<CourseReview> CourseReviews { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<ChatHistory> ChatHistories { get; set; }
        public DbSet<SystemSetting> SystemSettings { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            modelBuilder.Entity<Category>()
                .HasIndex(c => c.CategoryName)
                .IsUnique();

            modelBuilder.Entity<Course>()
                .HasIndex(c => c.CourseCode)
                .IsUnique()
                .HasFilter("[CourseCode] IS NOT NULL");

            modelBuilder.Entity<Instructor>()
                .HasOne(i => i.User)
                .WithOne(u => u.InstructorProfile)
                .HasForeignKey<Instructor>(i => i.UserID);

            modelBuilder.Entity<Enrollment>()
                .HasOne(e => e.Order)
                .WithMany(o => o.Enrollments)
                .HasForeignKey(e => e.OrderID)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Payment>()
                .HasOne(p => p.AdminCreator)
                .WithMany()
                .HasForeignKey(p => p.CreatedBy)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Order>()
                .HasOne(o => o.Student)
                .WithMany(u => u.Orders)
                .HasForeignKey(o => o.StudentID)
                .OnDelete(DeleteBehavior.Restrict);
                
            modelBuilder.Entity<Order>()
                .HasOne(o => o.Course)
                .WithMany(c => c.Orders)
                .HasForeignKey(o => o.CourseID)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Course>().Property(c => c.Price).HasColumnType("decimal(18,2)");
            modelBuilder.Entity<CourseAssignment>().Property(ca => ca.CommissionRate).HasColumnType("decimal(5,2)");
            modelBuilder.Entity<CourseDiscount>().Property(cd => cd.DiscountPercent).HasColumnType("decimal(5,2)");
            modelBuilder.Entity<Order>().Property(o => o.PaidAmount).HasColumnType("decimal(18,2)");
            modelBuilder.Entity<Order>().Property(o => o.TotalPrice).HasColumnType("decimal(18,2)");
            modelBuilder.Entity<Payment>().Property(p => p.Amount).HasColumnType("decimal(18,2)");
            modelBuilder.Entity<Submission>().Property(s => s.Grade).HasColumnType("decimal(4,1)");
        }
    }
}
