using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using StudentCommissionsHub.Models;

namespace StudentCommissionsHub.Data
{
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : IdentityDbContext<ApplicationUser>(options)
    {
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Service> Services => Set<Service>();
        public DbSet<CommissionRequest> CommissionRequests => Set<CommissionRequest>();
        public DbSet<StatusLog> StatusLogs => Set<StatusLog>();
        public DbSet<Review> Reviews => Set<Review>();
        public DbSet<Report> Reports => Set<Report>();
        public DbSet<Message> Messages => Set<Message>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            // Keep this line first: it creates the Identity tables (users, roles, logins).
            base.OnModelCreating(builder);

            // Most foreign keys use Restrict. SQL Server refuses a table that can be deleted
            // through two cascade paths, and several tables point to Users more than once.

            builder.Entity<Category>()
                .HasIndex(c => c.Name).IsUnique();

            builder.Entity<Service>(e =>
            {
                e.HasOne(s => s.Freelancer).WithMany(u => u.Services)
                    .HasForeignKey(s => s.FreelancerId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(s => s.Category).WithMany(c => c.Services)
                    .HasForeignKey(s => s.CategoryId).OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<CommissionRequest>(e =>
            {
                e.HasOne(c => c.Service).WithMany(s => s.CommissionRequests)
                    .HasForeignKey(c => c.ServiceId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(c => c.Client).WithMany(u => u.CommissionRequests)
                    .HasForeignKey(c => c.ClientId).OnDelete(DeleteBehavior.Restrict);
                e.Property(c => c.Status).HasConversion<string>().HasMaxLength(20);
            });

            builder.Entity<StatusLog>(e =>
            {
                e.HasOne(l => l.CommissionRequest).WithMany(c => c.StatusLogs)
                    .HasForeignKey(l => l.CommissionRequestId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(l => l.ChangedBy).WithMany()
                    .HasForeignKey(l => l.ChangedById).OnDelete(DeleteBehavior.Restrict);
                e.Property(l => l.OldStatus).HasConversion<string>().HasMaxLength(20);
                e.Property(l => l.NewStatus).HasConversion<string>().HasMaxLength(20);
            });

            builder.Entity<Review>(e =>
            {
                // One-to-one: a commission has at most one review (EF adds a unique index).
                e.HasOne(r => r.CommissionRequest).WithOne(c => c.Review)
                    .HasForeignKey<Review>(r => r.CommissionRequestId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(r => r.Reviewer).WithMany()
                    .HasForeignKey(r => r.ReviewerId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(r => r.Reviewee).WithMany(u => u.ReviewsReceived)
                    .HasForeignKey(r => r.RevieweeId).OnDelete(DeleteBehavior.Restrict);
                e.ToTable(t => t.HasCheckConstraint("CK_Reviews_Rating", "[Rating] BETWEEN 1 AND 5"));
            });

            builder.Entity<Report>(e =>
            {
                e.HasOne(r => r.Reporter).WithMany()
                    .HasForeignKey(r => r.ReporterId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(r => r.ReportedUser).WithMany()
                    .HasForeignKey(r => r.ReportedUserId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(r => r.ReportedService).WithMany()
                    .HasForeignKey(r => r.ReportedServiceId).OnDelete(DeleteBehavior.Restrict);
                e.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
            });

            builder.Entity<Message>(e =>
            {
                e.HasOne(m => m.Sender).WithMany()
                    .HasForeignKey(m => m.SenderId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(m => m.Receiver).WithMany()
                    .HasForeignKey(m => m.ReceiverId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(m => new { m.SenderId, m.ReceiverId, m.SentAt });
            });

            // Starting data. Seed values must be fixed (no Guid.NewGuid() or DateTime.Now).
            builder.Entity<IdentityRole>().HasData(
                new IdentityRole { Id = "role-student", Name = "Student", NormalizedName = "STUDENT", ConcurrencyStamp = "role-student" },
                new IdentityRole { Id = "role-admin", Name = "Administrator", NormalizedName = "ADMINISTRATOR", ConcurrencyStamp = "role-admin" });

            builder.Entity<Category>().HasData(
                new Category { CategoryId = 1, Name = "Graphic Design", Description = "Logos, posters, layouts and other visual work" },
                new Category { CategoryId = 2, Name = "Video Editing", Description = "Video editing, subtitles and motion graphics" },
                new Category { CategoryId = 3, Name = "Programming", Description = "Websites, apps and other software" },
                new Category { CategoryId = 4, Name = "Writing", Description = "Articles, captions, scripts and proofreading" });
        }
    }
}