using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace GrandHotel.Models;
public class Guest {
    public int Id {get;set;}
    [Required] public string UserId {get;set;} = "";
    public IdentityUser User {get;set;} = null!;
    [Required, StringLength(120)] public string FullName {get;set;} = "";
    [Required, Phone, StringLength(30)] public string Phone {get;set;} = "";
    public List<Reservation> Reservations {get;set;} = [];
}
public class RoomType {
    public int Id {get;set;}
    [Required, StringLength(80)] public string Name {get;set;} = "";
    [Required, StringLength(600)] public string Description {get;set;} = "";
    [Range(1, 12)] public int Capacity {get;set;}
    [Range(1, 10000000)] public decimal PricePerNight {get;set;}
    [StringLength(500)] public string ImageUrl {get;set;} = "";
    public int Size {get;set;}
}
public class Room {
    public int Id {get;set;}
    [Required, StringLength(20)] public string Number {get;set;} = "";
    [Range(1, int.MaxValue)] public int RoomTypeId {get;set;}
    public RoomType RoomType {get;set;} = null!;
    [Range(1, 100)] public int Floor {get;set;}
    public bool IsActive {get;set;} = true;
    [StringLength(20)] public string CleaningStatus {get;set;} = "Clean";
    public List<RoomPhoto> Photos {get;set;} = [];
}
public enum ReservationStatus { Pending, Confirmed, Cancelled, Completed, CheckedIn }
public class Reservation {
    public int Id {get;set;}
    public int GuestId {get;set;} public Guest Guest {get;set;} = null!;
    public int RoomId {get;set;} public Room Room {get;set;} = null!;
    public DateTime CheckIn {get;set;} public DateTime CheckOut {get;set;}
    public int GuestCount {get;set;}
    public decimal PricePerNight {get;set;} public decimal Total {get;set;}
    public ReservationStatus Status {get;set;} = ReservationStatus.Pending;
    public bool Archived {get;set;}
    public DateTime? CheckInAt {get;set;}
    public DateTime? CheckOutAt {get;set;}
    public DateTime CreatedAt {get;set;} = DateTime.UtcNow;
    public List<ReservationNight> Nights {get;set;} = [];
    public List<Payment> Payments {get;set;} = [];
}
public class ReservationNight {
    public int RoomId {get;set;} public Room Room {get;set;} = null!;
    public DateTime Night {get;set;}
    public int ReservationId {get;set;} public Reservation Reservation {get;set;} = null!;
}
public class Payment {
    public int Id {get;set;}
    public int ReservationId {get;set;} public Reservation Reservation {get;set;} = null!;
    public decimal Amount {get;set;}
    [Required, StringLength(30)] public string Method {get;set;} = "Cash";
    public DateTime PaidAt {get;set;} = DateTime.UtcNow;
    [StringLength(20)] public string Status {get;set;} = "Paid";
}

public class PaymentReceipt {
    public int ReservationId {get;set;}
    public Reservation Reservation {get;set;} = null!;
    public byte[] Content {get;set;} = [];
    public string Mime {get;set;} = "application/pdf";
    public DateTime UploadedAt {get;set;} = DateTime.UtcNow;
}
