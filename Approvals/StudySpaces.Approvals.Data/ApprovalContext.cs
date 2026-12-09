using Microsoft.EntityFrameworkCore;
using StudySpaces.Approvals.Data.Entities;

namespace StudySpaces.Approvals.Data;


public sealed class ApprovalContext(DbContextOptions<ApprovalContext> options) : DbContext(options)
{
    public DbSet<ApprovalRequestEntity> ApprovalRequests => Set<ApprovalRequestEntity>();


    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("approvals");

        modelBuilder.Entity<ApprovalRequestEntity>(request =>
        {
            request.ToTable("ApprovalRequest");
            request.HasKey(e => e.ReservationId);
            request.Property(e => e.StudentId).HasMaxLength(7).IsUnicode(false);
            request.Property(e => e.SpaceId).HasMaxLength(5).IsUnicode(false);
            request.Property(e => e.SpaceType).HasMaxLength(10).IsUnicode(false);
            request.Property(e => e.Status).HasMaxLength(10).IsUnicode(false);
            request.Property(e => e.ApprovedBy).HasMaxLength(10).IsUnicode(false);
            request.Property(e => e.StartsAt).HasPrecision(0);
            request.Property(e => e.EndsAt).HasPrecision(0);
            request.Property(e => e.RequestedAt).HasPrecision(0);
            request.Property(e => e.ConfirmedAt).HasPrecision(0);
            request.Property(e => e.ReminderAt).HasPrecision(0);
        });
    }
}
