using GrandHotel.Data; using GrandHotel.Models; using GrandHotel.ViewModels; using Microsoft.AspNetCore.Authorization; using Microsoft.AspNetCore.Mvc; using Microsoft.EntityFrameworkCore;
namespace GrandHotel.Areas.Admin.Controllers;
[Area("Admin"),Authorize(Roles="Admin")]
public class DashboardController(HotelDb db):Controller {
 public async Task<IActionResult> Index(){var today=GrandHotel.Services.HotelClock.Today;var month=GrandHotel.Services.HotelClock.LocalToUtc(new DateTime(today.Year,today.Month,1));return View(new DashboardVm{Rooms=await db.Rooms.CountAsync(x=>x.IsActive),Guests=await db.Guests.CountAsync(),Pending=await db.Reservations.CountAsync(x=>x.Status==ReservationStatus.Pending),
 CheckedIn=await db.Reservations.CountAsync(x=>x.Status==ReservationStatus.CheckedIn),
 ArrivingToday=await db.Reservations.CountAsync(x=>x.CheckIn==today && x.Status==ReservationStatus.Confirmed),
 NeedsCleaning=await db.Rooms.CountAsync(x=>x.CleaningStatus=="Dirty"),Occupied=await db.ReservationNights.CountAsync(x=>x.Night==today),Revenue=(await db.Payments.Where(x=>x.Status=="Paid").Select(x=>x.Amount).ToListAsync()).Sum(),MonthRevenue=(await db.Payments.Where(x=>x.Status=="Paid" && x.PaidAt>=month).Select(x=>x.Amount).ToListAsync()).Sum(),Recent=await db.Reservations.Include(x=>x.Guest).Include(x=>x.Room).OrderByDescending(x=>x.Id).Take(8).ToListAsync()});}
}
