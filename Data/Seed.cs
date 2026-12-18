using GrandHotel.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using GrandHotel.Services;
namespace GrandHotel.Data;
public static class Seed {
    public static async Task Run(IServiceProvider services, string dataDirectory) {
        using var scope = services.CreateScope(); var db=scope.ServiceProvider.GetRequiredService<HotelDb>();
        await db.Database.EnsureCreatedAsync();
        // Existing local SQLite databases are upgraded additively; PostgreSQL uses the EF model.
        // For future production schema changes prefer migrations, after a tested database backup.
        if (db.Database.IsSqlite()) {
        if(await db.Database.SqlQueryRaw<int>("SELECT count(*) AS Value FROM pragma_table_info('Rooms') WHERE name='CleaningStatus'").SingleAsync()==0)
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE Rooms ADD COLUMN CleaningStatus TEXT NOT NULL DEFAULT 'Clean'");
        if(await db.Database.SqlQueryRaw<int>("SELECT count(*) AS Value FROM pragma_table_info('Reservations') WHERE name='Archived'").SingleAsync()==0)
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE Reservations ADD COLUMN Archived INTEGER NOT NULL DEFAULT 0");
        await db.Database.ExecuteSqlRawAsync("CREATE TABLE IF NOT EXISTS ServiceRequests (Id INTEGER PRIMARY KEY AUTOINCREMENT, ReservationId INTEGER NOT NULL REFERENCES Reservations(Id) ON DELETE CASCADE, Service TEXT NOT NULL, Status TEXT NOT NULL, CreatedAt TEXT NOT NULL)");
        await db.Database.ExecuteSqlRawAsync("CREATE TABLE IF NOT EXISTS PaymentReceipts (ReservationId INTEGER PRIMARY KEY REFERENCES Reservations(Id) ON DELETE CASCADE, Content BLOB NOT NULL, Mime TEXT NOT NULL, UploadedAt TEXT NOT NULL)");
        await db.Database.ExecuteSqlRawAsync("CREATE TABLE IF NOT EXISTS RoomPhotos (Id INTEGER PRIMARY KEY AUTOINCREMENT, RoomId INTEGER NOT NULL REFERENCES Rooms(Id) ON DELETE CASCADE, Slot INTEGER NOT NULL, Content BLOB NOT NULL, Mime TEXT NOT NULL, UploadedAt TEXT NOT NULL)");
        await db.Database.ExecuteSqlRawAsync("CREATE UNIQUE INDEX IF NOT EXISTS IX_RoomPhotos_RoomId_Slot ON RoomPhotos (RoomId, Slot)");
        await db.Database.ExecuteSqlRawAsync("CREATE TABLE IF NOT EXISTS ActivityEvents (Id INTEGER PRIMARY KEY AUTOINCREMENT, Date TEXT NOT NULL, Actor TEXT NOT NULL, Action TEXT NOT NULL, Status INTEGER NOT NULL, Error TEXT NULL)");
        await db.Database.ExecuteSqlRawAsync("CREATE INDEX IF NOT EXISTS IX_ActivityEvents_Date ON ActivityEvents (Date)");
        await db.Database.ExecuteSqlRawAsync("CREATE TABLE IF NOT EXISTS UserNotifications (Id INTEGER PRIMARY KEY AUTOINCREMENT, UserId TEXT NOT NULL, Title TEXT NOT NULL, Message TEXT NOT NULL, CreatedAt TEXT NOT NULL, IsRead INTEGER NOT NULL DEFAULT 0)");
        await db.Database.ExecuteSqlRawAsync("CREATE INDEX IF NOT EXISTS IX_UserNotifications_UserId_CreatedAt ON UserNotifications (UserId, CreatedAt)");
        if (await db.Database.SqlQueryRaw<int>("SELECT count(*) AS Value FROM pragma_table_info('Reservations') WHERE name='CheckInAt'").SingleAsync()==0)
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE Reservations ADD COLUMN CheckInAt TEXT NULL");
        if (await db.Database.SqlQueryRaw<int>("SELECT count(*) AS Value FROM pragma_table_info('Reservations') WHERE name='CheckOutAt'").SingleAsync()==0)
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE Reservations ADD COLUMN CheckOutAt TEXT NULL");
        }
        var roles=scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var users=scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        foreach (var role in new[]{"Admin","Client"}) if (!await roles.RoleExistsAsync(role)) Check(await roles.CreateAsync(new IdentityRole(role)));
        var email=Environment.GetEnvironmentVariable("GRANDHOTEL_ADMIN_EMAIL")??"admin@grandhotel.kz";
        var admin=await users.FindByEmailAsync(email);
        if (admin is null) {
            var configuredPassword=Environment.GetEnvironmentVariable("GRANDHOTEL_ADMIN_PASSWORD");
            if (Environment.GetEnvironmentVariable("PORT")!=null && string.IsNullOrWhiteSpace(configuredPassword))
                throw new InvalidOperationException("Set GRANDHOTEL_ADMIN_PASSWORD in the hosting secret environment variables before the first deployment.");
            var password=configuredPassword??("Gh!"+Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(16))+"a9");
            var loginFile=Path.Combine(dataDirectory,"admin-login.txt");
            if (configuredPassword is null)
                await File.WriteAllTextAsync(loginFile,$"Email: {email}\nInitial password: {password}\nKeep this file private.\n");
            admin=new IdentityUser{UserName=email,Email=email,EmailConfirmed=true}; Check(await users.CreateAsync(admin,password));
        }
        // On hosted deployments the env secret is the authoritative admin password;
        // rotating it in Render and redeploying recovers an inaccessible admin account.
        var adminSecret=Environment.GetEnvironmentVariable("GRANDHOTEL_ADMIN_PASSWORD");
        if(Environment.GetEnvironmentVariable("PORT")!=null && !string.IsNullOrWhiteSpace(adminSecret)
           && !await users.CheckPasswordAsync(admin,adminSecret)) {
            var resetToken=await users.GeneratePasswordResetTokenAsync(admin);
            Check(await users.ResetPasswordAsync(admin,resetToken,adminSecret));
        }
        if(Environment.GetEnvironmentVariable("PORT")==null && await users.CountRecoveryCodesAsync(admin)==0 && !File.Exists(Path.Combine(dataDirectory,"admin-recovery-initialized"))) {
            var codes=await users.GenerateNewTwoFactorRecoveryCodesAsync(admin,1);
            if(codes!=null) { await File.AppendAllTextAsync(Path.Combine(dataDirectory,"admin-login.txt"),$"\nRecovery code: {codes.Single()}\nKeep this code private.\n"); await File.WriteAllTextAsync(Path.Combine(dataDirectory,"admin-recovery-initialized"),"1"); }
        }
        if (!await users.IsInRoleAsync(admin,"Admin")) Check(await users.AddToRoleAsync(admin,"Admin"));
        if (!await db.RoomTypes.AnyAsync()) {
            const string u="https://images.unsplash.com/"; const string q="?auto=format&fit=crop&w=1200&q=85";
            var types=new RoomType[]{
                new(){Name="Classic",Description="Жылы түстер, жайлы төсек және тыныш демалыс.",Capacity=2,PricePerNight=29000,Size=24,ImageUrl=u+"photo-1611892440504-42a792e24d32"+q},
                new(){Name="Superior",Description="Кең әрі жарық бөлме, қала көрінісі.",Capacity=2,PricePerNight=39000,Size=32,ImageUrl=u+"photo-1590490360182-c33d57733427"+q},
                new(){Name="Deluxe",Description="Премиум интерьер мен ерекше жайлылық.",Capacity=2,PricePerNight=52000,Size=40,ImageUrl=u+"photo-1566665797739-1674de7a421a"+q},
                new(){Name="Family",Description="Отбасылық демалысқа арналған кең бөлме.",Capacity=4,PricePerNight=65000,Size=48,ImageUrl=u+"photo-1566073771259-6a8506099945"+q},
                new(){Name="Executive Suite",Description="Жеке демалыс аймағы және талғампаз интерьер.",Capacity=3,PricePerNight=89000,Size=65,ImageUrl=u+"photo-1582719478250-5e3437b45fc6"+q},
                new(){Name="Presidential Suite",Description="Қонақүйдің ең кең, ерекше люкс бөлмесі.",Capacity=4,PricePerNight=145000,Size=110,ImageUrl=u+"photo-1618773928121-c32242e63f39"+q}
            };
            db.RoomTypes.AddRange(types);
            for(int i=0;i<types.Length;i++) for(int j=1;j<=3;j++) db.Rooms.Add(new Room{RoomType=types[i],Number=$"{i+1}0{j}",Floor=i+1});
            await db.SaveChangesAsync();
        }
    }
    public static void Check(IdentityResult result) { if(!result.Succeeded) throw new InvalidOperationException(string.Join("; ",result.Errors.Select(e=>e.Description))); }
}
