using GrandHotel.Data;
using GrandHotel.Models;
using Microsoft.EntityFrameworkCore;
namespace GrandHotel.Services;
public record AuditEntry(DateTime Date,string Actor,string Action,int Status,string? Error);
public class AuditLog(HotelDb db, ILogger<AuditLog> logger) {
    public async Task Write(AuditEntry e) {
        try {
            db.ActivityEvents.Add(new ActivityEvent {Date=e.Date,Actor=e.Actor[..Math.Min(e.Actor.Length,128)],
                Action=e.Action[..Math.Min(e.Action.Length,350)],Status=e.Status,
                Error=e.Error is null?null:e.Error[..Math.Min(e.Error.Length,180)]});
            await db.SaveChangesAsync();
        } catch (Exception ex) { logger.LogWarning(ex,"Audit DB write failed"); }
    }
    public async Task<List<AuditEntry>> Read(bool errors) => (await db.ActivityEvents.AsNoTracking()
        .Where(x=>errors?x.Error!=null:x.Error==null)
        .OrderByDescending(x=>x.Date).Take(250)
        .Select(x=>new {x.Date,x.Actor,x.Action,x.Status,x.Error}).ToListAsync())
        .Select(x=>new AuditEntry(x.Date,x.Actor,x.Action,x.Status,x.Error)).ToList();
}
