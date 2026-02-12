using System.Net.Http;
using System.Text.Json;

namespace Practical_Assignment.Services
{
    public class RecaptchaService
    {
 private readonly string _secretKey;
      private readonly HttpClient _httpClient;

  public RecaptchaService(IConfiguration configuration, HttpClient httpClient)
  {
            _secretKey = configuration["Recaptcha:SecretKey"] ?? "";
            _httpClient = httpClient;
        }

  public async Task<bool> VerifyTokenAsync(string token)
   {
   if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(_secretKey))
                return false;

   var response = await _httpClient.PostAsync(
   $"https://www.google.com/recaptcha/api/siteverify?secret={_secretKey}&response={token}",
      null);

  var json = await response.Content.ReadAsStringAsync();
  var result = JsonSerializer.Deserialize<RecaptchaResponse>(json);

     return result?.success == true && result.score >= 0.5;
 }
    }

    public class RecaptchaResponse
    {
 public bool success { get; set; }
     public float score { get; set; }
     public string? action { get; set; }
        public DateTime challenge_ts { get; set; }
   public string? hostname { get; set; }
    }
}
