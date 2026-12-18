using GrandHotel.Data;
using GrandHotel.Services;
using GrandHotel.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace GrandHotel.Controllers;
public class RoomsController(HotelDb db,BookingService booking):Controller {
    public async Task<IActionResult> Index(SearchForm f){
        var vm=new RoomCatalog{Search=f}; var err=BookingService.Validate(f);
        if(err!=null) ModelState.AddModelError("",err);
        if(ModelState.IsValid) {
            vm.Rooms=(await booking.Available(f).ToListAsync()).OrderBy(x=>x.RoomType.PricePerNight).ThenBy(x=>x.Number).ToList();
            var ids=vm.Rooms.Select(x=>x.Id).ToArray();
            var covers=await db.RoomPhotos.Where(x=>ids.Contains(x.RoomId)).OrderBy(x=>x.Slot)
                .Select(x=>new{x.Id,x.RoomId}).ToListAsync();
            vm.CoverPhotoIds=covers.GroupBy(x=>x.RoomId).ToDictionary(x=>x.Key,x=>x.First().Id);
        }
        return View(vm);
    }
    public async Task<IActionResult> Details(int id,SearchForm f){
        var room=await db.Rooms.Include(x=>x.RoomType).SingleOrDefaultAsync(x=>x.Id==id && x.IsActive); if(room==null) return NotFound();
        ViewBag.Search=f;
        ViewBag.PhotoIds=await db.RoomPhotos.Where(x=>x.RoomId==room.Id).Select(x=>new PhotoSlot{Id=x.Id,Slot=x.Slot}).ToListAsync();
        return View(room);
    }
}
