// NeoBleeper - AI-enabled tune creation software using the system speaker (aka PC Speaker) on the motherboard
// Copyright (C) 2023 GeniusPilot2016
//
// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
//
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License
// along with this program. If not, see <https://www.gnu.org/licenses/>.

using NeoBleeper;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
using System.Text;

public class EncryptionHelper
{
    private static readonly byte[] ApplicationEntropy =
        Encoding.UTF8.GetBytes("NeoBleeper-DPAPI-Application-Entropy-v1");

    private static byte[] UnprotectWithMigration(byte[] encryptedBytes)
    {
        byte[] envelopePrefix = Encoding.ASCII.GetBytes("NBDP1:");
        const int EntropyLength = 32;

        if (encryptedBytes.Length > envelopePrefix.Length + EntropyLength &&
            encryptedBytes.AsSpan(0, envelopePrefix.Length).SequenceEqual(envelopePrefix))
        {
            byte[] randomEntropy = encryptedBytes
                .AsSpan(envelopePrefix.Length, EntropyLength).ToArray();
            byte[] payload = encryptedBytes
                .AsSpan(envelopePrefix.Length + EntropyLength).ToArray();
            try
            {
                return ProtectedData.Unprotect(payload, randomEntropy, DataProtectionScope.CurrentUser);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(randomEntropy);
                CryptographicOperations.ZeroMemory(payload);
            }
        }

        try
        {
            return ProtectedData.Unprotect(encryptedBytes, ApplicationEntropy, DataProtectionScope.CurrentUser);
        }
        catch (CryptographicException)
        {
            // Preserve compatibility with values encrypted before application entropy was introduced.
            return ProtectedData.Unprotect(encryptedBytes, null, DataProtectionScope.CurrentUser);
        }
    }

    /// <summary>
    /// Encrypts the specified plain text using the current user's data protection scope and returns the result as a
    /// Base64-encoded string.
    /// </summary>
    /// <remarks>The encrypted data can only be decrypted by the same user account on the same machine. Use
    /// this method to securely store or transmit sensitive information in a form that is tied to the current
    /// user.</remarks>
    /// <param name="plainText">The plain text string to encrypt. Cannot be null.</param>
    /// <returns>A Base64-encoded string representing the encrypted form of the input plain text.</returns>
    public string GenerateEncryptedStringBase64(string plainText)
    {
        if (plainText == null)
            throw new ArgumentNullException(nameof(plainText));
        if (plainText.Length > 64 * 1024)
            throw new ArgumentException("Plaintext exceeds the maximum supported secret size.", nameof(plainText));

        byte[] bytes = null;
        byte[] encryptedString = null;
        string outputBase64 = null;
        try
        {
            // Convert the plain text string to a byte array using Unicode encoding
            bytes = UnicodeEncoding.Unicode.GetBytes(plainText);
            // Encrypt the byte array using DPAPI with the current user scope
            byte[] randomEntropy = RandomNumberGenerator.GetBytes(32);
            try
            {
                encryptedString = ProtectedData.Protect(bytes, randomEntropy, DataProtectionScope.CurrentUser);
                byte[] envelopePrefix = Encoding.ASCII.GetBytes("NBDP1:");
                byte[] envelope = new byte[envelopePrefix.Length + randomEntropy.Length + encryptedString.Length];
                envelopePrefix.CopyTo(envelope, 0);
                randomEntropy.CopyTo(envelope, envelopePrefix.Length);
                encryptedString.CopyTo(envelope, envelopePrefix.Length + randomEntropy.Length);

                // Convert the randomized-entropy envelope to Base64 for storage.
                outputBase64 = Convert.ToBase64String(envelope);
                CryptographicOperations.ZeroMemory(envelope);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(randomEntropy);
            }
            return outputBase64;
        }
        finally
        {
            // Clear the plain text byte array from memory
            if (bytes != null)
            {
                CryptographicOperations.ZeroMemory(bytes);
            }
            if (encryptedString != null)
            {
                CryptographicOperations.ZeroMemory(encryptedString);
            }
        }
    }

    public bool TryDecryptStringBase64(string plainText)
    {
        if (string.IsNullOrEmpty(plainText))
            return true; // If the input is null or empty, consider it successfully "decrypted" to an empty string.
        byte[] encryptedBytes = null;
        byte[] decryptedBytes = null;
        try
        {
            // Convert the Base64-encoded string back to a byte array
            encryptedBytes = Convert.FromBase64String(plainText);
            if (encryptedBytes.Length > 256 * 1024)
                throw new InvalidOperationException("Encrypted secret exceeds the maximum supported size.");
            // Decrypt the byte array using DPAPI with the current user scope
            decryptedBytes = UnprotectWithMigration(encryptedBytes);
            if (decryptedBytes.Length > 64 * 1024 || decryptedBytes.Length % 2 != 0)
                throw new InvalidOperationException("Decrypted secret has an invalid payload size.");
            // Validate the Unicode payload without allocating a plaintext string.
            _ = UnicodeEncoding.Unicode.GetCharCount(decryptedBytes);
            return true;

        }
        catch (Exception ex)
        {
            Logger.Log("TryDecryptStringBase64 error: " + ex.Message, Logger.LogTypes.Error);
            return false;
        }
        finally
        {
            if (encryptedBytes != null)
            {
                CryptographicOperations.ZeroMemory(encryptedBytes); // Clear the encrypted byte array from memory
            }
            if (decryptedBytes != null)
            {
                CryptographicOperations.ZeroMemory(decryptedBytes);
            }
        }
    }

    /// <summary>
    /// Decrypts a Base64-encoded string that was encrypted using Windows Data Protection API (DPAPI) for the current
    /// user.
    /// </summary>
    /// <remarks>This method uses the current user's data protection scope to decrypt the input. If the input
    /// was not encrypted with the same user context or is not a valid Base64-encoded DPAPI payload, an exception will
    /// be thrown.</remarks>
    /// <param name="encryptedDataBase64">The Base64-encoded string representing data encrypted with DPAPI. Cannot be null or empty.</param>
    /// <returns>The decrypted string if decryption is successful; otherwise, an empty string if the input is null or empty.</returns>
    public string DecryptBase64EncryptedData(string encryptedDataBase64)
    {
        if (string.IsNullOrEmpty(encryptedDataBase64))
            return string.Empty;

        byte[] protectedBytes = null;
        byte[] plainBytes = null;
        try
        {
            // Convert Base64 string to byte array
            protectedBytes = Convert.FromBase64String(encryptedDataBase64);
            if (protectedBytes.Length > 256 * 1024)
                throw new InvalidOperationException("Encrypted secret exceeds the maximum supported size.");

            // Decrypt the byte array using DPAPI
            plainBytes = UnprotectWithMigration(protectedBytes);
            if (plainBytes.Length > 64 * 1024 || plainBytes.Length % 2 != 0)
                throw new InvalidOperationException("Decrypted secret has an invalid payload size.");

            char[] plainChars = new char[UnicodeEncoding.Unicode.GetCharCount(plainBytes)];
            try
            {
                UnicodeEncoding.Unicode.GetChars(plainBytes, 0, plainBytes.Length, plainChars, 0);
                return new string(plainChars);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(MemoryMarshal.AsBytes(plainChars.AsSpan()));
            }
        }
        catch (Exception ex)
        {
            Logger.Log("DecryptBase64EncryptedData error: " + ex.Message, Logger.LogTypes.Error);
            throw;
        }
        finally
        {
            // Clear sensitive data from memory
            if (protectedBytes != null)
                CryptographicOperations.ZeroMemory(protectedBytes);
            if (plainBytes != null)
                CryptographicOperations.ZeroMemory(plainBytes);
        }
    }
}
