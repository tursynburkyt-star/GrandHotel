using GrandHotel.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
namespace GrandHotel.Data;
public class HotelDb(DbContextOptions<HotelDb> options) : IdentityDbContext<IdentityUser>(options) {
    public DbSet<Guest> Guests => Set<Guest>(); public DbSet<RoomType> RoomTypes => Set<RoomType>();
    public DbSet<Room> Rooms => Set<Room>(); public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<ReservationNight> ReservationNights => Set<ReservationNight>(); public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<ServiceRequest> ServiceRequests => Set<ServiceRequest>();
    public DbSet<PaymentReceipt> PaymentReceipts => Set<PaymentReceipt>();
    public DbSet<RoomPhoto> RoomPhotos => Set<RoomPhoto>();
    public DbSet<ActivityEvent> ActivityEvents => Set<ActivityEvent>();
    public DbSet<UserNotification> UserNotifications => Set<UserNotification>();
    protected override void OnModelCreating(ModelBuilder b) {
        base.OnModelCreating(b);
        b.Entity<PaymentReceipt>().HasKey(x=>x.ReservationId);
        b.Entity<PaymentReceipt>().Property(x=>x.Mime).HasMaxLength(50);
        b.Entity<PaymentReceipt>().HasOne(x=>x.Reservation).WithOne().HasForeignKey<PaymentReceipt>(x=>x.ReservationId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<RoomPhoto>().HasIndex(x=>new{x.RoomId,x.Slot}).IsUnique();
        b.Entity<RoomPhoto>().HasOne(x=>x.Room).WithMany(x=>x.Photos).HasForeignKey(x=>x.RoomId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<ActivityEvent>().HasIndex(x=>x.Date);
        b.Entity<UserNotification>().HasIndex(x=>new{x.UserId,x.CreatedAt});
        b.Entity<IdentityUser>().ToTable("Users");
        b.Entity<Guest>().HasIndex(x=>x.UserId).IsUnique();
        b.Entity<Room>().HasIndex(x=>x.Number).IsUnique();
        b.Entity<Room>().HasOne(x=>x.RoomType).WithMany().HasForeignKey(x=>x.RoomTypeId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Reservation>().HasOne(x=>x.Room).WithMany().HasForeignKey(x=>x.RoomId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Reservation>().HasOne(x=>x.Guest).WithMany(x=>x.Reservations).HasForeignKey(x=>x.GuestId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Reservation>().Property(x=>x.Status).IsConcurrencyToken().HasConversion<string>().HasMaxLength(20);
        b.Entity<ReservationNight>().HasKey(x=>new {x.RoomId,x.Night});
        b.Entity<ReservationNight>().HasOne(x=>x.Room).WithMany().HasForeignKey(x=>x.RoomId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ReservationNight>().HasOne(x=>x.Reservation).WithMany(x=>x.Nights).HasForeignKey(x=>x.ReservationId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Payment>().HasIndex(x=>x.ReservationId).IsUnique();
        b.Entity<Payment>().HasOne(x=>x.Reservation).WithMany(x=>x.Payments).HasForeignKey(x=>x.ReservationId).OnDelete(DeleteBehavior.Restrict);
        // Booking dates are local hotel calendar dates, NOT UTC instants.
        // Without this mapping Npgsql rejects unspecified-kind DateTime values.
        if (Database.IsNpgsql()) {
            b.Entity<Reservation>().Property(x=>x.CheckIn).HasColumnType("timestamp without time zone");
            b.Entity<Reservation>().Property(x=>x.CheckOut).HasColumnType("timestamp without time zone");
            b.Entity<ReservationNight>().Property(x=>x.Night).HasColumnType("timestamp without time zone");
        }
        b.Entity<RoomType>().Property(x=>x.PricePerNight).HasPrecision(12,2);
        b.Entity<Reservation>().Property(x=>x.PricePerNight).HasPrecision(12,2); b.Entity<Reservation>().Property(x=>x.Total).HasPrecision(12,2);
        b.Entity<Payment>().Property(x=>x.Amount).HasPrecision(12,2);
    }
}
