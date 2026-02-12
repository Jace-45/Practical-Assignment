using System.Security.Cryptography;
using System.Text;

namespace Practical_Assignment.Services
{
    public class EncryptionService
    {
        private readonly byte[] _key;
        private readonly byte[] _iv;

        public EncryptionService(IConfiguration configuration)
  {
        // Key and IV should be stored securely; using config for demo
            var keyString = configuration["Encryption:Key"] ?? "FreshFarmMarket2024SecureKey12345"; // 32 bytes for AES-256
    var ivString = configuration["Encryption:IV"] ?? "FreshFarmMkt2024"; // 16 bytes for AES

   _key = Encoding.UTF8.GetBytes(keyString.PadRight(32).Substring(0, 32));
          _iv = Encoding.UTF8.GetBytes(ivString.PadRight(16).Substring(0, 16));
     }

  public string Encrypt(string plainText)
        {
            using var aes = Aes.Create();
       aes.Key = _key;
 aes.IV = _iv;

         using var encryptor = aes.CreateEncryptor(aes.Key, aes.IV);
         using var ms = new MemoryStream();
            using var cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write);
          using (var sw = new StreamWriter(cs))
     {
   sw.Write(plainText);
  }
            return Convert.ToBase64String(ms.ToArray());
        }

        public string Decrypt(string cipherText)
 {
 using var aes = Aes.Create();
         aes.Key = _key;
 aes.IV = _iv;

            var buffer = Convert.FromBase64String(cipherText);
         using var decryptor = aes.CreateDecryptor(aes.Key, aes.IV);
          using var ms = new MemoryStream(buffer);
 using var cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read);
    using var sr = new StreamReader(cs);
            return sr.ReadToEnd();
        }
    }
}
