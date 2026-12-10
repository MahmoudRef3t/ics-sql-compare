namespace SchemaCompare.Desktop.Security
{
    /// <summary>
    /// Encrypts the one thing the app is allowed to keep on disk: a database password the user asked
    /// it to remember. Kept behind an interface so tests never depend on Windows DPAPI.
    /// </summary>
    public interface ISecretProtector
    {
        /// <summary>True when this machine can protect and unprotect secrets.</summary>
        bool IsAvailable { get; }

        /// <summary>Returns the protected form, or null when protection is not available.</summary>
        string Protect(string plainText);

        /// <summary>Returns null when the value cannot be unprotected on this machine or user.</summary>
        string Unprotect(string protectedText);
    }
}
