namespace SchemaCompare.Desktop.Security
{
    /// <summary>Used by tests and by any machine without DPAPI: remembers nothing.</summary>
    public sealed class PlainSecretProtector : ISecretProtector
    {
        public bool IsAvailable
        {
            get { return true; }
        }

        public string Protect(string plainText)
        {
            return plainText;
        }

        public string Unprotect(string protectedText)
        {
            return protectedText;
        }
    }
}
