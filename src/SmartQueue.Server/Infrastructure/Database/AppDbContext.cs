using Microsoft.EntityFrameworkCore;
using SmartQueue.Server.Infrastructure.Database.Entities;

namespace SmartQueue.Server.Infrastructure.Database;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Session> Sessions => Set<Session>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<StaffService> StaffServices => Set<StaffService>();
    public DbSet<Desk> Desks => Set<Desk>();
    public DbSet<Shift> Shifts => Set<Shift>();
    public DbSet<DayOff> DaysOff => Set<DayOff>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<QueueCounter> QueueCounters => Set<QueueCounter>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<RequestReceipt> RequestReceipts => Set<RequestReceipt>();
    public DbSet<ChannelRevision> ChannelRevisions => Set<ChannelRevision>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<DisruptionOffer> DisruptionOffers => Set<DisruptionOffer>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        // SQL Server triggers require saving without the OUTPUT clause.
        model.Entity<Shift>().ToTable(t => t.UseSqlOutputClause(false));
        model.Entity<Appointment>().ToTable(t => t.UseSqlOutputClause(false));
        model.Entity<Ticket>().ToTable(t => t.UseSqlOutputClause(false));
        model.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
