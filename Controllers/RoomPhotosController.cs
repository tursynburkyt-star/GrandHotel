using GrandHotel.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace GrandHotel.Controllers;
public class RoomPhotosController(HotelDb db):Controller {
    [HttpGet]
    public async Task<IActionResult> Image(int id) {
        var img=await db.RoomPhotos.AsNoTracking().Where(x=>x.Id==id)
            .Select(x=>new{x.Content,x.Mime}).SingleOrDefaultAsync();
        if(img==null)return NotFound();
        Response.Headers["X-Content-Type-Options"]="nosniff";
        Response.Headers["Cache-Control"]="no-store";
        return File(img.Content,img.Mime);
    }
}
