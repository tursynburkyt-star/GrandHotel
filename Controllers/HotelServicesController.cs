using GrandHotel.Data;
using GrandHotel.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using GrandHotel.Services;
namespace GrandHotel.Controllers;
public class HotelServicesController(HotelDb db,UserManager<IdentityUser> users):Controller {
    public async Task<IActionResult> Index(){
        var id=users.GetUserId(User);
        var bookings=new List<Reservation>(); var requests=new List<ServiceRequest>();
        if(id!=null && User.IsInRole("Client")){
            var today=HotelClock.Today;
            bookings=await db.Reservations.AsNoTracking().Include(r=>r.Room).Where(r=>r.Guest.UserId==id && !r.Archived && (r.Status==ReservationStatus.Confirmed || r.Status==ReservationStatus.CheckedIn) && r.CheckOut>=today).OrderBy(r=>r.CheckIn).ToListAsync();
            requests=await db.ServiceRequests.AsNoTracking().Include(x=>x.Reservation).ThenInclude(r=>r.Room).Where(x=>x.Reservation.Guest.UserId==id).OrderByDescending(x=>x.Id).Take(100).ToListAsync();
        }
        ViewBag.Bookings=bookings; return View(requests);
    }
    [Authorize(Roles="Client"),HttpPost]
    public async Task<IActionResult> SubmitRequest(int reservationId,string service){
        var r=await db.Reservations.SingleOrDefaultAsync(r=>r.Id==reservationId && r.Guest.UserId==users.GetUserId(User) && !r.Archived && r.CheckOut>=HotelClock.Today);
        if(r==null || !ServiceCatalog.CanRequest(service,r.Status)){
            TempData["Notice"]="Бұл қызметке жарамды брондау қажет.";return RedirectToAction(nameof(Index));
        }
        if(await db.ServiceRequests.AnyAsync(x=>x.ReservationId==r.Id && x.Service==service && (x.Status=="Pending" || x.Status=="InProgress"))){
            TempData["Notice"]="Бұл қызметке белсенді сұраныс бар.";return RedirectToAction(nameof(Index));
        }
        db.ServiceRequests.Add(new ServiceRequest{ReservationId=r.Id,Service=service});
        await db.SaveChangesAsync();TempData["Notice"]="Сұраныс жіберілді";return RedirectToAction(nameof(Index));
    }
}
