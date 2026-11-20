using Microsoft.EntityFrameworkCore;
using RaceDay.Api.Models;

namespace RaceDay.Api.Data;

public class RaceDayDbContext(DbContextOptions<RaceDayDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<EventType> EventTypes => Set<EventType>();
    public DbSet<RaceEvent> Events => Set<RaceEvent>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Enrolment> Enrolments => Set<Enrolment>();
    public DbSet<RaceResult> Results => Set<RaceResult>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        var user = model.Entity<User>();
        user.ToTable("Users", t => t.HasCheckConstraint("CK_Users_Role", "Role IN ('Organiser', 'Participant')"));
        user.HasKey(x => x.UserId);
        user.Property(x => x.FirstName).HasMaxLength(50).IsRequired();
        user.Property(x => x.LastName).HasMaxLength(50).IsRequired();
        user.Property(x => x.Email).HasMaxLength(100).IsRequired();
        user.HasAlternateKey(x => x.Email);
        user.Property(x => x.PasswordHash).HasMaxLength(255).IsRequired();
        user.Property(x => x.Role).HasMaxLength(20).IsRequired();
        user.Property(x => x.PhoneNumber).HasMaxLength(20);
        user.Property(x => x.ProfilePictureUrl).HasMaxLength(500);
        user.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        var type = model.Entity<EventType>();
        type.ToTable("EventTypes", t => t.HasCheckConstraint("CK_EventTypes_Name", "Name IN ('Run', 'Walk', 'Cycle')"));
        type.HasKey(x => x.EventTypeId);
        type.Property(x => x.Name).HasMaxLength(20).IsRequired();
        type.HasAlternateKey(x => x.Name);
        type.HasData(new EventType { EventTypeId = 1, Name = "Run" }, new EventType { EventTypeId = 2, Name = "Walk" }, new EventType { EventTypeId = 3, Name = "Cycle" });

        var ev = model.Entity<RaceEvent>();
        ev.ToTable("Events");
        ev.HasKey(x => x.EventId);
        ev.Property(x => x.Name).HasMaxLength(100).IsRequired();
        ev.Property(x => x.Description).HasMaxLength(1000);
        ev.Property(x => x.Location).HasMaxLength(150).IsRequired();
        ev.Property(x => x.DistanceKm).HasPrecision(6, 2);
        ev.Property(x => x.BannerImageUrl).HasMaxLength(500);
        ev.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        ev.HasOne<User>().WithMany().HasForeignKey(x => x.OrganiserId).OnDelete(DeleteBehavior.NoAction);
        ev.HasOne(x => x.EventType).WithMany().HasForeignKey(x => x.EventTypeId).OnDelete(DeleteBehavior.NoAction);

        var category = model.Entity<Category>();
        category.ToTable("Categories");
        category.HasKey(x => x.CategoryId);
        category.Property(x => x.Name).HasMaxLength(50).IsRequired();
        category.Property(x => x.DistanceKm).HasPrecision(6, 2);
        category.HasOne(x => x.Event).WithMany().HasForeignKey(x => x.EventId).OnDelete(DeleteBehavior.Cascade);

        var enrolment = model.Entity<Enrolment>();
        enrolment.ToTable("Enrolments", t => t.HasCheckConstraint("CK_Enrolments_Status", "Status IN ('Pending', 'Confirmed', 'Cancelled')"));
        enrolment.HasKey(x => x.EnrolmentId);
        enrolment.HasAlternateKey(x => new { x.ParticipantId, x.EventId }).HasName("UQ_Participant_Event");
        enrolment.Property(x => x.Status).HasMaxLength(20).HasDefaultValue("Confirmed").IsRequired();
        enrolment.Property(x => x.EnrolmentDate).HasDefaultValueSql("SYSUTCDATETIME()");
        enrolment.HasOne(x => x.Participant).WithMany().HasForeignKey(x => x.ParticipantId).OnDelete(DeleteBehavior.NoAction);
        enrolment.HasOne(x => x.Event).WithMany().HasForeignKey(x => x.EventId).OnDelete(DeleteBehavior.NoAction);
        enrolment.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.NoAction);

        var result = model.Entity<RaceResult>();
        result.ToTable("Results");
        result.HasKey(x => x.ResultId);
        result.HasAlternateKey(x => x.EnrolmentId);
        result.Property(x => x.FinishTime).HasColumnType("time");
        result.Property(x => x.CapturedDate).HasDefaultValueSql("SYSUTCDATETIME()");
        result.HasOne(x => x.Enrolment).WithOne().HasForeignKey<RaceResult>(x => x.EnrolmentId).OnDelete(DeleteBehavior.NoAction);
    }
}
