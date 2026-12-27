using Microsoft.AspNetCore.DataProtection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services.BackgroundWorkers.Repo
{
    // This class provides encryption and decryption functionality
    // using ASP.NET Core Data Protection APIs
    public class CryptoService : ICryptoInterface
    {
        // IDataProtector is used to perform encryption and decryption
        private readonly IDataProtector _protector;

        // Constructor: initializes the data protector
        public CryptoService(IDataProtectionProvider provider)
        {
            // Create a protector with a unique purpose string
            // This ensures that only this protector can decrypt what it encrypts
            _protector = provider.CreateProtector("SocialTokenProtector");  // This purpose string matters a lot. If changed then decryption not possible.
        }

        // Method to encrypt plain text
        public string Encrypt(string plainText)
        {
            // If input is null or empty, return it as-is (nothing to encrypt)
            if (string.IsNullOrEmpty(plainText))
                return plainText;

            // Encrypt the plain text and return the protected (cipher) value
            return _protector.Protect(plainText);
        }

        // Method to decrypt encrypted text
        public string Decrypt(string cipherText)
        {
            // If input is null or empty, return it as-is (nothing to decrypt)
            if (string.IsNullOrEmpty(cipherText))
                return cipherText;

            // Decrypt the protected value back to plain text
            return _protector.Unprotect(cipherText);
        }
    }
}