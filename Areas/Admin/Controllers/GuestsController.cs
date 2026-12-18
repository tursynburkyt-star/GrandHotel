using GrandHotel.Data; using GrandHotel.ViewModels; using Microsoft.AspNetCore.Authorization; using Microsoft.AspNetCore.Mvc; using Microsoft.EntityFrameworkCore;
namespace GrandHotel.Areas.Admin.Controllers;
[Area("Admin"),Authorize(Roles="Admin")]
public class GuestsController(HotelDb db):Controller {
 public async Task<IActionResult> Index(string? q){var list=db.Guests.Include(x=>x.User).Include(x=>x.Reservations).AsQueryable();if(!string.IsNullOrWhiteSpace(q))list=list.Where(x=>x.FullName.Contains(q)||x.User.Email!.Contains(q)||x.Phone.Contains(q));ViewBag.Q=q;return View(await list.OrderBy(x=>x.FullName).ToListAsync());}
 public async Task<IActionResult> Edit(int id){var g=await db.Guests.FindAsync(id);if(g==null)return NotFound();return View(new GuestForm{Id=g.Id,FullName=g.FullName,Phone=g.Phone});}
 [HttpPost] public async Task<IActionResult> Edit(GuestForm f){if(!ModelState.IsValid)return View(f);var g=await db.Guests.FindAsync(f.Id);if(g==null)return NotFound();g.FullName=f.FullName;g.Phone=f.Phone;await db.SaveChangesAsync();TempData["Notice"]="Қонақ мәліметі сақталды.";return RedirectToAction(nameof(Index));}
}
