using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Principal;

namespace NeoBleeper
{
    public class ProgramPrecheck
    {
        public static bool IsARM64()
        {
            return RuntimeInformation.OSArchitecture == Architecture.Arm64;
        }

        public static bool IsPawnIOInstalled()
        {
            try
            {
                string dll = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                    "PawnIO", "PawnIOLib.dll");

                if (!File.Exists(dll))
                    return false;

                try
                {
                    const string ExpectedSignerThumbprint = "F380DCC9F706E2756A5047B832FFE719E1BC35F5";
                    using X509Certificate signingCertificate = X509Certificate2.CreateFromSignedFile(dll);
                    if (signingCertificate == null)
                        return false;

                    using X509Certificate2 certificate = signingCertificate as X509Certificate2
                        ?? new X509Certificate2(signingCertificate);
                    if (!string.Equals(certificate.Thumbprint, ExpectedSignerThumbprint, StringComparison.OrdinalIgnoreCase))
                        return false;

                    using var chain = new X509Chain();
                    chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
                    chain.ChainPolicy.VerificationFlags = X509VerificationFlags.NoFlag;
                    if (!chain.Build(certificate))
                        return false;
                }
                catch (CryptographicException)
                {
                    return false;
                }

                using var sc = new System.ServiceProcess.ServiceController("PawnIO");
                _ = sc.Status; // throws InvalidOperationException if the service doesn't exist
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static bool IsRanAsAdmin()
        {
            try
            {
                // Get the identity of the current user running the application
                using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
                {
                    WindowsPrincipal principal = new WindowsPrincipal(identity);

                    // Check if the current context has the Built-In Administrator role
                    return principal.IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch (Exception)
            {
                // Fallback for non-Windows platforms or permission errors
                return false;
            }
        }
    }
}
