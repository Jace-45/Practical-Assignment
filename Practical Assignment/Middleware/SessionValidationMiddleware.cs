using Practical_Assignment.Data;

namespace Practical_Assignment.Middleware
{
 public class SessionValidationMiddleware
 {
     private readonly RequestDelegate _next;

 public SessionValidationMiddleware(RequestDelegate next)
        {
    _next = next;
        }

    public async Task InvokeAsync(HttpContext context, ApplicationDbContext dbContext)
     {
// Skip for non-authenticated paths
   var path = context.Request.Path.Value?.ToLower() ?? "";
       var publicPaths = new[] { "/account/login", "/account/register", "/account/forgotpassword",
  "/account/resetpassword", "/account/verify2fa", "/error", "/css", "/js", "/lib", "/uploads" };

   var isPublicPath = publicPaths.Any(p => path.StartsWith(p));

   if (!isPublicPath)
  {
         var memberId = context.Session.GetInt32("MemberId");
  var sessionId = context.Session.GetString("SessionId");

  if (memberId.HasValue && !string.IsNullOrEmpty(sessionId))
  {
       var member = await dbContext.Members.FindAsync(memberId.Value);
   if (member == null || member.SessionId != sessionId)
       {
           context.Session.Clear();
    context.Response.Redirect("/Account/Login");
       return;
}
     }
   }

            await _next(context);
   }
    }
}
