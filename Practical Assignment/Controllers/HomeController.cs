using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Practical_Assignment.Data;
using Practical_Assignment.Models;
using Practical_Assignment.Services;

namespace Practical_Assignment.Controllers
{
    public class HomeController : Controller
  {
     private readonly ApplicationDbContext _context;
        private readonly EncryptionService _encryptionService;

        public HomeController(ApplicationDbContext context, EncryptionService encryptionService)
 {
       _context = context;
            _encryptionService = encryptionService;
        }

  public async Task<IActionResult> Index()
        {
  var memberId = HttpContext.Session.GetInt32("MemberId");
     if (memberId == null)
   return RedirectToAction("Login", "Account");

   // Check session validity (detect multiple logins)
     var sessionId = HttpContext.Session.GetString("SessionId");
            var member = await _context.Members.FindAsync(memberId.Value);

            if (member == null || member.SessionId != sessionId)
  {
  HttpContext.Session.Clear();
  TempData["Error"] = "Your session has been invalidated. You may have logged in from another device.";
    return RedirectToAction("Login", "Account");
            }

     // Check if forced password change
      if (HttpContext.Session.GetInt32("ForcePasswordChange") == 1)
     {
  TempData["Warning"] = "Your password has expired. Please change it now.";
     return RedirectToAction("ChangePassword", "Account");
     }

            // Decrypt credit card for display
      ViewBag.DecryptedCreditCard = _encryptionService.Decrypt(member.CreditCardNo);
    ViewBag.Member = member;

            return View(member);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
  public IActionResult Error()
        {
     return View();
  }
    }
}
