using GrandHotel.Data;
using GrandHotel.Models;
using GrandHotel.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
namespace GrandHotel.Controllers;
[EnableRateLimiting("auth")]
public class AccountController(UserManager<IdentityUser> users, SignInManager<IdentityUser> signIn, HotelDb db):Controller {
    public IActionResult Login(string? returnUrl)=>View(new LoginForm{ReturnUrl=returnUrl});
    [HttpPost] public async Task<IActionResult> Login(LoginForm f){
        if(!ModelState.IsValid) return View(f);
        var result=await signIn.PasswordSignInAsync(f.Email,f.Password,false,true);
        if(!result.Succeeded){ModelState.AddModelError("", "Email немесе құпиясөз қате, не аккаунт уақытша бұғатталған."); return View(f);}
        var u=await users.FindByEmailAsync(f.Email);
        if(u!=null && await users.IsInRoleAsync(u,"Admin")) return RedirectToAction("Index","Dashboard",new{area="Admin"});
        if(Url.IsLocalUrl(f.ReturnUrl)) return LocalRedirect(f.ReturnUrl!);
        return RedirectToAction("Index","Home");
    }
    public IActionResult Register(string? returnUrl)=>View(new RegisterForm{ReturnUrl=returnUrl});
    [HttpPost] public async Task<IActionResult> Register(RegisterForm f){
        if(!ModelState.IsValid) return View(f);
        await using var tx=await db.Database.BeginTransactionAsync();
        var u=new IdentityUser{UserName=f.Email,Email=f.Email};
        var result=await users.CreateAsync(u,f.Password);
        if(!result.Succeeded){foreach(var e in result.Errors) ModelState.AddModelError("",e.Description);return View(f);}
        result=await users.AddToRoleAsync(u,"Client");
        if(!result.Succeeded){foreach(var e in result.Errors) ModelState.AddModelError("",e.Description);return View(f);}
        db.Guests.Add(new Guest{UserId=u.Id,FullName=f.FullName,Phone=f.Phone});await db.SaveChangesAsync();await tx.CommitAsync();
        await signIn.SignInAsync(u,false);ViewBag.ContinueUrl=Url.IsLocalUrl(f.ReturnUrl)?f.ReturnUrl:Url.Action("Index","Home");return View("RecoveryCode",(await users.GenerateNewTwoFactorRecoveryCodesAsync(u,1))?.SingleOrDefault()??"");
    }
    [Authorize,HttpPost] public async Task<IActionResult> Logout(){await signIn.SignOutAsync();return RedirectToAction("Index","Home");}
    [HttpGet] public IActionResult Forgot()=>View();
    [HttpPost] public async Task<IActionResult> Forgot(string email,string code,string password){
        if(string.IsNullOrWhiteSpace(email)||string.IsNullOrWhiteSpace(code)||string.IsNullOrWhiteSpace(password)||password.Length<10||password.Length>128){ModelState.AddModelError("","Деректерді тексеріңіз.");return View();}
        var u=await users.FindByEmailAsync(email); if(u==null){ModelState.AddModelError("","Пошта немесе код қате.");return View();}
        // Validate password policy before consuming the one-use recovery code.
        foreach(var validator in users.PasswordValidators){var validation=await validator.ValidateAsync(users,u,password);if(!validation.Succeeded){foreach(var error in validation.Errors)ModelState.AddModelError("",error.Description);return View();}}
        var redeemed=await users.RedeemTwoFactorRecoveryCodeAsync(u,code.Trim());if(!redeemed.Succeeded){ModelState.AddModelError("","Пошта немесе код қате.");return View();}
        var token=await users.GeneratePasswordResetTokenAsync(u);var reset=await users.ResetPasswordAsync(u,token,password);if(!reset.Succeeded){foreach(var error in reset.Errors)ModelState.AddModelError("",error.Description);return View();}
        await signIn.SignOutAsync();return View("RecoveryCode",(await users.GenerateNewTwoFactorRecoveryCodesAsync(u,1))?.SingleOrDefault()??"");
    }
    [Authorize,HttpPost] public async Task<IActionResult> Recovery(){var u=await users.GetUserAsync(User);if(u==null)return Challenge();return View("RecoveryCode",(await users.GenerateNewTwoFactorRecoveryCodesAsync(u,1))?.SingleOrDefault()??"");}
    public IActionResult Denied()=>View();
}
