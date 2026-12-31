using System;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

internal static class LoaderIdentity
{
    // The layout is embedded in this checker. The inspected file cannot
    // choose which bytes are identity fields or provide its own offsets.
    internal static bool Matches(string path, string expected, string layout)
    {
        try
        {
            int[] field = Array.ConvertAll(layout.Split(','), Int32.Parse);
            if (field.Length != 6) return false;
            byte[] image;
            using (var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (input.Length < 1024 || input.Length > 8*1024*1024) return false;
                using (var reader = new BinaryReader(input)) image = reader.ReadBytes((int)input.Length);
            }
            string pin = Encoding.ASCII.GetString(image, field[0], 64);
            if (pin != BootInstall.Digest(Assembly.GetExecutingAssembly().Location)) return false;
            int stamp = BitConverter.ToInt32(image, field[1]+28);
            for (int i=2; i<field.Length; i++)
            {
                if (BitConverter.ToInt32(image, field[i]) != stamp) return false;
                Array.Clear(image, field[i], 4);
            }
            Array.Clear(image, field[0], 64);
            Array.Clear(image, field[1], 32);
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(image)).Replace("-", "").ToLowerInvariant() == expected;
        }
        catch { return false; }
    }
}
