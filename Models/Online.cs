using System.ComponentModel.DataAnnotations;
namespace GrandHotel.Models;
// Image bytes belong to the shared database: uploads survive web server redeploys.
public class RoomPhoto {
    public int Id {get;set;}
    public int RoomId {get;set;}
    public Room Room {get;set;} = null!;
    [Range(1,5)] public int Slot {get;set;}
    public byte[] Content {get;set;} = [];
    [StringLength(30)] public string Mime {get;set;} = "image/jpeg";
    public DateTime UploadedAt {get;set;} = DateTime.UtcNow;
}
public class ActivityEvent {
    public long Id {get;set;}
    public DateTime Date {get;set;} = DateTime.UtcNow;
    [StringLength(128)] public string Actor {get;set;} = "";
    [StringLength(350)] public string Action {get;set;} = "";
    public int Status {get;set;}
    [StringLength(180)] public string? Error {get;set;}
}
public class UserNotification {
    public long Id {get;set;}
    [StringLength(128)] public string UserId {get;set;} = "";
    [StringLength(120)] public string Title {get;set;} = "";
    [StringLength(500)] public string Message {get;set;} = "";
    public DateTime CreatedAt {get;set;} = DateTime.UtcNow;
    public bool IsRead {get;set;}
}
