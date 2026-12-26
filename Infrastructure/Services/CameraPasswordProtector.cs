using Application.Interfaces.Services;
using Microsoft.Extensions.Configuration;
using System.Security.Cryptography;
using System.Text;

namespace Infrastructure.Services
{
    public class CameraPasswordProtector : ICameraPasswordProtector
    {
        private const int NonceSize = 12;
        private const int TagSize = 16;
        private const string KeyConfigPath = "CameraSecurity:EncryptionKey";

        private readonly IConfiguration _configuration;

        public CameraPasswordProtector(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public string Protect(string plainText)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(plainText);

            var key = GetKey();
            var nonce = RandomNumberGenerator.GetBytes(NonceSize);
            var plainBytes = Encoding.UTF8.GetBytes(plainText);
            var cipherBytes = new byte[plainBytes.Length];
            var tag = new byte[TagSize];

            using var aes = new AesGcm(key, TagSize);
            aes.Encrypt(nonce, plainBytes, cipherBytes, tag);

            var payload = new byte[NonceSize + TagSize + cipherBytes.Length];
            Buffer.BlockCopy(nonce, 0, payload, 0, NonceSize);
            Buffer.BlockCopy(tag, 0, payload, NonceSize, TagSize);
            Buffer.BlockCopy(cipherBytes, 0, payload, NonceSize + TagSize, cipherBytes.Length);

            return Convert.ToBase64String(payload);
        }

        public string Unprotect(string protectedText)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(protectedText);

            var key = GetKey();
            var payload = Convert.FromBase64String(protectedText);

            if (payload.Length < NonceSize + TagSize)
                throw new CryptographicException("Invalid encrypted camera password payload.");

            var nonce = payload.AsSpan(0, NonceSize);
            var tag = payload.AsSpan(NonceSize, TagSize);
            var cipherBytes = payload.AsSpan(NonceSize + TagSize);
            var plainBytes = new byte[cipherBytes.Length];

            using var aes = new AesGcm(key, TagSize);
            aes.Decrypt(nonce, cipherBytes, tag, plainBytes);

            return Encoding.UTF8.GetString(plainBytes);
        }

        private byte[] GetKey()
        {
            var rawKey = _configuration[KeyConfigPath];
            if (string.IsNullOrWhiteSpace(rawKey))
            {
                throw new InvalidOperationException(
                    $"Camera encryption key is not configured. Set '{KeyConfigPath}' in user secrets or environment variables.");
            }

            return SHA256.HashData(Encoding.UTF8.GetBytes(rawKey));
        }
    }
}
