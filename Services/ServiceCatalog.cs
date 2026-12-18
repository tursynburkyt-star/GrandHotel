namespace GrandHotel.Services;
public static class ServiceCatalog {
    public record Entry(string Key,string Name,string Description,string Icon);
    public static readonly Entry[] All = [
        new("Spa","SPA және демалыс","SPA сеансының уақытын әкімшімен келісу.","✧"),
        new("Restaurant","Мейрамхана","Тамақтану немесе үстелге тапсырыс беру сұранысы.","♨"),
        new("Airport transfer","Трансфер","Әуежайдан қарсы алу немесе жеткізуді келісу.","↔"),
        new("Room cleaning","Бөлмені тазалау","Тұрып жатқан бөлмені қосымша тазалауға сұраныс.","✦"),
        new("Laundry","Кір жуу","Киімді жуу және үтіктеуге сұраныс.","♧"),
        new("Fitness","Фитнес","Фитнес залына бару уақытын келісу.","◇")
    ];
    public static string Label(string key)=>All.FirstOrDefault(x=>x.Key==key)?.Name??key;
    public static string Status(string key)=>key switch {"Pending"=>"Күтуде","InProgress"=>"Орындалуда","Done"=>"Орындалды","Cancelled"=>"Бас тартылды",_=>key};
    public static bool CanRequest(string key,GrandHotel.Models.ReservationStatus status)=>All.Any(x=>x.Key==key) && (key=="Room cleaning"?status==GrandHotel.Models.ReservationStatus.CheckedIn:status is GrandHotel.Models.ReservationStatus.Confirmed or GrandHotel.Models.ReservationStatus.CheckedIn);
}
