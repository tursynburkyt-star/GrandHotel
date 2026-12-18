using GrandHotel.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
namespace GrandHotel.Services;
public static class ReceiptPdf {
 public static byte[] Make(Reservation r,Payment pay) => Document.Create(d=>d.Page(p=>{
 p.Size(PageSizes.A5);p.Margin(28);p.DefaultTextStyle(t=>t.FontSize(11));
 p.Header().Background("#0B162B").Padding(20).Column(c=>{c.Item().Text("GRAND HOTEL").FontSize(24).Bold().FontColor("#C9A45C");c.Item().Text("ALMATY · KAZAKHSTAN").FontColor(Colors.White);});
 p.Content().PaddingVertical(20).Column(c=>{c.Spacing(12);c.Item().Text(pay.Status=="DemoPaid"?"DEMO PAYMENT RECEIPT":"PAYMENT RECORD").Bold().FontSize(18);c.Item().Text($"Receipt #{pay.Id} | Booking #{r.Id}");c.Item().Text($"Room {r.Room.Number} · {r.Room.RoomType.Name}");c.Item().Text($"Check-in: {r.CheckIn:dd.MM.yyyy} | Check-out: {r.CheckOut:dd.MM.yyyy}");c.Item().Text($"Nights: {(r.CheckOut-r.CheckIn).Days} | Guests: {r.GuestCount}");c.Item().Text($"Recorded: {pay.PaidAt:dd.MM.yyyy HH:mm} UTC");c.Item().Text($"Method: {pay.Method}");c.Item().Background("#F3F4F6").Padding(16).Text($"TOTAL: {pay.Amount:N0} KZT").Bold().FontSize(19);c.Item().Text(pay.Status=="DemoPaid"?"Simulation only. No money was transferred.":"Payment recorded by hotel administrator.");c.Item().Text("Educational project. Not a fiscal receipt.").FontColor(Colors.Grey.Darken1);});
 p.Footer().AlignCenter().Text("Grand Hotel · Almaty");
 })).GeneratePdf();
}
