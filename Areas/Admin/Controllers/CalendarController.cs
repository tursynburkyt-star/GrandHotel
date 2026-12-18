using GrandHotel.Data;
using GrandHotel.Services;
using GrandHotel.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace GrandHotel.Areas.Admin.Controllers;
[Area("Admin"),Authorize(Roles="Admin")]
public class CalendarController(HotelDb db):Controller {
    public async Task<IActionResult> Index(DateTime? from,int days=14) {
        var start=(from??HotelClock.Today).Date;
        if(start<HotelClock.Today.AddYears(-1) || start>HotelClock.Today.AddYears(2))start=HotelClock.Today;
        days=days==30?30:14;
        var last=start.AddDays(days);
        var vm=new CalendarVm {
            From=start,Days=Enumerable.Range(0,days).Select(d=>start.AddDays(d)).ToList(),
            Rooms=await db.Rooms.AsNoTracking().Include(x=>x.RoomType).OrderBy(x=>x.Number).ToListAsync()
        };
        var slots=await db.ReservationNights.AsNoTracking()
            .Where(x=>x.Night>=start && x.Night<last)
            .Select(x=>new{x.RoomId,x.Night,x.ReservationId,x.Reservation.Status,x.Reservation.Guest.FullName})
            .ToListAsync();
        vm.Booked=slots.ToDictionary(x=>(x.RoomId,x.Night.Date),x=>new CalendarBooking {
            ReservationId=x.ReservationId,Status=x.Status,Guest=x.FullName
        });
        return View(vm);
    }
}
