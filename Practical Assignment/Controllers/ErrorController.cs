using Microsoft.AspNetCore.Mvc;

namespace Practical_Assignment.Controllers
{
    public class ErrorController : Controller
    {
        [Route("Error/{statusCode}")]
 public IActionResult HttpStatusCodeHandler(int statusCode)
  {
   ViewBag.StatusCode = statusCode;

    switch (statusCode)
     {
       case 404:
        ViewBag.ErrorMessage = "Sorry, the page you requested could not be found.";
         break;
                case 403:
        ViewBag.ErrorMessage = "Sorry, you do not have permission to access this resource.";
         break;
      case 500:
 ViewBag.ErrorMessage = "An unexpected error occurred. Please try again later.";
           break;
     default:
    ViewBag.ErrorMessage = "An error occurred while processing your request.";
          break;
     }

     return View("Error");
        }
    }
}
