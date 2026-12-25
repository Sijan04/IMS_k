// AI-generated: written with Claude (Anthropic). Not part of the CI7250 coursework submission.
using System.IO.Compression;

namespace IMS.Api.Services;

// Tiny PNG encoder (no third-party imaging library needed, so no extra security advisories).
// Takes 32-bit BGRA pixels, as produced by fo-dicom's RawImage, and writes an 8-bit RGB PNG.
public static class PngWriter
{
    public static byte[] FromBgra(byte[] bgra, int width, int height)
    {
        // Raw scanlines: one filter byte (0 = none) + RGB per pixel.
        var raw = new byte[height * (1 + width * 3)];
        var r = 0;
        for (var y = 0; y < height; y++)
        {
            raw[r++] = 0;
            var row = y * width * 4;
            for (var x = 0; x < width; x++)
            {
                var p = row + x * 4;
                raw[r++] = bgra[p + 2]; // R
                raw[r++] = bgra[p + 1]; // G
                raw[r++] = bgra[p];     // B
            }
        }

        using var compressed = new MemoryStream();
        using (var z = new ZLibStream(compressed, CompressionLevel.Optimal, leaveOpen: true))
            z.Write(raw);

        using var png = new MemoryStream();
        png.Write(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });   // signature
        var header = new byte[13];
        WriteInt(header, 0, width);
        WriteInt(header, 4, height);
        header[8] = 8;   // bit depth
        header[9] = 2;   // colour type: RGB
        WriteChunk(png, "IHDR", header);
        WriteChunk(png, "IDAT", compressed.ToArray());
        WriteChunk(png, "IEND", Array.Empty<byte>());
        return png.ToArray();
    }

    private static void WriteChunk(Stream s, string type, byte[] data)
    {
        var len = new byte[4];
        WriteInt(len, 0, data.Length);
        s.Write(len);
        var typeBytes = System.Text.Encoding.ASCII.GetBytes(type);
        s.Write(typeBytes);
        s.Write(data);
        var crc = new byte[4];
        WriteInt(crc, 0, (int)Crc32(typeBytes, data));
        s.Write(crc);
    }

    private static void WriteInt(byte[] b, int offset, int value)
    {
        b[offset] = (byte)(value >> 24);
        b[offset + 1] = (byte)(value >> 16);
        b[offset + 2] = (byte)(value >> 8);
        b[offset + 3] = (byte)value;
    }

    private static readonly uint[] CrcTable = Enumerable.Range(0, 256).Select(n =>
    {
        var c = (uint)n;
        for (var k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
        return c;
    }).ToArray();

    private static uint Crc32(byte[] type, byte[] data)
    {
        var c = 0xFFFFFFFFu;
        foreach (var b in type) c = CrcTable[(c ^ b) & 0xFF] ^ (c >> 8);
        foreach (var b in data) c = CrcTable[(c ^ b) & 0xFF] ^ (c >> 8);
        return c ^ 0xFFFFFFFFu;
    }
}
