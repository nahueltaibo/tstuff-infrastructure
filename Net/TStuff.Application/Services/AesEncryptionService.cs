using System.Security.Cryptography;
using System.Text;
using TStuff.Application.Abstractions.Services;

namespace TStuff.Application.Services
{
    public class AesEncryptionService : IEncryptionService
    {
        private readonly byte[] key;
        
        public AesEncryptionService(string encryptionKey)
        {
            if (string.IsNullOrEmpty(encryptionKey))
            {
                throw new ArgumentException("Encryption key cannot be null or empty", nameof(encryptionKey));
            }

            using var md5 = MD5.Create();
            this.key = md5.ComputeHash(Encoding.UTF8.GetBytes(encryptionKey));
        }

        public string Encrypt(string plainText)
        {
            using var aes = Aes.Create();
            aes.Key = key;
            aes.GenerateIV();

            using var encryptor = aes.CreateEncryptor();
            using var msEncrypt = new MemoryStream();
            
            msEncrypt.Write(aes.IV, 0, aes.IV.Length);

            using (var csEncrypt = new CryptoStream(msEncrypt, encryptor, CryptoStreamMode.Write))
            using (var swEncrypt = new StreamWriter(csEncrypt))
            {
                swEncrypt.Write(plainText);
            }

            return Convert.ToBase64String(msEncrypt.ToArray());
        }

        public string Decrypt(string cipherText)
        {
            using var aes = Aes.Create();
            aes.Key = key;

            var fullCipher = Convert.FromBase64String(cipherText);
            var iv = new byte[16];
            var cipher = new byte[fullCipher.Length - 16];

            Array.Copy(fullCipher, iv, 16);
            Array.Copy(fullCipher, 16, cipher, 0, fullCipher.Length - 16);
            aes.IV = iv;

            using var decryptor = aes.CreateDecryptor();
            using var msDecrypt = new MemoryStream(cipher);
            using var csDecrypt = new CryptoStream(msDecrypt, decryptor, CryptoStreamMode.Read);
            using var srDecrypt = new StreamReader(csDecrypt);
            
            return srDecrypt.ReadToEnd();
        }
    }
}
