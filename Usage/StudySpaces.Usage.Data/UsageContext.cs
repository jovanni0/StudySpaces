using Microsoft.EntityFrameworkCore;
using StudySpaces.Usage.Data.Entities;

namespace StudySpaces.Usage.Data;



public sealed class UsageContext(DbContextOptions<UsageContext> options) : DbContext(options)
{
    public DbSet<ExpectedAttendanceEntity> ExpectedAttendances => Set<ExpectedAttendanceEntity>();
    public DbSet<CheckInEntity> CheckIns => Set<CheckInEntity>();



    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("usage");

        modelBuilder.Entity<ExpectedAttendanceEntity>(expected =>
        {
            expected.ToTable("ExpectedAttendance");
            expected.HasKey(e => e.ReservationId);
            expected.Property(e => e.ReservationId).ValueGeneratedNever();
            expected.Property(e => e.StudentId).HasMaxLength(7).IsUnicode(false);
            expected.Property(e => e.SpaceId).HasMaxLength(5).IsUnicode(false);
            expected.Property(e => e.StartsAt).HasPrecision(0);
            expected.Property(e => e.EndsAt).HasPrecision(0);
        });

        modelBuilder.Entity<CheckInEntity>(checkIn =>
        {
            checkIn.ToTable("CheckIn");
            checkIn.HasKey(c => c.ReservationId);
            checkIn.Property(c => c.ReservationId).ValueGeneratedNever();
            checkIn.Property(c => c.StudentId).HasMaxLength(7).IsUnicode(false);
            checkIn.Property(c => c.CheckedInAt).HasPrecision(0);
        });
    }
}
