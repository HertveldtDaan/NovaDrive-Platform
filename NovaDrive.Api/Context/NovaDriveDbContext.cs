namespace NovaDrive.Api.Context;

public class NovaDriveDbContext : DbContext
{
    public NovaDriveDbContext(DbContextOptions<NovaDriveDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users { get; set; }
    public DbSet<Vehicle> Vehicles { get; set; }
    public DbSet<Maintenance> Maintenances { get; set; }
    public DbSet<Passenger> Passengers { get; set; }
    public DbSet<Ride> Rides { get; set; }
    public DbSet<Payment> Payments { get; set; }
    public DbSet<SupportTicket> SupportTickets { get; set; }
    public DbSet<DiscountCode> DiscountCodes { get; set; }
    public DbSet<DiscountCodeUsage> DiscountCodeUsages { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Unique index: User email
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        // Unique index: Passenger linked user
        modelBuilder.Entity<Passenger>()
            .HasIndex(p => p.UserId)
            .IsUnique();

        // One-to-One: User - Passenger
        modelBuilder.Entity<User>()
            .HasOne(u => u.PassengerProfile)
            .WithOne(p => p.User)
            .HasForeignKey<Passenger>(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Unique indexes: Vehicle linked user and identity fields
        modelBuilder.Entity<Vehicle>()
            .HasIndex(v => v.UserId)
            .IsUnique();

        modelBuilder.Entity<Vehicle>()
            .HasIndex(v => v.Vin)
            .IsUnique();

        modelBuilder.Entity<Vehicle>()
            .HasIndex(v => v.LicensePlate)
            .IsUnique();

        // One-to-One: User - Vehicle
        modelBuilder.Entity<User>()
            .HasOne(u => u.VehicleProfile)
            .WithOne(v => v.User)
            .HasForeignKey<Vehicle>(v => v.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Enum conversion: Vehicle type
        modelBuilder.Entity<Vehicle>()
            .Property(v => v.VehicleType)
            .HasConversion<string>();

        // Enum conversion: Ride status
        modelBuilder.Entity<Ride>()
            .Property(r => r.Status)
            .HasConversion<string>();

        // Many-to-One: Ride - Passenger
        modelBuilder.Entity<Ride>()
            .HasOne(r => r.Passenger)
            .WithMany(p => p.Rides)
            .HasForeignKey(r => r.PassengerId)
            .OnDelete(DeleteBehavior.Restrict);

        // Many-to-One: Ride - Vehicle
        modelBuilder.Entity<Ride>()
            .HasOne(r => r.Vehicle)
            .WithMany(v => v.Rides)
            .HasForeignKey(r => r.VehicleId)
            .OnDelete(DeleteBehavior.Restrict);

        // One-to-One: Ride - Payment
        modelBuilder.Entity<Ride>()
            .HasOne(r => r.Payment)
            .WithOne(p => p.Ride)
            .HasForeignKey<Payment>(p => p.RideId)
            .OnDelete(DeleteBehavior.Cascade);

        // Unique index: one payment per ride
        modelBuilder.Entity<Payment>()
            .HasIndex(p => p.RideId)
            .IsUnique();

        // Decimal precision: Payment amount
        modelBuilder.Entity<Payment>()
            .Property(p => p.Amount)
            .HasPrecision(10, 2);

        // Enum conversions: Payment fields
        modelBuilder.Entity<Payment>()
            .Property(p => p.Currency)
            .HasConversion<string>();

        modelBuilder.Entity<Payment>()
            .Property(p => p.Status)
            .HasConversion<string>();

        // Decimal precision: Maintenance cost
        modelBuilder.Entity<Maintenance>()
            .Property(m => m.Cost)
            .HasPrecision(10, 2);

        // Many-to-One: Maintenance - Vehicle
        modelBuilder.Entity<Maintenance>()
            .HasOne(m => m.Vehicle)
            .WithMany(v => v.Maintenances)
            .HasForeignKey(m => m.VehicleId)
            .OnDelete(DeleteBehavior.Cascade);

        // Enum conversions: SupportTicket fields
        modelBuilder.Entity<SupportTicket>()
            .Property(t => t.Priority)
            .HasConversion<string>();

        modelBuilder.Entity<SupportTicket>()
            .Property(t => t.Status)
            .HasConversion<string>();

        // Many-to-One: SupportTicket - Passenger
        modelBuilder.Entity<SupportTicket>()
            .HasOne(t => t.Passenger)
            .WithMany(p => p.SupportTickets)
            .HasForeignKey(t => t.PassengerId)
            .OnDelete(DeleteBehavior.Restrict);

        // Enum conversion: DiscountCode type
        modelBuilder.Entity<DiscountCode>()
            .Property(d => d.Type)
            .HasConversion<string>();

        // Decimal precision: DiscountCode value and minimum ride value
        modelBuilder.Entity<DiscountCode>()
            .Property(d => d.Value)
            .HasPrecision(10, 2);

        modelBuilder.Entity<DiscountCode>()
            .Property(d => d.MinimumRideValue)
            .HasPrecision(10, 2);

        // One-to-Many: DiscountCode - DiscountCodeUsage
        modelBuilder.Entity<DiscountCode>()
            .HasMany(d => d.Usages)
            .WithOne(u => u.DiscountCode)
            .HasForeignKey(u => u.DiscountCodeId)
            .OnDelete(DeleteBehavior.Cascade);

        // Many-to-One: DiscountCodeUsage - Passenger
        modelBuilder.Entity<DiscountCodeUsage>()
            .HasOne(u => u.Passenger)
            .WithMany()
            .HasForeignKey(u => u.PassengerId)
            .OnDelete(DeleteBehavior.Restrict);

        // Many-to-One: DiscountCodeUsage - Ride
        modelBuilder.Entity<DiscountCodeUsage>()
            .HasOne(u => u.Ride)
            .WithMany()
            .HasForeignKey(u => u.RideId)
            .OnDelete(DeleteBehavior.Restrict);

        // Unique index: one discount code per passenger per ride
        modelBuilder.Entity<DiscountCodeUsage>()
            .HasIndex(u => new { u.PassengerId, u.RideId })
            .IsUnique();
    }
}