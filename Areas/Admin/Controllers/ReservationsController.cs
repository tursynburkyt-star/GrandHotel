using GrandHotel.Data; using GrandHotel.Models; using GrandHotel.Services; using Microsoft.AspNetCore.Authorization; using Microsoft.AspNetCore.Mvc; using Microsoft.EntityFrameworkCore;
namespace GrandHotel.Areas.Admin.Controllers;
[Area("Admin"),Authorize(Roles="Admin")]
public class ReservationsController(HotelDb db,BookingService booking):Controller {
 public async Task<IActionResult> Index(string? status,bool archive=false){var q=db.Reservations.Include(x=>x.Guest).ThenInclude(x=>x.User).Include(x=>x.Room).ThenInclude(x=>x.RoomType).Include(x=>x.Payments).Where(x=>x.Archived==archive).AsQueryable();ViewBag.Archive=archive;if(Enum.TryParse<ReservationStatus>(status,out var s)&&Enum.IsDefined(s))q=q.Where(x=>x.Status==s);return View(await q.OrderByDescending(x=>x.Id).ToListAsync());}
 [HttpPost] public async Task<IActionResult> CheckIn(int id){TempData["Notice"]=await booking.ChangeStatus(id,ReservationStatus.CheckedIn)??"Қонақ келді (Check-in).";return RedirectToAction(nameof(Index));}
 [HttpPost] public async Task<IActionResult> CheckOut(int id){TempData["Notice"]=await booking.ChangeStatus(id,ReservationStatus.Completed)??"Қонақ шықты (Check-out). Бөлме тазалауды қажет етеді.";return RedirectToAction(nameof(Index));}
 [HttpPost] public async Task<IActionResult> Complete(int id){TempData["Notice"]=await booking.ChangeStatus(id,ReservationStatus.Completed)??"Аяқталды";return RedirectToAction(nameof(Index));}
 [HttpPost] public async Task<IActionResult> Archive(int id){var r=await db.Reservations.FindAsync(id);if(r==null)return NotFound();if(r.Status is not (ReservationStatus.Cancelled or ReservationStatus.Completed))return BadRequest();r.Archived=!r.Archived;await db.SaveChangesAsync();return RedirectToAction(nameof(Index),new{archive=!r.Archived});}
 [HttpPost] public async Task<IActionResult> Confirm(int id){TempData["Notice"]=await booking.ChangeStatus(id,ReservationStatus.Confirmed)??"Брондау расталды.";return RedirectToAction(nameof(Index));}
 [HttpPost] public async Task<IActionResult> Cancel(int id){TempData["Notice"]=await booking.ChangeStatus(id,ReservationStatus.Cancelled)??"Брондау тоқтатылды.";return RedirectToAction(nameof(Index));}
 [HttpPost] public async Task<IActionResult> Pay(int id,string method){TempData["Notice"]=await booking.Pay(id,method)??"Төлем тіркелді.";return RedirectToAction(nameof(Index));}
 public async Task<IActionResult> Payments(){ViewBag.Receipts=(await db.PaymentReceipts.Select(x=>x.ReservationId).ToListAsync()).ToHashSet();return View(await db.Payments.Include(x=>x.Reservation).ThenInclude(x=>x.Guest).OrderByDescending(x=>x.PaidAt).ToListAsync());}
 public async Task<IActionResult> ReceiptFile(int id){var r=await db.PaymentReceipts.FindAsync(id);if(r==null)return NotFound();var ext=r.Mime=="application/pdf"?"pdf":r.Mime=="image/png"?"png":"jpg";Response.Headers["X-Content-Type-Options"]="nosniff";return File(r.Content,r.Mime,$"Transfer-{id}.{ext}");}
 [HttpPost] public async Task<IActionResult> Refund(int id){TempData["Notice"]=await booking.Refund(id)??"Қайтару тіркелді.";return RedirectToAction(nameof(Payments));}

}
