using ANDtrMedicalSafety.Models;
using Microsoft.EntityFrameworkCore;

namespace ANDtrMedicalSafety.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Role> Roles { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<SafetyNotice> SafetyNotices { get; set; }
        public DbSet<RiskReview> RiskReviews { get; set; }
        public DbSet<Finding> Findings { get; set; }
        public DbSet<Comment> Comments { get; set; }
        public DbSet<SharedFinding> SharedFindings { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Primary Keys
            modelBuilder.Entity<Role>().HasKey(r => r.RoleID);
            modelBuilder.Entity<User>().HasKey(u => u.UserID);
            modelBuilder.Entity<SafetyNotice>().HasKey(n => n.NoticeID);
            modelBuilder.Entity<RiskReview>().HasKey(r => r.ReviewID);
            modelBuilder.Entity<Finding>().HasKey(f => f.FindingID);
            modelBuilder.Entity<Comment>().HasKey(c => c.CommentID);
            modelBuilder.Entity<SharedFinding>().HasKey(s => s.ShareID);

            // Role - Users
            modelBuilder.Entity<User>()
                .HasOne<Role>()
                .WithMany()
                .HasForeignKey(u => u.RoleID);

            // User - RiskReviews
            modelBuilder.Entity<RiskReview>()
                .HasOne<User>()
                .WithMany()
                .HasForeignKey(r => r.EmployeeID);

            // RiskReview - Findings
            modelBuilder.Entity<Finding>()
                .HasOne<RiskReview>()
                .WithMany()
                .HasForeignKey(f => f.ReviewID);

            // SafetyNotice - Findings
            modelBuilder.Entity<Finding>()
                .HasOne<SafetyNotice>()
                .WithMany()
                .HasForeignKey(f => f.NoticeID);

            // Finding - Comments
            modelBuilder.Entity<Comment>()
                .HasOne<Finding>()
                .WithMany()
                .HasForeignKey(c => c.FindingID);

            // User - Comments
            modelBuilder.Entity<Comment>()
    .HasOne<User>()
    .WithMany()
    .HasForeignKey(c => c.UserID)
    .OnDelete(DeleteBehavior.NoAction);

            // Finding - SharedFindings
            modelBuilder.Entity<SharedFinding>()
                .HasOne<Finding>()
                .WithMany()
                .HasForeignKey(s => s.FindingID);

            // User - SharedFindings
            modelBuilder.Entity<SharedFinding>()
    .HasOne<User>()
    .WithMany()
    .HasForeignKey(s => s.CustomerID)
    .OnDelete(DeleteBehavior.NoAction);
        }
    }
}