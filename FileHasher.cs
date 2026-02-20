using System;
using System.IO;
using System.Security.Cryptography;

namespace CrashedCraftLauncher;

public static class FileHasher
{
    public static string CalculateMD5(string filePath)
    {
        if (!File.Exists(filePath))
            return string.Empty;

        using (var md5 = MD5.Create())
        {
            using (var stream = File.OpenRead(filePath))
            {
                var hash = md5.ComputeHash(stream);
                return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
            }
        }
    }
}
