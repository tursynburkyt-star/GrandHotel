using GrandHotel.Data; using GrandHotel.Models; using GrandHotel.ViewModels; using Microsoft.AspNetCore.Authorization; using Microsoft.AspNetCore.Mvc; using Microsoft.AspNetCore.Mvc.Rendering; using Microsoft.EntityFrameworkCore; using GrandHotel.Models;
namespace GrandHotel.Areas.Admin.Controllers;
[Area("Admin"),Authorize(Roles="Admin")]
public class RoomsController(HotelDb db):Controller {
 public async Task<IActionResult> Index(DateTime? from, DateTime? to){
 var start=(from??GrandHotel.Services.HotelClock.Today).Date; if(start.Year>=9999)start=GrandHotel.Services.HotelClock.Today; var end=(to??start.AddDays(1)).Date;
 if(end<=start || (end-start).TotalDays>366){start=GrandHotel.Services.HotelClock.Today;end=start.AddDays(1);}
 ViewBag.From=start;ViewBag.To=end;
 ViewBag.Busy=(await db.ReservationNights.Where(n=>n.Night>=start && n.Night<end).Select(n=>n.RoomId).Distinct().ToListAsync()).ToHashSet();
 ViewBag.Future=(await db.ReservationNights.Where(n=>n.Night>=GrandHotel.Services.HotelClock.Today).Select(n=>n.RoomId).Distinct().ToListAsync()).ToHashSet();
 return View(await db.Rooms.Include(x=>x.RoomType).OrderBy(x=>x.Number).ToListAsync());}
 private async Task Types()=>ViewBag.Types=new SelectList((await db.RoomTypes.ToListAsync()).OrderBy(x=>x.PricePerNight).ToList(),"Id","Name");
 public async Task<IActionResult> Edit(int? id){await Types();if(id==null)return View(new RoomForm());
 ViewBag.ExistingPhotos=await db.RoomPhotos.Where(x=>x.RoomId==id).OrderBy(x=>x.Slot).Select(x=>new PhotoSlot {Id=x.Id,Slot=x.Slot}).ToListAsync();
 var r=await db.Rooms.FindAsync(id);if(r==null)return NotFound();return View(new RoomForm{Id=r.Id,Number=r.Number,Floor=r.Floor,RoomTypeId=r.RoomTypeId,IsActive=r.IsActive});}
 [HttpPost] public async Task<IActionResult> Edit(RoomForm f){await Types();f.Number=(f.Number??"").Trim();if(f.Number.Length==0)ModelState.AddModelError("Number","Нөмір қажет.");if(!await db.RoomTypes.AnyAsync(x=>x.Id==f.RoomTypeId))ModelState.AddModelError("RoomTypeId","Бөлме түрі жоқ.");if(await db.Rooms.AnyAsync(x=>x.Number==f.Number && x.Id!=f.Id))ModelState.AddModelError("Number","Мұндай нөмір бар.");if(!ModelState.IsValid){ViewBag.ExistingPhotos=await db.RoomPhotos.Where(x=>x.RoomId==f.Id).OrderBy(x=>x.Slot).Select(x=>new PhotoSlot{Id=x.Id,Slot=x.Slot}).ToListAsync();return View(f);}
 var r=f.Id==0?new Room():await db.Rooms.FindAsync(f.Id);if(r==null)return NotFound();r.Number=f.Number;r.Floor=f.Floor;r.RoomTypeId=f.RoomTypeId;r.IsActive=f.IsActive;if(f.Id==0)db.Rooms.Add(r);try{await db.SaveChangesAsync();}catch(DbUpdateException){ModelState.AddModelError("","Сақтау мүмкін болмады.");ViewBag.ExistingPhotos=await db.RoomPhotos.Where(x=>x.RoomId==f.Id).OrderBy(x=>x.Slot).Select(x=>new PhotoSlot{Id=x.Id,Slot=x.Slot}).ToListAsync();return View(f);}TempData["Notice"]="Бөлме сақталды.";return RedirectToAction(nameof(Index));}
 [HttpPost,RequestSizeLimit(5*1024*1024)] public async Task<IActionResult> Photo(int id,int slot,IFormFile? photo){
 if(!await db.Rooms.AnyAsync(x=>x.Id==id))return NotFound();
 if(slot<1||slot>5||photo==null||photo.Length<5||photo.Length>3*1024*1024){TempData["Notice"]="JPG фотосын таңдаңыз (3 МБ дейін).";return RedirectToAction(nameof(Edit),new{id});}
 using var ms=new MemoryStream();await photo.CopyToAsync(ms);var bytes=ms.ToArray();
 if(bytes[0]!=255||bytes[1]!=216||bytes[2]!=255||bytes[^2]!=255||bytes[^1]!=217){TempData["Notice"]="Тек JPG фотосы қабылданады.";return RedirectToAction(nameof(Edit),new{id});}
 var current=await db.RoomPhotos.SingleOrDefaultAsync(x=>x.RoomId==id && x.Slot==slot);
 if(current==null)db.RoomPhotos.Add(new RoomPhoto{RoomId=id,Slot=slot,Content=bytes,Mime="image/jpeg"});
 else{current.Content=bytes;current.UploadedAt=DateTime.UtcNow;}
 await db.SaveChangesAsync();TempData["Notice"]="Фото ортақ деректер базасына сақталды. Ол онлайн сервер қайта қосылса да жоғалмайды.";
 return RedirectToAction(nameof(Edit),new{id});}
 [HttpPost] public async Task<IActionResult> RemovePhoto(int id,int slot){
 var photo=await db.RoomPhotos.SingleOrDefaultAsync(x=>x.RoomId==id && x.Slot==slot);
 if(photo==null)return NotFound();db.RoomPhotos.Remove(photo);await db.SaveChangesAsync();
 TempData["Notice"]="Фото жойылды.";return RedirectToAction(nameof(Edit),new{id});}
 [HttpPost] public async Task<IActionResult> Clean(int id,string status){if(status is not ("Clean" or "Dirty" or "Cleaning" or "Maintenance"))return BadRequest();var r=await db.Rooms.FindAsync(id);if(r==null)return NotFound();r.CleaningStatus=status;await db.SaveChangesAsync();return RedirectToAction(nameof(Index));}
 [HttpPost] public async Task<IActionResult> Delete(int id){var r=await db.Rooms.FindAsync(id);if(r==null)return NotFound();if(await db.Reservations.AnyAsync(x=>x.RoomId==id)){r.IsActive=false;TempData["Notice"]="Брондау тарихы сақталды. Бөлме каталогтан жасырылды.";}else{db.Rooms.Remove(r);TempData["Notice"]="Бөлме жойылды.";}try{await db.SaveChangesAsync();}catch(DbUpdateException){TempData["Notice"]="Бөлме қазір қолданылуда. Қайта тексеріңіз.";}return RedirectToAction(nameof(Index));}
}
