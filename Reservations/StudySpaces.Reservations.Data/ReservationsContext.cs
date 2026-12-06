using Microsoft.EntityFrameworkCore;
using StudySpaces.Reservations.Data.Entities;

namespace StudySpaces.Reservations.Data;



public sealed class ReservationsContext(DbContextOptions<ReservationsContext> options) : DbContext(options)
{
    public DbSet<SpaceEntity> Spaces => Set<SpaceEntity>();
    public DbSet<ReservationEntity> Reservations => Set<ReservationEntity>();
    public DbSet<BlockedStudentEntity> BlockedStudents => Set<BlockedStudentEntity>();



    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("reservations");

        modelBuilder.Entity<SpaceEntity>(space =>
        {
            space.ToTable("Space");
            space.HasKey(s => s.SpaceId);
            space.Property(s => s.SpaceId).HasMaxLength(5).IsUnicode(false);
            space.Property(s => s.Name).HasMaxLength(100);
            space.Property(s => s.Type).HasMaxLength(10).IsUnicode(false);

            space.HasMany(s => s.Equipment)
                 .WithOne()
                 .HasForeignKey(e => e.SpaceId)
                 .HasConstraintName("FK_SpaceEquipment_Space");
        });

        modelBuilder.Entity<SpaceEquipmentEntity>(equipment =>
        {
            equipment.ToTable("SpaceEquipment");
            equipment.HasKey(e => new { e.SpaceId, e.Equipment });
            equipment.Property(e => e.SpaceId).HasMaxLength(5).IsUnicode(false);
            equipment.Property(e => e.Equipment).HasMaxLength(20).IsUnicode(false);
        });

        modelBuilder.Entity<ReservationEntity>(reservation =>
        {
            reservation.ToTable("Reservation");
            reservation.HasKey(r => r.ReservationId);

            reservation.Property(r => r.ReservationId).ValueGeneratedNever();

            reservation.Property(r => r.StudentId).HasMaxLength(7).IsUnicode(false);
            reservation.Property(r => r.SpaceId).HasMaxLength(5).IsUnicode(false);
            reservation.Property(r => r.Status).HasMaxLength(20).IsUnicode(false);

            reservation.Property(r => r.StartsAt).HasPrecision(0);
            reservation.Property(r => r.EndsAt).HasPrecision(0);
            reservation.Property(r => r.CreatedAt).HasPrecision(0);

            reservation.HasOne(r => r.Space)
                       .WithMany()
                       .HasForeignKey(r => r.SpaceId)
                       .HasConstraintName("FK_Reservation_Space");
        });

        modelBuilder.Entity<BlockedStudentEntity>(blocked =>
        {
            blocked.ToTable("BlockedStudent");
            blocked.HasKey(b => b.StudentId);
            blocked.Property(b => b.StudentId).HasMaxLength(7).IsUnicode(false);
            blocked.Property(b => b.BlockedUntil).HasPrecision(0);
        });
    }
}
