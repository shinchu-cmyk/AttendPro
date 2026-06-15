using Microsoft.EntityFrameworkCore;

namespace AttendPro.API.Data
{
    public class AttendProDbContext : DbContext
    {
        public AttendProDbContext(DbContextOptions<AttendProDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users => Set<User>();
        public DbSet<Attendance> Attendances => Set<Attendance>();
        public DbSet<Break> Breaks => Set<Break>();
        public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();
        public DbSet<LateEntry> LateEntries => Set<LateEntry>();
        public DbSet<EarlyExit> EarlyExits => Set<EarlyExit>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure unique indexes
            modelBuilder.Entity<User>()
                .HasIndex(u => u.EmployeeId)
                .IsUnique();

            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            // Set cascade delete rules or restrict
            modelBuilder.Entity<Attendance>()
                .HasMany(a => a.Breaks)
                .WithOne(b => b.Attendance)
                .HasForeignKey(b => b.AttendanceId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<User>()
                .HasMany(u => u.Attendances)
                .WithOne(a => a.User)
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<User>()
                .HasMany(u => u.LeaveRequests)
                .WithOne(l => l.User)
                .HasForeignKey(l => l.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<User>()
                .HasMany(u => u.LateEntries)
                .WithOne(le => le.User)
                .HasForeignKey(le => le.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<User>()
                .HasMany(u => u.EarlyExits)
                .WithOne(ee => ee.User)
                .HasForeignKey(ee => ee.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
