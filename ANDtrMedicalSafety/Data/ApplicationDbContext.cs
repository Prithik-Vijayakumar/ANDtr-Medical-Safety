using System.Security.Cryptography;
using System.Text;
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
            modelBuilder.Entity<User>().Property(u => u.IsActive).HasDefaultValue(true);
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

        public static string HashPassword(string password)
        {
            byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
            return Convert.ToHexString(bytes);
        }

        public static void SeedDefaultUsersAndRoles(ApplicationDbContext context)
        {
            if (!context.Roles.Any())
            {
                context.Roles.AddRange(
                    new Role { RoleName = "Administrator" },
                    new Role { RoleName = "Employee" },
                    new Role { RoleName = "Customer" }
                );
                context.SaveChanges();
            }

            if (!context.Users.Any())
            {
                int adminRoleId = context.Roles.First(r => r.RoleName == "Administrator").RoleID;
                int employeeRoleId = context.Roles.First(r => r.RoleName == "Employee").RoleID;
                int customerRoleId = context.Roles.First(r => r.RoleName == "Customer").RoleID;

                context.Users.AddRange(
                    new User
                    {
                        FullName = "System Admin",
                        Email = "admin@andtr.com",
                        PasswordHash = HashPassword("Admin@123"),
                        RoleID = adminRoleId
                    },
                    new User
                    {
                        FullName = "Sarah Jenkins",
                        Email = "employee@andtr.com",
                        PasswordHash = HashPassword("Employee@123"),
                        RoleID = employeeRoleId
                    },
                    new User
                    {
                        FullName = "MedCare Clinic",
                        Email = "customer@andtr.com",
                        PasswordHash = HashPassword("Customer@123"),
                        RoleID = customerRoleId
                    }
                );
                context.SaveChanges();
            }
        }
    }
}
