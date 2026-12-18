using GrandHotel.Models;
namespace GrandHotel.Services;
public static class PaymentLabels {
 public static string Status(Payment? p)=>p?.Status switch {"Paid"=>"Төленді","DemoPaid"=>"Демо төленді","Pending"=>"Төлем расталуда","Refunded"=>"Қайтарылды","DemoRefunded"=>"Демо қайтарылды","Cancelled"=>"Бас тартылды",_=>"Төленбеген"};
 public static string Method(string? method)=>method switch {"CardDemo"=>"Visa / Mastercard — демо","QrDemo"=>"Kaspi QR — демо","Card"=>"Карта","Transfer"=>"Аударым","Cash"=>"Қолма-қол",_=>"—"};
 public static bool CanPay(Reservation r)=>(r.Status is ReservationStatus.Pending or ReservationStatus.Confirmed or ReservationStatus.CheckedIn) && r.Payments.All(p=>p.Status=="Pending");
 public static bool CanCancel(Reservation r)=>(r.Status==ReservationStatus.Pending || r.Status==ReservationStatus.Confirmed) && !r.Payments.Any(p=>p.Status is "Paid" or "DemoPaid");
 public static bool CanRefund(Payment? p)=>p?.Status is "Paid" or "DemoPaid";
}
