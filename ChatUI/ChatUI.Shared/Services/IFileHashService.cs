using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;

namespace ChatUI.Shared.Services;

public interface IFileHashService
{
    Task<(string sha256, string md5)> ComputeAsync(Stream stream);
}

public class FileHashService 
{
    public async Task<(string sha256, string md5)> ComputeAsync(Stream stream)
    {
        using var sha256 = SHA256.Create();
        using var md5 = MD5.Create();

        // compute both in one pass
        var buffer = new byte[81920];
        int read;
        while ((read = await stream.ReadAsync(buffer, 0, buffer.Length)) > 0)
        {
            sha256.TransformBlock(buffer, 0, read, null, 0);
            md5.TransformBlock(buffer, 0, read, null, 0);
        }
        sha256.TransformFinalBlock(buffer, 0, 0);
        md5.TransformFinalBlock(buffer, 0, 0);

        return (ToHex(sha256.Hash!), ToHex(md5.Hash!));

        static string ToHex(byte[] b)
        {
            char[] c = new char[b.Length * 2];
            int i = 0;
            foreach (var bt in b)
            {
                c[i++] = GetHexValue(bt / 16);
                c[i++] = GetHexValue(bt % 16);
            }
            return new string(c);
            static char GetHexValue(int i) => (char)(i < 10 ? i + 48 : i - 10 + 65);
        }
    }
}
