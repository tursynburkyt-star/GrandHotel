using GrandHotel.Data;
using GrandHotel.Services;
using GrandHotel.ViewModels;
using GrandHotel.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace GrandHotel.Controllers;
[Authorize(Roles="Client")]
public class ReservationsController(HotelDb db,BookingService booking,UserManager<IdentityUser> users):Controller {
    private async Task<string> Cover(int id,Room room) {
        var photoId=await db.RoomPhotos.Where(x=>x.RoomId==id).OrderBy(x=>x.Slot).Select(x=>x.Id).FirstOrDefaultAsync();
        return photoId>0?(Url.Action("Image","RoomPhotos",new{id=photoId})??GrandHotel.Services.RoomGallery.Main(room)):
            GrandHotel.Services.RoomGallery.Main(room);
    }
    private Task<Guest?> Guest()=>db.Guests.SingleOrDefaultAsync(x=>x.UserId==users.GetUserId(User));
    private async Task<Dictionary<int,int>> Covers()=>(await db.RoomPhotos.OrderBy(x=>x.Slot).Select(x=>new{x.Id,x.RoomId}).ToListAsync()).GroupBy(x=>x.RoomId).ToDictionary(x=>x.Key,x=>x.First().Id);
    public async Task<IActionResult> Index(){var g=await Guest();if(g==null)return Forbid();ViewBag.Covers=await Covers();return View(await db.Reservations.Include(x=>x.Room).ThenInclude(x=>x.RoomType).Include(x=>x.Payments).Where(x=>x.GuestId==g.Id).OrderByDescending(x=>x.Id).ToListAsync());}
    public async Task<IActionResult> Payments(){var g=await Guest();if(g==null)return Forbid();ViewBag.Covers=await Covers();return View(await db.Reservations.Include(x=>x.Room).ThenInclude(x=>x.RoomType).Include(x=>x.Payments).Where(x=>x.GuestId==g.Id).OrderByDescending(x=>x.Id).ToListAsync());}
    public async Task<IActionResult> Create(int roomId,SearchForm f){var room=await db.Rooms.Include(x=>x.RoomType).SingleOrDefaultAsync(x=>x.Id==roomId && x.IsActive);if(room==null)return NotFound();ViewBag.Room=room;ViewBag.PhotoUrl=await Cover(room.Id,room);return View(new BookingForm{RoomId=roomId,CheckIn=f.CheckIn,CheckOut=f.CheckOut,GuestCount=f.GuestCount});}
    [HttpPost] public async Task<IActionResult> Create(BookingForm f){var g=await Guest();if(g==null)return Forbid();var room=await db.Rooms.Include(x=>x.RoomType).SingleOrDefaultAsync(x=>x.Id==f.RoomId && x.IsActive);if(room==null)return NotFound();ViewBag.Room=room;ViewBag.PhotoUrl=await Cover(room.Id,room);
        if(!ModelState.IsValid)return View(f);var result=await booking.Book(g.Id,f);if(result.Error!=null){ModelState.AddModelError("",result.Error);return View(f);}TempData["Notice"]=$"Брондау №{result.Id} қабылданды! Төлем тәсілін таңдаңыз.";return RedirectToAction(nameof(Checkout),new{id=result.Id});}
    [HttpGet] public async Task<IActionResult> Reschedule(int id) {
        var g=await Guest();if(g==null)return Forbid();
        var r=await db.Reservations.Include(x=>x.Payments).SingleOrDefaultAsync(x=>x.Id==id && x.GuestId==g.Id);
        if(r==null)return NotFound();
        if(r.Status!=ReservationStatus.Pending || r.Payments.Any(x=>x.Status is "Paid" or "DemoPaid"))return BadRequest("Бұл брондаудың күнін өзгертуге болмайды.");
        ViewBag.Reservation=r;
        return View(new RescheduleForm{ReservationId=id,CheckIn=r.CheckIn,CheckOut=r.CheckOut,GuestCount=r.GuestCount});
    }
    [HttpPost] public async Task<IActionResult> Reschedule(RescheduleForm f) {
        if(!ModelState.IsValid)return View(f);
        var g=await Guest();if(g==null)return Forbid();
        var error=await booking.Reschedule(f.ReservationId,g.Id,f);
        TempData["Notice"]=error??"Брондау күндері жаңартылды.";
        return error==null?RedirectToAction(nameof(Index)):RedirectToAction(nameof(Reschedule),new{id=f.ReservationId});
    }
    private Task<Reservation?> Owned(int id,int guestId)=>db.Reservations.Include(x=>x.Room).ThenInclude(x=>x.RoomType).Include(x=>x.Payments).SingleOrDefaultAsync(x=>x.Id==id && x.GuestId==guestId);
    [HttpGet] public async Task<IActionResult> Checkout(int id){var g=await Guest();if(g==null)return Forbid();var r=await Owned(id,g.Id);if(r==null)return NotFound();if(!PaymentLabels.CanPay(r))return RedirectToAction(nameof(Index));ViewBag.PhotoUrl=await Cover(r.RoomId,r.Room);return View(r);}
    [HttpPost,RequestSizeLimit(6*1024*1024)] public async Task<IActionResult> RequestPayment(int id,string method,IFormFile? receipt){
        var g=await Guest();if(g==null)return Forbid();byte[]? bytes=null;string? mime=null;
        if(method=="Transfer"){
            if(receipt is null || receipt.Length<5 || receipt.Length>5*1024*1024){TempData["Notice"]="PDF, JPG немесе PNG түбіртегін жүктеңіз (5 МБ дейін).";return RedirectToAction(nameof(Checkout),new{id});}
            using var buffer=new MemoryStream();await receipt.CopyToAsync(buffer);bytes=buffer.ToArray();
            mime=bytes.AsSpan().StartsWith("%PDF-"u8)?"application/pdf":bytes.AsSpan().StartsWith(new byte[]{0xff,0xd8,0xff})?"image/jpeg":bytes.AsSpan().StartsWith(new byte[]{137,80,78,71,13,10,26,10})?"image/png":null;
            if(mime==null){TempData["Notice"]="Файл форматы дұрыс емес.";return RedirectToAction(nameof(Checkout),new{id});}
        }
        var error=await booking.RequestPayment(id,g.Id,method,bytes,mime);
        if(error!=null){TempData["Notice"]=error;return RedirectToAction(nameof(Payments));}
        TempData["Notice"]=error??(method is "CardDemo" or "QrDemo"?"Демо төлем сәтті орындалды!":"Төлем тәсілі сақталды. Әкімшінің растауын күтіңіз.");return RedirectToAction(nameof(Index));
    }
    public async Task<IActionResult> Receipt(int id){var g=await Guest();if(g==null)return Forbid();var r=await Owned(id,g.Id);var p=r?.Payments.SingleOrDefault();if(r==null || p==null || !PaymentLabels.CanRefund(p))return NotFound();return File(ReceiptPdf.Make(r,p),"application/pdf",$"GrandHotel-{id}.pdf");}
    [HttpPost] public async Task<IActionResult> Cancel(int id){var g=await Guest();if(g==null)return Forbid();TempData["Notice"]=await booking.ChangeStatus(id,ReservationStatus.Cancelled,g.Id)??"Брондау тоқтатылды.";return RedirectToAction(nameof(Index));}
}
