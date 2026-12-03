using NeoBleeper.Properties;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.Arm;
using System.Security.Cryptography;

namespace NeoBleeper
{
    public sealed class PawnIOWrapper : IDisposable
    {
        // Alternative to InpOutx64 driver, which has some claims of causing
        // crashes or EXCEPTION_ACCESS_VIOLATION errors in some games, and is
        // expected to be blocked in future Windows 11 releases.

        [DllImport("kernel32", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern IntPtr LoadLibrary(string lpFileName);

        [DllImport("kernel32", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool FreeLibrary(IntPtr hModule);

        private static readonly object ModuleLock = new();
        private static IntPtr _loadedModule;
        private static int _activeWrapperCount;
        private bool _disposed;

        [DllImport("PawnIOLib.dll", PreserveSig = false)]
        private static extern void pawnio_version(out uint version);

        [DllImport("PawnIOLib.dll", PreserveSig = false)]
        private static extern void pawnio_open(out IntPtr handle);

        [DllImport("PawnIOLib.dll", PreserveSig = false)]
        private static extern void pawnio_load(IntPtr handle, byte[] blob, IntPtr size);

        [DllImport("PawnIOLib.dll", CharSet = CharSet.Ansi, PreserveSig = false)]
        private static extern void pawnio_execute(IntPtr handle, string name, long[] in_array, IntPtr in_size, long[] out_array, IntPtr out_size, out IntPtr return_size);

        [DllImport("PawnIOLib.dll", PreserveSig = false)]
        private static extern void pawnio_close(IntPtr handle);

        private readonly IntPtr _handle;

        /// <summary>
        /// Attempts to load the PawnIOLib.dll library from the standard PawnIO Program Files directory.
        /// </summary>
        /// <remarks>The directory is resolved independently of environment variables so callers cannot redirect
        /// native loading through an unrelated PAWNIO_ROOT value.</remarks>
        /// <returns>true if the library is successfully loaded; otherwise, false.</returns>
        private static bool TryLoadDll()
        {
            lock (ModuleLock)
            {
                if (_loadedModule != IntPtr.Zero)
                    return true;

                string pawnioPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                    "PawnIO");

                _loadedModule = LoadLibrary(Path.Combine(pawnioPath, "PawnIOLib.dll"));
                return _loadedModule != IntPtr.Zero;
            }
        }

        private static void ReleaseLoadedModule()
        {
            lock (ModuleLock)
            {
                if (_loadedModule == IntPtr.Zero)
                    return;

                FreeLibrary(_loadedModule);
                _loadedModule = IntPtr.Zero;
            }
        }

        private static void RegisterWrapper()
        {
            Interlocked.Increment(ref _activeWrapperCount);
        }

        private void ReleaseWrapper()
        {
            if (Interlocked.Decrement(ref _activeWrapperCount) == 0)
                ReleaseLoadedModule();
        }

        private void CloseHandle()
        {
            if (_disposed)
                return;

            _disposed = true;
            if (_handle != IntPtr.Zero)
            {
                pawnio_close(_handle);
                ReleaseWrapper();
            }
        }

        /// <summary>
        /// Retrieves the version number of the underlying PawnIO library as an unsigned integer.
        /// </summary>
        /// <remarks>The returned value encodes the library version. The format of the version number may
        /// depend on the underlying native implementation. This method ensures the native library is loaded before
        /// retrieving the version.</remarks>
        /// <returns>A 32-bit unsigned integer representing the version of the PawnIO library.</returns>
        public static uint Version()
        {
            if (!TryLoadDll())
                throw new DllNotFoundException("PawnIOLib.dll could not be loaded.");

            pawnio_version(out var version);
            return version;
        }

        public PawnIOWrapper()
        {
            if (!TryLoadDll())
                throw new DllNotFoundException("PawnIOLib.dll could not be loaded.");

            pawnio_open(out _handle);
            if (_handle == IntPtr.Zero)
                throw new InvalidOperationException("PawnIO could not open a native handle.");
            RegisterWrapper();
        }

        public PawnIOWrapper(byte[] bytes)
        {
            if (bytes == null)
                throw new ArgumentNullException(nameof(bytes));
            if (bytes.Length > 16 * 1024 * 1024)
                throw new ArgumentException("PawnIO payload exceeds the maximum supported size.", nameof(bytes));
            if (!TryLoadDll())
                throw new DllNotFoundException("PawnIOLib.dll could not be loaded.");

            pawnio_open(out _handle);
            if (_handle == IntPtr.Zero)
                throw new InvalidOperationException("PawnIO could not open a native handle.");

            RegisterWrapper();
            try
            {
                Load(bytes);
            }
            catch
            {
                CloseHandle();
                throw;
            }
        }

        ~PawnIOWrapper()
        {
            Dispose(false);
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        private void Dispose(bool disposing)
        {
            CloseHandle();
        }

        /// <summary>
        /// Loads data from the specified byte array into the current instance.
        /// </summary>
        /// <param name="bytes">The byte array containing the data to load. Cannot be null.</param>
        public void Load(byte[] bytes)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(PawnIOWrapper));
            if (_handle == IntPtr.Zero)
                throw new InvalidOperationException("PawnIO is not initialized.");
            if (bytes == null)
                throw new ArgumentNullException(nameof(bytes));
            if (bytes.Length > 16 * 1024 * 1024)
                throw new ArgumentException("PawnIO payload exceeds the maximum supported size.", nameof(bytes));

            pawnio_load(_handle, bytes, (IntPtr)bytes.Length);
        }

        /// <summary>
        /// Executes a named operation using the specified input array and returns the result as an array of 64-bit
        /// integers.
        /// </summary>
        /// <param name="name">The name of the operation to execute. This value determines which operation will be performed.</param>
        /// <param name="input">The input array of 64-bit integers to be processed by the operation. Cannot be null.</param>
        /// <param name="outLength">The expected length of the output array. Must be a non-negative integer.</param>
        /// <returns>An array of 64-bit integers containing the result of the operation. The length of the returned array may be
        /// less than or equal to the specified output length, depending on the operation's result.</returns>
        public long[] Execute(string name, long[] input, int outLength)
        {
            if (_handle == IntPtr.Zero)
                throw new InvalidOperationException("PawnIO is not initialized.");
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Operation name is required.", nameof(name));
            if (input == null)
                throw new ArgumentNullException(nameof(input));
            if (outLength < 0 || outLength > 1_048_576)
                throw new ArgumentOutOfRangeException(nameof(outLength));

            if (_disposed)
                throw new ObjectDisposedException(nameof(PawnIOWrapper));

            var outArray = new long[outLength];
            pawnio_execute(_handle, name, input, (IntPtr)input.Length, outArray, (IntPtr)outArray.Length, out var returnLength);

            long returnedLength = returnLength.ToInt64();
            if (returnedLength < 0 || returnedLength > outArray.Length)
                throw new InvalidOperationException("PawnIO returned an invalid output length.");

            Array.Resize(ref outArray, (int)returnedLength);
            return outArray;
        }

        public static void InstallPawnIO()
        {
            if (ProgramPrecheck.IsPawnIOInstalled())
            {
                // PawnIO is already installed
                return;
            }
            byte[] installerBytes = Resources.PawnIO_setup;
            if (installerBytes == null || installerBytes.Length == 0)
                throw new InvalidOperationException("The embedded PawnIO installer is missing.");

            const string ExpectedInstallerSha256 = "1F519A22E47187F70A1379A48CA604981C4FCF694F4E65B734AAA74A9FBA3032";
            using SHA256 sha256 = SHA256.Create();
            string setupSHA256Hash = Convert.ToHexString(sha256.ComputeHash(installerBytes));
            if (!string.Equals(setupSHA256Hash, ExpectedInstallerSha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("The embedded PawnIO installer failed integrity verification.");

            // Retrieve the embedded executable bytes from project resources

            // Keep the elevated installer outside the shared TEMP directory.
            string installerDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "NeoBleeper", "PawnIO");
            Directory.CreateDirectory(installerDirectory);
            string tempFilePath = Path.Combine(installerDirectory, $"PawnIO_setup_{Guid.NewGuid():N}.exe");

            try
            {
                // 1. Write the embedded bytes to the temporary file
                File.WriteAllBytes(tempFilePath, installerBytes);

                using SHA256 tempSha256 = SHA256.Create();
                string tempFileSHA256Hash = Convert.ToHexString(tempSha256.ComputeHash(File.ReadAllBytes(tempFilePath)));
                if (!string.Equals(setupSHA256Hash, tempFileSHA256Hash, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException("The extracted PawnIO installer does not match the expected hash.");
                }
                // 2. Configure the process with silent arguments and UAC elevation
                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = tempFilePath,
                    Arguments = "-install -silent",
                    UseShellExecute = true, // Required for the "runas" verb to trigger UAC
                    Verb = "runas",         // Requests Administrator privileges
                    WindowStyle = ProcessWindowStyle.Hidden
                };

                // 3. Start the installer and wait for completion
                using (Process process = Process.Start(startInfo))
                {
                    if (process != null)
                    {
                        if (!process.WaitForExit(TimeSpan.FromMinutes(5)))
                        {
                            try
                            {
                                process.Kill(entireProcessTree: true);
                            }
                            catch (InvalidOperationException) { }
                            throw new TimeoutException("PawnIO installation did not finish within five minutes.");
                        }
                        int exitCode = process.ExitCode;

                        // PawnIO returns 0 for success, or 3010 (ERROR_SUCCESS_REBOOT_REQUIRED) if a reboot is needed
                        if (exitCode == 0)
                        {
                            Console.WriteLine("PawnIO installed successfully.");
                        }
                        else if (exitCode == 3010)
                        {
                            Console.WriteLine("PawnIO installed successfully, but a system reboot is required.");
                        }
                        else
                        {
                            Console.WriteLine($"Installation failed with exit code: {exitCode}");
                        }
                    }
                }
            }
            catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
            {
                // Error 1223 occurs if the user clicks "No" on the UAC admin prompt
                Console.WriteLine("Installation was canceled by the user at the UAC prompt.");
            }
            finally
            {
                // 4. Delete the temporary installer from disk
                if (File.Exists(tempFilePath))
                {
                    try
                    {
                        File.Delete(tempFilePath);
                    }
                    catch
                    {
                        // Ignore file-lock errors if cleanup happens too quickly
                    }
                }
            }
        }
    }
}
