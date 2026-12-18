using GrandHotel.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace GrandHotel.Controllers;
public class HomeController(HotelDb db):Controller {
    public async Task<IActionResult> Index(){
        var rooms=await db.Rooms.AsNoTracking().Select(x=>new{x.Id,x.RoomTypeId}).ToListAsync();
        var photos=await db.RoomPhotos.AsNoTracking().OrderBy(x=>x.Slot).Select(x=>new{x.Id,x.RoomId}).ToListAsync();
        var roomTypes=rooms.ToDictionary(x=>x.Id,x=>x.RoomTypeId);
        ViewBag.TypeCovers=photos.Where(x=>roomTypes.ContainsKey(x.RoomId))
            .GroupBy(x=>roomTypes[x.RoomId]).ToDictionary(x=>x.Key,x=>x.First().Id);
        return View((await db.RoomTypes.ToListAsync()).OrderBy(x=>x.PricePerNight).ToList());
    }
    public IActionResult About()=>View(); public IActionResult Error()=>View();
}
