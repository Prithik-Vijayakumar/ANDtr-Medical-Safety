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
        public DbSet<RolePermission> RolePermissions { get; set; }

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

            // US4 - Role permissions
            modelBuilder.Entity<RolePermission>().HasKey(p => p.RolePermissionID);
            modelBuilder.Entity<RolePermission>()
                .Property(p => p.FunctionKey)
                .HasMaxLength(100)
                .IsRequired();
            modelBuilder.Entity<RolePermission>()
                .HasOne<Role>()
                .WithMany()
                .HasForeignKey(p => p.RoleID)
                .OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<RolePermission>()
                .HasIndex(p => new { p.RoleID, p.FunctionKey })
                .IsUnique();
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

        public static void SeedSafetyNotices(ApplicationDbContext context)
        {
            var notices = new[]
            {
                new SafetyNotice
                {
                    Title = "Medtronic StealthStation S8 software correction",
                    Description = "The FDA reported that certain software versions may omit digits or letters from displayed navigation measurements, potentially leading to an incorrect surgical depth setting. Medtronic issued a software correction. FDA source: https://www.fda.gov/medical-devices/medical-device-recalls-and-early-alerts/medtronic-recalls-stealthstation-s8-application-versions-120-110-103-102-and-101-software-error-may",
                    DeviceName = "StealthStation S8 Application",
                    Manufacturer = "Medtronic",
                    NoticeDate = new DateTime(2024, 6, 5),
                    RecallType = "Class I Recall"
                },
                new SafetyNotice
                {
                    Title = "Inari ClotTriever XL instructions correction",
                    Description = "The FDA reported updates to the use instructions after reports of device entrapment, pulmonary emboli, patient injuries, and deaths. This action updates instructions and does not call for product removal. FDA source: https://www.fda.gov/medical-devices/medical-device-recalls-and-early-alerts/clot-removal-device-correction-inari-medical-updates-use-instructions-clottriever-xl-catheter-due",
                    DeviceName = "ClotTriever XL Catheter, 30 mm",
                    Manufacturer = "Inari Medical",
                    NoticeDate = new DateTime(2024, 8, 23),
                    RecallType = "Class I Recall"
                },
                new SafetyNotice
                {
                    Title = "Boston Scientific POLARx catheter instructions correction",
                    Description = "The FDA notice describes updated use instructions following a higher-than-anticipated number of reports of atrio-esophageal fistula associated with the catheters. FDA source: https://www.fda.gov/medical-devices/medical-device-recalls-and-early-alerts/catheter-correction-boston-scientific-updates-use-instructions-polarx-and-polarx-fit-cryoablation",
                    DeviceName = "POLARx and POLARx FIT Cryoablation Balloon Catheters",
                    Manufacturer = "Boston Scientific",
                    NoticeDate = new DateTime(2024, 12, 18),
                    RecallType = "Class I Recall"
                },
                new SafetyNotice
                {
                    Title = "GE HealthCare Giraffe incubator instructions correction",
                    Description = "The FDA notice describes revised use instructions to address a risk of patient formaldehyde exposure from affected neonatal incubators. FDA source: https://www.fda.gov/medical-devices/medical-device-recalls-and-early-alerts/neonatal-incubator-correction-ge-healthcare-updates-use-instructions-ge-healthcare-giraffe-omnibed",
                    DeviceName = "Giraffe OmniBed Carestation and Incubator Carestation",
                    Manufacturer = "GE HealthCare",
                    NoticeDate = new DateTime(2024, 12, 6),
                    RecallType = "Class I Recall"
                },
                new SafetyNotice
                {
                    Title = "ICU Medical CSB infusion pump battery recall",
                    Description = "The FDA reported a recall of certain CSB batteries after reports that allegedly counterfeit, untested batteries were being used with the specified infusion systems. FDA source: https://www.fda.gov/medical-devices/medical-device-recalls-and-early-alerts/infusion-pump-battery-recall-icu-medical-removes-some-csb-batteries-intended-use-plum-360-and-a3",
                    DeviceName = "CSB batteries for Plum 360, Plum A+, and Plum A+3 Infusion Systems",
                    Manufacturer = "ICU Medical",
                    NoticeDate = new DateTime(2024, 12, 20),
                    RecallType = "Class I Recall"
                },
                new SafetyNotice
                {
                    Title = "Philips Trilogy Evo ventilator software correction",
                    Description = "The FDA reported that affected software could trigger a battery or power alarm and interrupt ventilation while operating on battery power. Philips issued a software correction. FDA source: https://www.fda.gov/medical-devices/medical-device-recalls-and-early-alerts/philips-respironics-inc-recalls-trilogy-evo-continuous-ventilators-due-software-related-possible",
                    DeviceName = "Trilogy Evo, Trilogy EV300, Trilogy Evo O2, and Trilogy Evo Universal",
                    Manufacturer = "Philips Respironics",
                    NoticeDate = new DateTime(2024, 5, 13),
                    RecallType = "Class I Recall"
                }
            };

            var previousSeedTitles = new[]
            {
                "DEMO ONLY: Portable monitor reading delay",
                "DEMO ONLY: Infusion pump alert volume",
                "DEMO ONLY: Glucose reader battery indicator",
                "DEMO ONLY: Imaging software label mismatch",
                "DEMO ONLY: Surgical instrument package seal",
                "DEMO ONLY: Patient temperature sensor connection"
            };

            var existingNotices = context.SafetyNotices.ToList();
            var previousSeedNotices = existingNotices
                .Where(notice => previousSeedTitles.Contains(notice.Title))
                .ToList();

            if (previousSeedNotices.Count > 0)
            {
                foreach (var previousNotice in previousSeedNotices)
                {
                    var index = Array.IndexOf(previousSeedTitles, previousNotice.Title);
                    var replacement = notices[index];
                    previousNotice.Title = replacement.Title;
                    previousNotice.Description = replacement.Description;
                    previousNotice.DeviceName = replacement.DeviceName;
                    previousNotice.Manufacturer = replacement.Manufacturer;
                    previousNotice.NoticeDate = replacement.NoticeDate;
                    previousNotice.RecallType = replacement.RecallType;
                }

                foreach (var notice in notices)
                {
                    if (!existingNotices.Any(existing => existing.Title == notice.Title))
                    {
                        context.SafetyNotices.Add(notice);
                    }
                }

                context.SaveChanges();
                return;
            }

            if (existingNotices.Count > 0)
            {
                return;
            }

            context.SafetyNotices.AddRange(notices);
            context.SaveChanges();
        }
    }
}
