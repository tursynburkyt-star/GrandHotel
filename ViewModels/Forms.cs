using System.ComponentModel.DataAnnotations;
using GrandHotel.Models;
using GrandHotel.Services;
namespace GrandHotel.ViewModels;
public class LoginForm { [Required, EmailAddress] public string Email {get;set;}=""; [Required, DataType(DataType.Password)] public string Password {get;set;}=""; public string? ReturnUrl {get;set;} }
public class RegisterForm { public string? ReturnUrl {get;set;} [Required,StringLength(120)] public string FullName {get;set;}=""; [Required,Phone,StringLength(30)] public string Phone {get;set;}=""; [Required,EmailAddress,StringLength(256)] public string Email {get;set;}=""; [Required,StringLength(128,MinimumLength=10),DataType(DataType.Password)] public string Password {get;set;}=""; [Required,Compare(nameof(Password)),DataType(DataType.Password)] public string ConfirmPassword {get;set;}=""; }
public class SearchForm { [DataType(DataType.Date)] public DateTime CheckIn {get;set;}=HotelClock.Today; [DataType(DataType.Date)] public DateTime CheckOut {get;set;}=HotelClock.Today.AddDays(1); [Range(1,12)] public int GuestCount {get;set;}=2; }
public class BookingForm : SearchForm { [Range(1,int.MaxValue)] public int RoomId {get;set;} }
public class RescheduleForm : SearchForm { [Range(1,int.MaxValue)] public int ReservationId {get;set;} }
public class PhotoSlot { public int Id {get;set;} public int Slot {get;set;} }
public class RoomCatalog { public SearchForm Search {get;set;}=new(); public List<Room> Rooms {get;set;}=[]; public Dictionary<int,int> CoverPhotoIds {get;set;}=new(); }
public class RoomForm { public int Id {get;set;} [Required,StringLength(20)] public string Number {get;set;}=""; [Range(1,100)] public int Floor {get;set;}=1; [Range(1,int.MaxValue)] public int RoomTypeId {get;set;} public bool IsActive {get;set;}=true; }
public class GuestForm { public int Id {get;set;} [Required,StringLength(120)] public string FullName {get;set;}=""; [Required,Phone,StringLength(30)] public string Phone {get;set;}=""; }
public class DashboardVm { public int CheckedIn {get;set;} public int ArrivingToday {get;set;} public int NeedsCleaning {get;set;} public int Rooms {get;set;} public int Guests {get;set;} public int Pending {get;set;} public int Occupied {get;set;} public decimal Revenue {get;set;} public decimal MonthRevenue {get;set;} public List<Reservation> Recent {get;set;}=[]; }
public class ReportVm { public DateTime From {get;set;} public DateTime To {get;set;} public List<Payment> Payments {get;set;}=[]; public List<Reservation> Reservations {get;set;}=[]; public decimal Total => Payments.Sum(x=>x.Amount); }
