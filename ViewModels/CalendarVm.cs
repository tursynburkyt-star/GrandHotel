using GrandHotel.Models;
namespace GrandHotel.ViewModels;
public class CalendarBooking {
    public int ReservationId {get;set;}
    public ReservationStatus Status {get;set;}
    public string Guest {get;set;} = "";
}
public class CalendarVm {
    public DateTime From {get;set;}
    public List<DateTime> Days {get;set;} = [];
    public List<Room> Rooms {get;set;} = [];
    public Dictionary<(int RoomId,DateTime Date),CalendarBooking> Booked {get;set;} = new();
}
