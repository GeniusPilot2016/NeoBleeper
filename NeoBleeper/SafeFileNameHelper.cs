namespace NeoBleeper
{
    public static class SafeFileNameHelper
    {
        private static readonly char[] InvalidWindowsFileNameChars =
            Path.GetInvalidFileNameChars();

        private static readonly HashSet<string> ReservedNames = new(StringComparer.OrdinalIgnoreCase)
        {
            "CON", "PRN", "AUX", "NUL",
            "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
            "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
        };

        public static string SanitizeFileName(string? input, string fallback, string? requiredExtension = null,
            int maximumLength = 80)
        {
            string name = !string.IsNullOrWhiteSpace(input) ? input : fallback;

            try
            {
                name = Path.GetFileName(name);
            }
            catch
            {
                name = fallback;
            }

            if (string.IsNullOrWhiteSpace(name))
                name = fallback;

            var sanitized = new char[name.Length];
            int length = 0;
            foreach (char character in name)
            {
                if (character < 32 || InvalidWindowsFileNameChars.Contains(character))
                    continue;

                sanitized[length++] = character;
            }

            name = new string(sanitized, 0, length).Trim().TrimEnd('.');
            name = name.TrimStart('.');

            if (string.IsNullOrWhiteSpace(name))
                name = fallback;

            if (!string.IsNullOrWhiteSpace(requiredExtension))
            {
                string extension = requiredExtension.StartsWith('.')
                    ? requiredExtension
                    : "." + requiredExtension;

                string stem = name;
                if (stem.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
                {
                    stem = stem[..^extension.Length];
                }
                else
                {
                    string existingExtension = Path.GetExtension(stem);
                    if (!string.IsNullOrEmpty(existingExtension))
                        stem = stem[..^existingExtension.Length];
                }

                stem = stem.Trim().TrimEnd('.');
                if (string.IsNullOrWhiteSpace(stem))
                    stem = fallback.TrimEnd('.');

                name = stem + extension;
            }

            if (maximumLength > 0 && name.Length > maximumLength)
            {
                string extension = Path.GetExtension(name);
                int stemLimit = Math.Max(1, maximumLength - extension.Length);
                name = name[..Math.Min(name.Length, stemLimit)].TrimEnd('.');

                if (!string.IsNullOrEmpty(extension))
                    name += extension;
            }

            string stemName = Path.GetFileNameWithoutExtension(name);
            if (ReservedNames.Contains(stemName))
                name = "NeoBleeper_" + name;

            name = name.Trim().TrimEnd('.');
            return string.IsNullOrWhiteSpace(name) ? fallback : name;
        }

        public static bool IsSafeFullPath(string? fullPath)
        {
            if (string.IsNullOrWhiteSpace(fullPath))
                return false;

            try
            {
                string full = Path.GetFullPath(fullPath);
                string name = Path.GetFileName(full);
                if (string.IsNullOrWhiteSpace(name))
                    return false;

                return !name.Contains('\\') &&
                       !name.Contains('/') &&
                       name == SanitizeFileName(name, "NeoBleeperMusic");
            }
            catch
            {
                return false;
            }
        }
    }
}
