using System;
using System.Security.Cryptography;
using System.Text;

namespace SchemaCompare.Desktop.Security
{
    /// <summary>
    /// Windows DPAPI (current user). The encrypted text can only be read back by the same Windows
    /// account on the same machine, so copying settings.ini to another PC gives nothing away and the
    /// saved password simply has to be typed again there.
    /// </summary>
    public sealed class DpapiSecretProtector : ISecretProtector
    {
        // Never bump this with the product version: it is the key material for the passwords the
        // user already saved, and changing it would make every stored password unreadable.
        private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("ICS SQL COMPARE 1.1");

        public bool IsAvailable
        {
            get
            {
                try
                {
                    byte[] probe = ProtectedData.Protect(new byte[] { 1 }, Entropy, DataProtectionScope.CurrentUser);
                    ProtectedData.Unprotect(probe, Entropy, DataProtectionScope.CurrentUser);
                    return true;
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }

        public string Protect(string plainText)
        {
            if (string.IsNullOrEmpty(plainText))
            {
                return null;
            }

            try
            {
                byte[] encrypted = ProtectedData.Protect(
                    Encoding.UTF8.GetBytes(plainText),
                    Entropy,
                    DataProtectionScope.CurrentUser);
                return Convert.ToBase64String(encrypted);
            }
            catch (Exception)
            {
                return null;
            }
        }

        public string Unprotect(string protectedText)
        {
            if (string.IsNullOrEmpty(protectedText))
            {
                return null;
            }

            try
            {
                byte[] decrypted = ProtectedData.Unprotect(
                    Convert.FromBase64String(protectedText),
                    Entropy,
                    DataProtectionScope.CurrentUser);
                return Encoding.UTF8.GetString(decrypted);
            }
            catch (Exception)
            {
                // Moved to another machine or another Windows user: the password is simply not known.
                return null;
            }
        }
    }
}
