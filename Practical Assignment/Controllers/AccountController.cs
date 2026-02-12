using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Web;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Practical_Assignment.Data;
using Practical_Assignment.Models;
using Practical_Assignment.Services;
using Practical_Assignment.ViewModels;

namespace Practical_Assignment.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;
  private readonly EncryptionService _encryptionService;
   private readonly RecaptchaService _recaptchaService;
        private readonly AuditLogService _auditLogService;
 private readonly EmailService _emailService;
        private readonly IWebHostEnvironment _env;
   private readonly IConfiguration _configuration;

        private const int MaxLoginAttempts = 3;
   private const int LockoutMinutes = 1; // Auto recovery after 1 min

        public AccountController(
    ApplicationDbContext context,
        EncryptionService encryptionService,
 RecaptchaService recaptchaService,
       AuditLogService auditLogService,
  EmailService emailService,
      IWebHostEnvironment env,
        IConfiguration configuration)
 {
     _context = context;
            _encryptionService = encryptionService;
            _recaptchaService = recaptchaService;
    _auditLogService = auditLogService;
            _emailService = emailService;
            _env = env;
            _configuration = configuration;
        }

   // ==================== REGISTRATION ====================
        [HttpGet]
  public IActionResult Register()
        {
            ViewBag.RecaptchaSiteKey = _configuration["Recaptcha:SiteKey"];
    return View();
        }

     [HttpPost]
        [ValidateAntiForgeryToken]
     public async Task<IActionResult> Register(RegisterViewModel model)
  {
    ViewBag.RecaptchaSiteKey = _configuration["Recaptcha:SiteKey"];

   if (!ModelState.IsValid)
        return View(model);

          // reCAPTCHA v3 verification
      var secretKey = _configuration["Recaptcha:SecretKey"];
            if (!string.IsNullOrEmpty(secretKey) && !secretKey.StartsWith("YOUR_") && !secretKey.StartsWith("PASTE_"))
    {
  var recaptchaValid = await _recaptchaService.VerifyTokenAsync(model.RecaptchaToken ?? "");
     if (!recaptchaValid)
    {
     ModelState.AddModelError("", "reCAPTCHA verification failed. Please try again.");
    return View(model);
   }
   }

     // Check duplicate email
     var existingMember = await _context.Members.FirstOrDefaultAsync(m => m.Email == model.Email);
      if (existingMember != null)
            {
                ModelState.AddModelError("Email", "This email address is already registered.");
   return View(model);
   }

 // Validate photo - JPG only
            if (model.Photo == null || model.Photo.Length == 0)
   {
         ModelState.AddModelError("Photo", "Photo is required.");
     return View(model);
      }

        var extension = Path.GetExtension(model.Photo.FileName).ToLowerInvariant();
  if (extension != ".jpg" && extension != ".jpeg")
       {
        ModelState.AddModelError("Photo", "Only .JPG files are allowed.");
     return View(model);
       }

            // Validate content type
 if (model.Photo.ContentType != "image/jpeg")
  {
       ModelState.AddModelError("Photo", "Only JPEG images are allowed.");
    return View(model);
            }

  // Save photo
            var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads", "photos");
   Directory.CreateDirectory(uploadsFolder);
            var uniqueFileName = Guid.NewGuid().ToString() + ".jpg";
    var filePath = Path.Combine(uploadsFolder, uniqueFileName);

   using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
      await model.Photo.CopyToAsync(fileStream);
            }

            // Hash password
    var passwordHash = HashPassword(model.Password);

  // Encode About Me to prevent XSS
            var sanitizedAboutMe = HttpUtility.HtmlEncode(model.AboutMe ?? "");

       // Create member
      var member = new Member
            {
                FullName = HttpUtility.HtmlEncode(model.FullName),
     CreditCardNo = _encryptionService.Encrypt(model.CreditCardNo),
     Gender = HttpUtility.HtmlEncode(model.Gender),
     MobileNo = HttpUtility.HtmlEncode(model.MobileNo),
     DeliveryAddress = HttpUtility.HtmlEncode(model.DeliveryAddress),
        Email = model.Email.ToLower().Trim(),
     PasswordHash = passwordHash,
    PhotoPath = "/uploads/photos/" + uniqueFileName,
          AboutMe = sanitizedAboutMe,
             CreatedAt = DateTime.UtcNow,
  PasswordLastChanged = DateTime.UtcNow,
         PasswordHistory = JsonSerializer.Serialize(new List<string> { passwordHash })
 };

   _context.Members.Add(member);
            await _context.SaveChangesAsync();

    await _auditLogService.LogAsync(member.Id, "Registration", "Account created", GetClientIp());

   TempData["Success"] = "Registration successful! Please login.";
  return RedirectToAction("Login");
        }

        // ==================== LOGIN ====================
 [HttpGet]
        public IActionResult Login()
        {
        // If already logged in, redirect to home
     if (HttpContext.Session.GetInt32("MemberId") != null)
  return RedirectToAction("Index", "Home");

 ViewBag.RecaptchaSiteKey = _configuration["Recaptcha:SiteKey"];
     return View();
        }

        [HttpPost]
  [ValidateAntiForgeryToken]
   public async Task<IActionResult> Login(LoginViewModel model)
  {
     ViewBag.RecaptchaSiteKey = _configuration["Recaptcha:SiteKey"];

   if (!ModelState.IsValid)
       return View(model);

     // reCAPTCHA v3 verification
       var secretKey = _configuration["Recaptcha:SecretKey"];
if (!string.IsNullOrEmpty(secretKey) && !secretKey.StartsWith("YOUR_") && !secretKey.StartsWith("PASTE_"))
 {
      var recaptchaValid = await _recaptchaService.VerifyTokenAsync(model.RecaptchaToken ?? "");
  if (!recaptchaValid)
      {
  ModelState.AddModelError("", "reCAPTCHA verification failed. Please try again.");
  return View(model);
   }
    }

var member = await _context.Members.FirstOrDefaultAsync(m => m.Email == model.Email.ToLower().Trim());

            if (member == null)
            {
     ModelState.AddModelError("", "Invalid email or password.");
    return View(model);
  }

            // Check lockout with auto-recovery
            if (member.LockoutEnd.HasValue)
            {
        if (member.LockoutEnd.Value > DateTime.UtcNow)
              {
   var remaining = (member.LockoutEnd.Value - DateTime.UtcNow).Minutes + 1;
          ModelState.AddModelError("", $"Account is locked. Try again in {remaining} minute(s).");
 await _auditLogService.LogAsync(member.Id, "Login Attempt - Locked Out", "Account locked", GetClientIp());
           return View(model);
            }
       else
      {
      // Auto-recovery: lockout expired
        member.FailedLoginAttempts = 0;
    member.LockoutEnd = null;
    await _context.SaveChangesAsync();
          }
     }

            // Verify password
    if (!VerifyPassword(model.Password, member.PasswordHash))
       {
       member.FailedLoginAttempts++;

     if (member.FailedLoginAttempts >= MaxLoginAttempts)
         {
      member.LockoutEnd = DateTime.UtcNow.AddMinutes(LockoutMinutes);
   await _context.SaveChangesAsync();
         await _auditLogService.LogAsync(member.Id, "Account Locked", $"Locked after {MaxLoginAttempts} failed attempts. Auto-unlock at {member.LockoutEnd.Value:u}", GetClientIp());
         ModelState.AddModelError("", $"Account locked due to {MaxLoginAttempts} failed attempts. Try again in {LockoutMinutes} minutes.");
 return View(model);
                }

  await _context.SaveChangesAsync();
      await _auditLogService.LogAsync(member.Id, "Failed Login", $"Attempt {member.FailedLoginAttempts}/{MaxLoginAttempts}", GetClientIp());
     ModelState.AddModelError("", $"Invalid email or password. {MaxLoginAttempts - member.FailedLoginAttempts} attempt(s) remaining.");
            return View(model);
            }

     // Check if password has expired (max password age)
            var passwordAge = DateTime.UtcNow - member.PasswordLastChanged;
     if (passwordAge.TotalMinutes > member.MaxPasswordAgeMinutes)
     {
                TempData["Warning"] = "Your password has expired. Please change it.";
       // Still allow login but force password change
             HttpContext.Session.SetInt32("ForcePasswordChange", 1);
    }

            // Reset failed attempts
        member.FailedLoginAttempts = 0;
   member.LockoutEnd = null;

     // Check for 2FA
         if (member.TwoFactorEnabled && !string.IsNullOrEmpty(member.TwoFactorSecret))
 {
      // Store temp data for 2FA verification
      HttpContext.Session.SetString("2FA_MemberId", member.Id.ToString());
                await _context.SaveChangesAsync();
                await _auditLogService.LogAsync(member.Id, "2FA Required", "Redirecting to 2FA verification", GetClientIp());
  return RedirectToAction("Verify2FA");
   }

      // Create session - detect multiple logins
   await CreateSessionAsync(member);
      await _context.SaveChangesAsync();
       await _auditLogService.LogAsync(member.Id, "Login", "Successful login", GetClientIp());

 return RedirectToAction("Index", "Home");
   }

        // ==================== 2FA ====================
        [HttpGet]
      public IActionResult Verify2FA()
 {
            var memberIdStr = HttpContext.Session.GetString("2FA_MemberId");
   if (string.IsNullOrEmpty(memberIdStr))
      return RedirectToAction("Login");

            return View(new Verify2FAViewModel());
        }

   [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Verify2FA(Verify2FAViewModel model)
        {
    var memberIdStr = HttpContext.Session.GetString("2FA_MemberId");
    if (string.IsNullOrEmpty(memberIdStr))
                return RedirectToAction("Login");

            if (!ModelState.IsValid)
                return View(model);

   var memberId = int.Parse(memberIdStr);
    var member = await _context.Members.FindAsync(memberId);
            if (member == null)
      return RedirectToAction("Login");

            // Validate TOTP code
            if (!ValidateTOTP(member.TwoFactorSecret!, model.Code))
      {
        ModelState.AddModelError("", "Invalid verification code.");
                await _auditLogService.LogAsync(member.Id, "2FA Failed", "Invalid code entered", GetClientIp());
            return View(model);
       }

            HttpContext.Session.Remove("2FA_MemberId");
await CreateSessionAsync(member);
    await _context.SaveChangesAsync();
            await _auditLogService.LogAsync(member.Id, "2FA Verified", "Successful 2FA verification", GetClientIp());

      return RedirectToAction("Index", "Home");
   }

// ==================== LOGOUT ====================
        [HttpPost]
        [ValidateAntiForgeryToken]
  public async Task<IActionResult> Logout()
        {
            var memberId = HttpContext.Session.GetInt32("MemberId");
            if (memberId.HasValue)
            {
       var member = await _context.Members.FindAsync(memberId.Value);
      if (member != null)
                {
                 member.SessionId = null;
         await _context.SaveChangesAsync();
         await _auditLogService.LogAsync(member.Id, "Logout", "User logged out", GetClientIp());
                }
      }

      HttpContext.Session.Clear();
    return RedirectToAction("Login");
        }

        // ==================== CHANGE PASSWORD ====================
   [HttpGet]
 public IActionResult ChangePassword()
        {
   if (HttpContext.Session.GetInt32("MemberId") == null)
      return RedirectToAction("Login");

            return View();
        }

     [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
 var memberId = HttpContext.Session.GetInt32("MemberId");
     if (memberId == null)
        return RedirectToAction("Login");

          if (!ModelState.IsValid)
       return View(model);

   var member = await _context.Members.FindAsync(memberId.Value);
    if (member == null)
         return RedirectToAction("Login");

            // Verify current password
      if (!VerifyPassword(model.CurrentPassword, member.PasswordHash))
         {
       ModelState.AddModelError("CurrentPassword", "Current password is incorrect.");
    return View(model);
}

            // Check minimum password age
    var timeSinceChange = DateTime.UtcNow - member.PasswordLastChanged;
      if (timeSinceChange.TotalMinutes < member.MinPasswordAgeMinutes)
  {
  var minsLeft = member.MinPasswordAgeMinutes - (int)timeSinceChange.TotalMinutes;
         ModelState.AddModelError("", $"You cannot change your password yet. Please wait {minsLeft} more minute(s).");
       return View(model);
   }

        // Check password history (max 2)
      var newHash = HashPassword(model.NewPassword);
     var history = JsonSerializer.Deserialize<List<string>>(member.PasswordHistory ?? "[]") ?? new List<string>();

         foreach (var oldHash in history)
            {
       if (VerifyPassword(model.NewPassword, oldHash))
      {
      ModelState.AddModelError("NewPassword", "You cannot reuse your last 2 passwords.");
   return View(model);
         }
        }

   // Update password
    member.PasswordHash = newHash;
     member.PasswordLastChanged = DateTime.UtcNow;

            // Update history (keep max 2)
     history.Add(newHash);
        if (history.Count > 2)
                history.RemoveAt(0);
     member.PasswordHistory = JsonSerializer.Serialize(history);

      HttpContext.Session.Remove("ForcePasswordChange");
            await _context.SaveChangesAsync();
 await _auditLogService.LogAsync(member.Id, "Password Changed", "Password was changed successfully", GetClientIp());

            TempData["Success"] = "Password changed successfully.";
  return RedirectToAction("Index", "Home");
        }

     // ==================== FORGOT PASSWORD ====================
        [HttpGet]
public IActionResult ForgotPassword()
      {
   return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
    if (!ModelState.IsValid)
         return View(model);

 var member = await _context.Members.FirstOrDefaultAsync(m => m.Email == model.Email.ToLower().Trim());

     // Always show success to prevent email enumeration
   TempData["Success"] = "If the email exists, a password reset link has been sent to your email address.";

  if (member != null)
          {
                var token = GenerateSecureToken();
       var resetToken = new PasswordResetToken
       {
     MemberId = member.Id,
    Token = token,
 ExpiresAt = DateTime.UtcNow.AddHours(1),
 Used = false
      };

       _context.PasswordResetTokens.Add(resetToken);
     await _context.SaveChangesAsync();

       var resetUrl = Url.Action("ResetPassword", "Account", new { token, email = member.Email }, Request.Scheme)!;

            // Send the password reset email
            var emailSent = await _emailService.SendPasswordResetEmailAsync(member.Email, resetUrl);

    if (!emailSent)
            {
     // Fallback: show the link on page for demo/testing if email is not configured
 TempData["ResetLink"] = resetUrl;
   TempData["Success"] = "Email service is not configured. The reset link is shown below for demo purposes.";
            }

            // Always log the link to console as backup
            Console.WriteLine($"[PASSWORD RESET LINK] {resetUrl}");

  await _auditLogService.LogAsync(member.Id, "Password Reset Requested",
         emailSent ? "Reset link sent via email" : "Reset link generated (email not configured)",
GetClientIp());
  }

  return View(model);
        }

        [HttpGet]
    public IActionResult ResetPassword(string token, string email)
        {
     if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(email))
                return RedirectToAction("Login");

            var model = new ResetPasswordViewModel { Token = token, Email = email };
  return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
          return View(model);

            var member = await _context.Members.FirstOrDefaultAsync(m => m.Email == model.Email.ToLower().Trim());
            if (member == null)
    {
              TempData["Error"] = "Invalid request.";
 return RedirectToAction("Login");
            }

  var resetToken = await _context.PasswordResetTokens
     .FirstOrDefaultAsync(t => t.Token == model.Token && t.MemberId == member.Id && !t.Used && t.ExpiresAt > DateTime.UtcNow);

    if (resetToken == null)
            {
  TempData["Error"] = "Invalid or expired reset token.";
      return RedirectToAction("Login");
            }

       // Check password history
   var newHash = HashPassword(model.NewPassword);
        var history = JsonSerializer.Deserialize<List<string>>(member.PasswordHistory ?? "[]") ?? new List<string>();
    foreach (var oldHash in history)
   {
      if (VerifyPassword(model.NewPassword, oldHash))
    {
       ModelState.AddModelError("NewPassword", "You cannot reuse your last 2 passwords.");
     return View(model);
            }
  }

     // Update password
            member.PasswordHash = newHash;
            member.PasswordLastChanged = DateTime.UtcNow;
  member.FailedLoginAttempts = 0;
            member.LockoutEnd = null;

       history.Add(newHash);
            if (history.Count > 2)
         history.RemoveAt(0);
            member.PasswordHistory = JsonSerializer.Serialize(history);

 resetToken.Used = true;
          await _context.SaveChangesAsync();
        await _auditLogService.LogAsync(member.Id, "Password Reset", "Password was reset via reset link", GetClientIp());

            TempData["Success"] = "Password reset successful. Please login.";
return RedirectToAction("Login");
        }

        // ==================== ENABLE 2FA ====================
    [HttpGet]
        public IActionResult Enable2FA()
   {
    if (HttpContext.Session.GetInt32("MemberId") == null)
         return RedirectToAction("Login");

        var secret = GenerateBase32Secret();
ViewBag.Secret = secret;
      return View();
        }

[HttpPost]
        [ValidateAntiForgeryToken]
    public async Task<IActionResult> Enable2FA(string secret, string code)
{
            var memberId = HttpContext.Session.GetInt32("MemberId");
            if (memberId == null)
  return RedirectToAction("Login");

      if (!ValidateTOTP(secret, code))
            {
                ViewBag.Secret = secret;
      ModelState.AddModelError("", "Invalid verification code. Please try again.");
         return View();
            }

        var member = await _context.Members.FindAsync(memberId.Value);
       if (member == null)
       return RedirectToAction("Login");

            member.TwoFactorEnabled = true;
     member.TwoFactorSecret = secret;
            await _context.SaveChangesAsync();
            await _auditLogService.LogAsync(member.Id, "2FA Enabled", "Two-factor authentication enabled", GetClientIp());

  TempData["Success"] = "Two-Factor Authentication has been enabled.";
     return RedirectToAction("Index", "Home");
  }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Disable2FA()
     {
    var memberId = HttpContext.Session.GetInt32("MemberId");
          if (memberId == null)
     return RedirectToAction("Login");

     var member = await _context.Members.FindAsync(memberId.Value);
     if (member == null)
      return RedirectToAction("Login");

  member.TwoFactorEnabled = false;
      member.TwoFactorSecret = null;
       await _context.SaveChangesAsync();
await _auditLogService.LogAsync(member.Id, "2FA Disabled", "Two-factor authentication disabled", GetClientIp());

 TempData["Success"] = "Two-Factor Authentication has been disabled.";
            return RedirectToAction("Index", "Home");
        }

   // ==================== ACCESS DENIED ====================
        [HttpGet]
        public IActionResult AccessDenied()
        {
  return View();
    }

        // ==================== HELPERS ====================
    private async Task CreateSessionAsync(Member member)
        {
      var newSessionId = Guid.NewGuid().ToString();

 // Detect multiple logins
            if (!string.IsNullOrEmpty(member.SessionId))
       {
     await _auditLogService.LogAsync(member.Id, "Multiple Login Detected", "Previous session invalidated", GetClientIp());
      }

 member.SessionId = newSessionId;
HttpContext.Session.SetInt32("MemberId", member.Id);
 HttpContext.Session.SetString("SessionId", newSessionId);
            HttpContext.Session.SetString("Email", member.Email);
       HttpContext.Session.SetString("FullName", member.FullName);
        }

   private string GetClientIp()
   {
      return HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        }

  private static string HashPassword(string password)
    {
            // Using BCrypt-style approach with PBKDF2
          byte[] salt = RandomNumberGenerator.GetBytes(16);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100000, HashAlgorithmName.SHA256, 32);
       return Convert.ToBase64String(salt) + ":" + Convert.ToBase64String(hash);
        }

        private static bool VerifyPassword(string password, string storedHash)
   {
            var parts = storedHash.Split(':');
         if (parts.Length != 2) return false;

      byte[] salt = Convert.FromBase64String(parts[0]);
            byte[] expectedHash = Convert.FromBase64String(parts[1]);
    byte[] actualHash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100000, HashAlgorithmName.SHA256, 32);

       return CryptographicOperations.FixedTimeEquals(expectedHash, actualHash);
        }

private static string GenerateSecureToken()
        {
            var bytes = RandomNumberGenerator.GetBytes(32);
            return Convert.ToBase64String(bytes).Replace("+", "-").Replace("/", "_").TrimEnd('=');
        }

        // Simple TOTP implementation
     private static string GenerateBase32Secret()
        {
         var bytes = RandomNumberGenerator.GetBytes(20);
      return Base32Encode(bytes);
        }

        private static bool ValidateTOTP(string secret, string code)
        {
      var secretBytes = Base32Decode(secret);
          var timeStep = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30;

 // Check current and adjacent time steps (allows ±30s window)
            for (long i = -1; i <= 1; i++)
   {
        var step = timeStep + i;
         var stepBytes = BitConverter.GetBytes(step);
              if (BitConverter.IsLittleEndian)
   Array.Reverse(stepBytes);

      var hmacBytes = new byte[8];
Array.Copy(stepBytes, 0, hmacBytes, 0, Math.Min(stepBytes.Length, 8));

         using var hmac = new HMACSHA1(secretBytes);
  var hash = hmac.ComputeHash(hmacBytes);
           var offset = hash[^1] & 0x0F;
       var truncated = ((hash[offset] & 0x7F) << 24)
| ((hash[offset + 1] & 0xFF) << 16)
   | ((hash[offset + 2] & 0xFF) << 8)
      | (hash[offset + 3] & 0xFF);

  var otp = (truncated % 1000000).ToString("D6");
      if (otp == code)
 return true;
            }
            return false;
        }

        private static string Base32Encode(byte[] data)
   {
         const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
   var result = new StringBuilder();
    int buffer = 0, bitsLeft = 0;
         foreach (var b in data)
            {
   buffer = (buffer << 8) | b;
    bitsLeft += 8;
     while (bitsLeft >= 5)
        {
    result.Append(alphabet[(buffer >> (bitsLeft - 5)) & 0x1F]);
bitsLeft -= 5;
     }
  }
            if (bitsLeft > 0)
             result.Append(alphabet[(buffer << (5 - bitsLeft)) & 0x1F]);
          return result.ToString();
        }

        private static byte[] Base32Decode(string encoded)
        {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
       var result = new List<byte>();
 int buffer = 0, bitsLeft = 0;
         foreach (var c in encoded.ToUpper())
            {
             var val = alphabet.IndexOf(c);
  if (val < 0) continue;
         buffer = (buffer << 5) | val;
                bitsLeft += 5;
                if (bitsLeft >= 8)
   {
          result.Add((byte)(buffer >> (bitsLeft - 8)));
             bitsLeft -= 8;
    }
            }
  return result.ToArray();
        }
}
}
