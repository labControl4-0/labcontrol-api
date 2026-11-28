using Microsoft.EntityFrameworkCore;
using LabControlApi.Models;

namespace LabControlApi.Data
{
	public class AppDbContext : DbContext
	{
		public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

		public DbSet<User> Users { get; set; }
        public DbSet<Plant> Plants { get; set; }
        public DbSet<Sector> Sectors { get; set; }
        public DbSet<Machine> Machines { get; set; }
        public DbSet<MachineMetric> MachineMetrics { get; set; }
        public DbSet<MachineEvent> MachineEvents { get; set; }
        public DbSet<UserDevice> UserDevices { get; set; }
        public DbSet<SyncOperationLog> SyncOperationLogs { get; set; }
        public DbSet<PushDevice> PushDevices { get; set; }
        public DbSet<PushDelivery> PushDeliveries { get; set; }

		protected override void OnModelCreating(ModelBuilder modelBuilder)
		{
            base.OnModelCreating(modelBuilder);

			modelBuilder.Entity<User>(entity =>
			{
				entity.HasKey(u => u.Id);
				entity.Property(u => u.Id).ValueGeneratedOnAdd();
                entity.HasMany(u => u.Plants)
                      .WithOne(p => p.User)
                      .HasForeignKey(p => p.UserId);
			});

            modelBuilder.Entity<Plant>(entity =>
            {
                entity.HasKey(p => p.Id);
                entity.Property(p => p.Scale).HasPrecision(10, 2);
                entity.Property(p => p.WidthUnits).HasPrecision(10, 2);
                entity.Property(p => p.HeightUnits).HasPrecision(10, 2);
                entity.HasIndex(p => p.UserId);

                entity.HasMany(p => p.Sectors)
                      .WithOne(s => s.Plant)
                      .HasForeignKey(s => s.PlantId);

                entity.HasMany(p => p.Machines)
                        .WithOne(m => m.Plant)
                        .HasForeignKey(m => m.PlantId);
            });

            modelBuilder.Entity<Sector>(entity =>
            {
                entity.HasKey(s => s.Id);
                entity.HasIndex(s => s.PlantId);
            });

            modelBuilder.Entity<Machine>(entity =>
            {
                entity.HasKey(m => m.Id);
                entity.HasIndex(m => m.PlantId);
                
                entity.HasMany(m => m.MachineMetrics)
                      .WithOne(mm => mm.Machine)
                      .HasForeignKey(mm => mm.MachineId);

                entity.HasMany(m => m.MachineEvents)
                        .WithOne(me => me.Machine)
                        .HasForeignKey(me => me.MachineId);
            });

            modelBuilder.Entity<MachineMetric>(entity =>
            {
                entity.HasKey(mm => mm.Id);
                entity.HasIndex(mm => new { mm.MachineId, mm.CollectedAt });
            });

            modelBuilder.Entity<MachineEvent>(entity =>
            {
                entity.HasKey(me => me.Id);
                entity.HasIndex(me => me.MachineId);
            });

            modelBuilder.Entity<UserDevice>(entity =>
            {
                entity.HasKey(ud => ud.Id);
                // A push token identifies one app installation, which belongs to one account at a time
                entity.HasIndex(ud => ud.DeviceToken).IsUnique();
                entity.HasIndex(ud => ud.RegistrationId).IsUnique();
                entity.HasIndex(ud => ud.UserId);
                entity.HasOne(ud => ud.User)
                      .WithMany(u => u.Devices)
                      .HasForeignKey(ud => ud.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<SyncOperationLog>(entity =>
            {
                entity.HasKey(sol => sol.Id);
                entity.HasIndex(sol => new { sol.UserId, sol.ClientOperationId }).IsUnique();
                entity.HasIndex(sol => sol.ProcessedAt);
                entity.HasOne(sol => sol.User)
                      .WithMany()
                      .HasForeignKey(sol => sol.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Sector>()
                .HasMany(s => s.Machines)
                .WithOne(m => m.Sector)
                .HasForeignKey(m => m.SectorId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<PushDevice>(entity =>
            {
                entity.HasKey(device => device.Token);
                entity.HasIndex(device => device.UserId);
                entity.HasIndex(device => device.RegistrationId).IsUnique();
                entity.HasOne<User>().WithMany().HasForeignKey(device => device.UserId);
            });

            modelBuilder.Entity<PushDelivery>(entity =>
            {
                entity.HasIndex(delivery => new { delivery.Outcome, delivery.NextAttemptAt });
            });

            modelBuilder.ApplyConfiguration<Sector>(new ModelConfiguration());
		}
	}
}
