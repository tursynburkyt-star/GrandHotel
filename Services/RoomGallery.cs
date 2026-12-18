using GrandHotel.Models;
namespace GrandHotel.Services;
public static class RoomGallery {
 public static string WebRoot {get;set;} = Path.Combine(Directory.GetCurrentDirectory(),"wwwroot");
 private static readonly Dictionary<string,string> Stock = new(){
   ["classic-1.jpg"]="https://images.pexels.com/photos/237371/pexels-photo-237371.jpeg?auto=compress&cs=tinysrgb&w=1400",
   ["classic-2.jpg"]="https://images.pexels.com/photos/13871308/pexels-photo-13871308.jpeg?auto=compress&cs=tinysrgb&w=1400",
   ["classic-3.jpg"]="https://images.pexels.com/photos/22742261/pexels-photo-22742261.jpeg?auto=compress&cs=tinysrgb&w=1400",
   ["classic-4.jpg"]="https://images.pexels.com/photos/4887696/pexels-photo-4887696.jpeg?auto=compress&cs=tinysrgb&w=1400",
   ["classic-5.jpg"]="https://images.pexels.com/photos/6920614/pexels-photo-6920614.jpeg?auto=compress&cs=tinysrgb&w=1400",
   ["superior-1.jpg"]="https://images.pexels.com/photos/36767624/pexels-photo-36767624.jpeg?auto=compress&cs=tinysrgb&w=1400",
   ["superior-2.jpg"]="https://images.pexels.com/photos/6186822/pexels-photo-6186822.jpeg?auto=compress&cs=tinysrgb&w=1400",
   ["superior-3.jpg"]="https://images.pexels.com/photos/16436913/pexels-photo-16436913.jpeg?auto=compress&cs=tinysrgb&w=1400",
   ["superior-4.jpg"]="https://images.pexels.com/photos/40411933/pexels-photo-40411933.jpeg?auto=compress&cs=tinysrgb&w=1400",
   ["superior-5.jpg"]="https://images.pexels.com/photos/11701114/pexels-photo-11701114.jpeg?auto=compress&cs=tinysrgb&w=1400",
   ["deluxe-1.jpg"]="https://images.pexels.com/photos/8082564/pexels-photo-8082564.jpeg?auto=compress&cs=tinysrgb&w=1400",
   ["deluxe-2.jpg"]="https://images.pexels.com/photos/14036241/pexels-photo-14036241.jpeg?auto=compress&cs=tinysrgb&w=1400",
   ["deluxe-3.jpg"]="https://images.pexels.com/photos/6394710/pexels-photo-6394710.jpeg?auto=compress&cs=tinysrgb&w=1400",
   ["deluxe-4.jpg"]="https://images.pexels.com/photos/40411934/pexels-photo-40411934.jpeg?auto=compress&cs=tinysrgb&w=1400",
   ["deluxe-5.jpg"]="https://images.pexels.com/photos/5461604/pexels-photo-5461604.jpeg?auto=compress&cs=tinysrgb&w=1400",
   ["family-1.jpg"]="https://images.pexels.com/photos/17948132/pexels-photo-17948132.jpeg?auto=compress&cs=tinysrgb&w=1400",
   ["family-2.jpg"]="https://images.pexels.com/photos/20666872/pexels-photo-20666872.jpeg?auto=compress&cs=tinysrgb&w=1400",
   ["family-3.jpg"]="https://images.pexels.com/photos/20200290/pexels-photo-20200290.jpeg?auto=compress&cs=tinysrgb&w=1400",
   ["family-4.jpg"]="https://images.pexels.com/photos/18470966/pexels-photo-18470966.jpeg?auto=compress&cs=tinysrgb&w=1400",
   ["family-5.jpg"]="https://images.pexels.com/photos/7061067/pexels-photo-7061067.jpeg?auto=compress&cs=tinysrgb&w=1400",
   ["executive-1.jpg"]="https://images.pexels.com/photos/5860693/pexels-photo-5860693.jpeg?auto=compress&cs=tinysrgb&w=1400",
   ["executive-2.jpg"]="https://images.pexels.com/photos/40756965/pexels-photo-40756965.jpeg?auto=compress&cs=tinysrgb&w=1400",
   ["executive-3.jpg"]="https://images.pexels.com/photos/34645062/pexels-photo-34645062.jpeg?auto=compress&cs=tinysrgb&w=1400",
   ["executive-4.jpg"]="https://images.pexels.com/photos/32159860/pexels-photo-32159860.jpeg?auto=compress&cs=tinysrgb&w=1400",
   ["executive-5.jpg"]="https://images.pexels.com/photos/9696595/pexels-photo-9696595.jpeg?auto=compress&cs=tinysrgb&w=1400",
   ["presidential-1.jpg"]="https://images.pexels.com/photos/34672504/pexels-photo-34672504.jpeg?auto=compress&cs=tinysrgb&w=1400",
   ["presidential-2.jpg"]="https://images.pexels.com/photos/40624582/pexels-photo-40624582.jpeg?auto=compress&cs=tinysrgb&w=1400",
   ["presidential-3.jpg"]="https://images.pexels.com/photos/6186829/pexels-photo-6186829.jpeg?auto=compress&cs=tinysrgb&w=1400",
   ["presidential-4.jpg"]="https://images.pexels.com/photos/40495481/pexels-photo-40495481.jpeg?auto=compress&cs=tinysrgb&w=1400",
   ["presidential-5.jpg"]="https://images.pexels.com/photos/8135405/pexels-photo-8135405.jpeg?auto=compress&cs=tinysrgb&w=1400",
   ["hotel-1.jpg"]="https://images.pexels.com/photos/26729545/pexels-photo-26729545.jpeg?auto=compress&cs=tinysrgb&w=1400",
   ["hotel-2.jpg"]="https://images.pexels.com/photos/40756975/pexels-photo-40756975.jpeg?auto=compress&cs=tinysrgb&w=1400",
 };
 public static string Photo(string file)=>File.Exists(Path.Combine(WebRoot,"images",file))?"/images/"+file:Stock.GetValueOrDefault(file,"/images/placeholder.svg");
 private static string Key(RoomType t)=>t.Name switch {"Classic"=>"classic","Superior"=>"superior","Deluxe"=>"deluxe","Family"=>"family","Executive Suite"=>"executive","Presidential Suite"=>"presidential",_=>"classic"};
 public static string Main(RoomType t)=>Images(t).First();
 public static string Main(Room room)=>Images(room).First();
 public static IEnumerable<string> Images(Room room) {
   var photos=Images(room.RoomType).ToList();
   var custom=Enumerable.Range(1,5).Select(i=>$"room-{room.Id}-{i}.jpg").Where(f=>File.Exists(Path.Combine(WebRoot,"images",f))).Select(f=>"/images/"+f+"?v="+File.GetLastWriteTimeUtc(Path.Combine(WebRoot,"images",f)).Ticks).ToList();
   if(custom.Count>0)return custom.Concat(photos).Take(5);
   // Distinct bedroom cover for the three sample rooms in a category; gallery remains illustrative.
   var beds=photos.Take(3).ToList();
   if(beds.Count<=1)return photos;
   int offset=int.TryParse(room.Number,out var number)?Math.Abs(number%10-1)%beds.Count:0;
   return beds.Skip(offset).Concat(beds.Take(offset)).Concat(photos.Except(beds));
 }
 public static IEnumerable<string> Images(RoomType t) {
   var key=Key(t);
   for(int i=1;i<=5;i++){var file=$"{key}-{i}.jpg";yield return Photo(file);}
 }
}
