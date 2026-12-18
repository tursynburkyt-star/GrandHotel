using GrandHotel.Data;
using GrandHotel.Models;
using GrandHotel.ViewModels;
using Microsoft.EntityFrameworkCore;
namespace GrandHotel.Services;
public class BookingService(HotelDb db) {
    public static string? Validate(SearchForm f) => f.CheckIn.Date<HotelClock.Today || f.CheckOut.Date<=f.CheckIn.Date || (f.CheckOut.Date-f.CheckIn.Date).TotalDays>30 || f.CheckIn.Date>HotelClock.Today.AddYears(1) || f.GuestCount<1 || f.GuestCount>12 ? "Күндерді және қонақ санын тексеріңіз (1–30 түн)." : null;
    public IQueryable<Room> Available(SearchForm f) => db.Rooms.Include(x=>x.RoomType).Where(x=>x.IsActive && (x.CleaningStatus!="Maintenance" && (f.CheckIn.Date != HotelClock.Today || x.CleaningStatus=="Clean")) && x.RoomType.Capacity>=f.GuestCount && !db.ReservationNights.Any(n=>n.RoomId==x.Id && n.Night>=f.CheckIn.Date && n.Night<f.CheckOut.Date));
    public async Task<(int Id,string? Error)> Book(int guestId, BookingForm f) {
        if(Validate(f) is string error) return (0,error);
        await using var tx=await db.Database.BeginTransactionAsync();
        // SQLite write transaction plus the unique (RoomId, Night) key prevents overlapping reservations.
        await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE \"Rooms\" SET \"IsActive\" = \"IsActive\" WHERE \"Id\" = {f.RoomId}");
        var room=await Available(f).SingleOrDefaultAsync(x=>x.Id==f.RoomId);
        if(room is null) return (0,"Бөлме бос емес немесе қонақ саны сәйкес келмейді.");
        var r=new Reservation{GuestId=guestId,RoomId=room.Id,CheckIn=f.CheckIn.Date,CheckOut=f.CheckOut.Date,GuestCount=f.GuestCount,PricePerNight=room.RoomType.PricePerNight,Total=room.RoomType.PricePerNight*(f.CheckOut.Date-f.CheckIn.Date).Days};
        for(var d=r.CheckIn;d<r.CheckOut;d=d.AddDays(1)) r.Nights.Add(new ReservationNight{RoomId=room.Id,Night=d});
        db.Reservations.Add(r);
        var userId=await db.Guests.Where(x=>x.Id==guestId).Select(x=>x.UserId).SingleAsync();
        db.UserNotifications.Add(new UserNotification {UserId=userId,Title="Брондау жіберілді",Message=$"№{room.Number} бөлмесі {r.CheckIn:dd.MM}–{r.CheckOut:dd.MM} күндеріне сұралды."});
        try { await db.SaveChangesAsync(); await tx.CommitAsync(); return (r.Id,null); }
        catch(DbUpdateException) { await tx.RollbackAsync(); db.ChangeTracker.Clear(); return (0,"Брондау сақталмады. Бөлменің бос екенін қайта тексеріңіз."); }
    }
    public async Task<string?> ChangeStatus(int id, ReservationStatus target, int? guestId=null) {
        await using var tx=await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE \"Reservations\" SET \"Status\" = \"Status\" WHERE \"Id\" = {id}");
        var r=await db.Reservations.Include(x=>x.Nights).Include(x=>x.Payments).SingleOrDefaultAsync(x=>x.Id==id && (guestId==null || x.GuestId==guestId));
        if(r is null) return "Брондау табылмады.";
        if(target==ReservationStatus.Confirmed && r.Status==ReservationStatus.Pending) r.Status=target;
        else if(target==ReservationStatus.CheckedIn && guestId==null && r.Status==ReservationStatus.Confirmed
                && r.CheckIn.Date<=HotelClock.Today && r.CheckOut.Date>HotelClock.Today) {
            var room=await db.Rooms.FindAsync(r.RoomId);
            if(room?.CleaningStatus!="Clean")return "Алдымен бөлменің тазалау мәртебесін «Таза» етіңіз.";
            r.Status=target;r.CheckInAt=DateTime.UtcNow;
        }
        else if(target==ReservationStatus.Completed && guestId==null
                && (r.Status==ReservationStatus.CheckedIn || (r.Status==ReservationStatus.Confirmed && r.CheckOut<=HotelClock.Today))) {
            r.Status=target;r.CheckOutAt=DateTime.UtcNow;
            db.ReservationNights.RemoveRange(r.Nights);
            var room=await db.Rooms.FindAsync(r.RoomId);if(room!=null)room.CleaningStatus="Dirty";
        }
        else if(target==ReservationStatus.Cancelled && (r.Status==ReservationStatus.Pending || r.Status==ReservationStatus.Confirmed)
                && !r.Payments.Any(p=>p.Status=="Paid" || p.Status=="DemoPaid")) {
            r.Status=target;db.ReservationNights.RemoveRange(r.Nights);
            foreach(var pay in r.Payments.Where(p=>p.Status=="Pending"))pay.Status="Cancelled";
        }
        else return "Мәртебені өзгерту мүмкін емес. Төленген брондау үшін әкімшіге хабарласыңыз.";
        var userId=await db.Guests.Where(x=>x.Id==r.GuestId).Select(x=>x.UserId).SingleAsync();
        db.UserNotifications.Add(new UserNotification {UserId=userId,Title="Брондау мәртебесі",
            Message=$"#{r.Id}: {target} (бөлме №{r.RoomId})."});
        await db.SaveChangesAsync();await tx.CommitAsync();return null;
    }
    // Locked, atomic rescheduling. The UNIQUE(RoomId, Night) index is the final safeguard.
    public async Task<string?> Reschedule(int id,int guestId,RescheduleForm form) {
        if(Validate(form) is string invalid)return invalid;
        await using var tx=await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE \"Reservations\" SET \"Status\" = \"Status\" WHERE \"Id\" = {id}");
        var reservation=await db.Reservations.Include(x=>x.Payments)
            .SingleOrDefaultAsync(x=>x.Id==id && x.GuestId==guestId);
        if(reservation is null)return "Брондау табылмады.";
        if(reservation.Status!=ReservationStatus.Pending || reservation.Payments.Any(x=>x.Status is "Paid" or "DemoPaid"))
            return "Күнді өзгерту үшін брондау күтілуде және төленбеген болуы керек.";
        await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE \"Rooms\" SET \"IsActive\" = \"IsActive\" WHERE \"Id\" = {reservation.RoomId}");
        var room=await db.Rooms.Include(x=>x.RoomType).SingleAsync(x=>x.Id==reservation.RoomId);
        if(form.GuestCount>room.RoomType.Capacity)return "Қонақ саны бөлме сыйымдылығынан асады.";
        if(await db.ReservationNights.AnyAsync(n=>n.RoomId==room.Id && n.ReservationId!=id && n.Night>=form.CheckIn.Date && n.Night<form.CheckOut.Date))
            return "Таңдалған күндерге бөлме бос емес.";
        try {
            await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM \"ReservationNights\" WHERE \"ReservationId\" = {id}");
            reservation.CheckIn=form.CheckIn.Date;reservation.CheckOut=form.CheckOut.Date;
            reservation.GuestCount=form.GuestCount;
            reservation.Total=reservation.PricePerNight*(reservation.CheckOut-reservation.CheckIn).Days;
            for(var d=reservation.CheckIn;d<reservation.CheckOut;d=d.AddDays(1))
                db.ReservationNights.Add(new ReservationNight {RoomId=room.Id,ReservationId=id,Night=d});
            var uid=await db.Guests.Where(x=>x.Id==guestId).Select(x=>x.UserId).SingleAsync();
            db.UserNotifications.Add(new UserNotification {UserId=uid,Title="Брондау күндері өзгерді",Message=$"#{id}: {reservation.CheckIn:dd.MM.yyyy} — {reservation.CheckOut:dd.MM.yyyy}."});
            await db.SaveChangesAsync();await tx.CommitAsync();return null;
        } catch(DbUpdateException) {
            await tx.RollbackAsync();db.ChangeTracker.Clear();
            return "Күндер бос емес немесе өзгеріс сақталмады. Қайта тексеріңіз.";
        }
    }
    public async Task<string?> RequestPayment(int id,int guestId,string method,byte[]? receipt=null,string? mime=null) {
        if(method is not ("Cash" or "CardDemo" or "QrDemo" or "Transfer")) return "Төлем тәсілі дұрыс емес.";
        if(method=="Transfer" && (receipt==null || mime==null)) return "Түбіртекті жүктеңіз.";
        await using var tx=await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE \"Reservations\" SET \"Status\" = \"Status\" WHERE \"Id\" = {id}");
        var r=await db.Reservations.Include(x=>x.Payments).SingleOrDefaultAsync(x=>x.Id==id && x.GuestId==guestId);
        if(r is null || r.Status is not (ReservationStatus.Pending or ReservationStatus.Confirmed or ReservationStatus.CheckedIn) || r.Payments.Any(p=>p.Status!="Pending")) return "Тек белсенді, төленбеген брондауға төлем тіркеледі.";
        var payment=r.Payments.SingleOrDefault();
        if(payment is null){payment=new Payment{ReservationId=id};db.Payments.Add(payment);}
        payment.Amount=r.Total;payment.Method=method;payment.Status=method is "CardDemo" or "QrDemo" ? "DemoPaid" : "Pending";payment.PaidAt=DateTime.UtcNow;
        var previous=await db.PaymentReceipts.FindAsync(id);
        if(method=="Transfer") {
            if(previous is null) db.PaymentReceipts.Add(new PaymentReceipt{ReservationId=id,Content=receipt!,Mime=mime!});
            else {previous.Content=receipt!;previous.Mime=mime!;previous.UploadedAt=DateTime.UtcNow;}
        } else if(previous is not null) db.PaymentReceipts.Remove(previous);
        var uid=await db.Guests.Where(x=>x.Id==guestId).Select(x=>x.UserId).SingleAsync();
        db.UserNotifications.Add(new UserNotification {UserId=uid,Title="Төлем мәртебесі",
            Message=payment.Status=="DemoPaid"?$"#{id}: демо төлем расталды (нақты ақша алынған жоқ).":$"#{id}: төлем тәсілі таңдалды, әкімші растайды."});
        await db.SaveChangesAsync();await tx.CommitAsync();return null;
    }
    public async Task<string?> Pay(int id,string method) {
        if(method is not ("Cash" or "Card" or "Transfer")) return "Төлем тәсілі дұрыс емес.";
        await using var tx=await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE \"Reservations\" SET \"Status\" = \"Status\" WHERE \"Id\" = {id}");
        var r=await db.Reservations.Include(x=>x.Payments).SingleOrDefaultAsync(x=>x.Id==id);
        if(r is null || r.Status is not (ReservationStatus.Pending or ReservationStatus.Confirmed or ReservationStatus.CheckedIn) || r.Payments.Any(p=>p.Status!="Pending")) return "Тек белсенді, төленбеген брондауға төлем тіркеледі.";
        var payment=r.Payments.SingleOrDefault();
        if(payment is null){payment=new Payment{ReservationId=id};db.Payments.Add(payment);}
        payment.Method=method;payment.Amount=r.Total;payment.Status="Paid";payment.PaidAt=DateTime.UtcNow;
        var uid=await db.Guests.Where(x=>x.Id==r.GuestId).Select(x=>x.UserId).SingleAsync();
        db.UserNotifications.Add(new UserNotification{UserId=uid,Title="Төлем расталды",Message=$"Брондау #{id}: {r.Total:N0} ₸ төлемі тіркелді."});
        await db.SaveChangesAsync();await tx.CommitAsync();return null;
    }
    public async Task<string?> Refund(int id) {
        await using var tx=await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE \"Reservations\" SET \"Status\" = \"Status\" WHERE \"Id\" = {id}");
        var p=await db.Payments.SingleOrDefaultAsync(x=>x.ReservationId==id);
        if(p is null || p.Status is not ("Paid" or "DemoPaid"))return "Қайтаруға болатын төлем жоқ.";
        p.Status=p.Status=="DemoPaid"?"DemoRefunded":"Refunded";
        var guestId=await db.Reservations.Where(x=>x.Id==id).Select(x=>x.GuestId).SingleAsync();
        var uid=await db.Guests.Where(x=>x.Id==guestId).Select(x=>x.UserId).SingleAsync();
        db.UserNotifications.Add(new UserNotification{UserId=uid,Title="Қайтару мәртебесі",Message=$"Брондау #{id}: қайтару жүйеде тіркелді. Нақты банк аударымы бөлек жасалады."});
        await db.SaveChangesAsync();await tx.CommitAsync();return null;
    }
}
