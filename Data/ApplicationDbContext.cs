using Microsoft.EntityFrameworkCore;
using myproject.Models;

namespace myproject.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Student> Students { get; set; }
        public DbSet<Course> Courses { get; set; }
        public DbSet<Enrollment> Enrollments { get; set; }
        public DbSet<UserAccount> UserAccounts { get; set; }
        public DbSet<UserProfile> UserProfiles { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<UserAccount>()
                .HasIndex(user => user.Email)
                .IsUnique();

            modelBuilder.Entity<UserAccount>()
                .HasIndex(user => user.GoogleSubject)
                .IsUnique();

            modelBuilder.Entity<UserAccount>()
                .HasOne(user => user.Profile)
                .WithOne(profile => profile.UserAccount)
                .HasForeignKey<UserProfile>(profile => profile.UserAccountId);
        }
    }
}