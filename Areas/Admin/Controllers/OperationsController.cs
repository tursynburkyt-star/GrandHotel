using GrandHotel.Data;using GrandHotel.Models;using GrandHotel.Services;using Microsoft.AspNetCore.Authorization;using Microsoft.AspNetCore.Mvc;using Microsoft.EntityFrameworkCore;
namespace GrandHotel.Areas.Admin.Controllers;
[Area("Admin"),Authorize(Roles="Admin")]
public class OperationsController(HotelDb db,AuditLog audit):Controller {
 public async Task<IActionResult> Index()=>View(await db.ServiceRequests.Include(x=>x.Reservation).ThenInclude(x=>x.Room).Include(x=>x.Reservation).ThenInclude(x=>x.Guest).OrderByDescending(x=>x.Id).ToListAsync());
 [HttpPost] public async Task<IActionResult> Status(int id,string status){if(status is not ("Pending" or "InProgress" or "Done" or "Cancelled"))return BadRequest();var item=await db.ServiceRequests.Include(x=>x.Reservation).ThenInclude(x=>x.Room).Include(x=>x.Reservation).ThenInclude(x=>x.Guest).SingleOrDefaultAsync(x=>x.Id==id);if(item==null)return NotFound();if(item.Status is "Done" or "Cancelled")return RedirectToAction(nameof(Index));if(item.Status==status)return RedirectToAction(nameof(Index));item.Status=status;
 if(item.Service=="Room cleaning" && item.Reservation.Status==ReservationStatus.CheckedIn && item.Reservation.Room.CleaningStatus!="Maintenance"){
    if(status=="Done")item.Reservation.Room.CleaningStatus="Clean";
    else if(status=="InProgress")item.Reservation.Room.CleaningStatus="Cleaning";
 }
 db.UserNotifications.Add(new UserNotification{UserId=item.Reservation.Guest.UserId,Title="Қызмет сұранысы",Message=$"#{item.Id}: {ServiceCatalog.Label(item.Service)} — {ServiceCatalog.Status(status)}"});
 await db.SaveChangesAsync();TempData["Notice"]="Қызмет күйі жаңартылды.";return RedirectToAction(nameof(Index));}
 public async Task<IActionResult> History(bool errors=false){ViewBag.Errors=errors;return View(await audit.Read(errors));}
}
