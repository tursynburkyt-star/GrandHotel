using GrandHotel.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace GrandHotel.Controllers;
[Authorize(Roles="Client")]
public class NotificationsController(HotelDb db,UserManager<IdentityUser> users):Controller {
    public async Task<IActionResult> Index() {
        var uid=users.GetUserId(User);
        if(uid==null)return Challenge();
        return View(await db.UserNotifications.Where(x=>x.UserId==uid).OrderByDescending(x=>x.CreatedAt).Take(100).ToListAsync());
    }
    [HttpPost] public async Task<IActionResult> MarkRead(long id) {
        var uid=users.GetUserId(User);
        var notification=await db.UserNotifications.SingleOrDefaultAsync(x=>x.Id==id && x.UserId==uid);
        if(notification==null)return NotFound();
        notification.IsRead=true;await db.SaveChangesAsync();return RedirectToAction(nameof(Index));
    }
}
