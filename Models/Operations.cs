using System.ComponentModel.DataAnnotations;
namespace GrandHotel.Models;
public class ServiceRequest { public int Id {get;set;} public int ReservationId {get;set;} public Reservation Reservation {get;set;}=null!; [StringLength(30)] public string Service {get;set;}=""; [StringLength(20)] public string Status {get;set;}="Pending"; public DateTime CreatedAt {get;set;}=DateTime.UtcNow; }
