using SkiaSharp;
using System.Net;
using Microsoft.AspNetCore.Http;

var remoteRequest = new DefaultHttpContext();
remoteRequest.Connection.RemoteIpAddress = IPAddress.Parse("192.0.2.12");
remoteRequest.Request.Headers["X-Forwarded-Proto"] = "https";
Assert(!SupportTransport.IsSecure(remoteRequest, Array.Empty<IPNetwork>(), false, false),
    "Ishonchsiz vositachi sarlavhasi qabul qilinmasligi kerak.");
Assert(SupportTransport.IsSecure(remoteRequest, new[] { IPNetwork.Parse("192.0.2.12/32") }, false, false),
    "Ishonchli vositachi sarlavhasi qabul qilinishi kerak.");
Assert(SupportTransport.RenderFreePublicOnlyEnabled("true", "true", "web", "0.15"),
    "Render Free tartibi yoqilishi kerak.");
Assert(!SupportTransport.IsSecure(remoteRequest, Array.Empty<IPNetwork>(), false, true),
    "Render Free tartibida noma'lum vositachi qabul qilinmasligi kerak.");
remoteRequest.Connection.RemoteIpAddress = IPAddress.Loopback;
Assert(SupportTransport.IsSecure(remoteRequest, Array.Empty<IPNetwork>(), false, true),
    "Render Free mahalliy vositachisidan HTTPS qabul qilinishi kerak.");
remoteRequest.Request.Headers["X-Forwarded-Proto"] = "http";
Assert(!SupportTransport.IsSecure(remoteRequest, Array.Empty<IPNetwork>(), false, true),
    "Render Free mahalliy vositachisidan HTTP rad etilishi kerak.");
Assert(!SupportTransport.RenderFreePublicOnlyEnabled("true", "true", "web", "0.5"),
    "Boshqa tarifda Render Free tartibi rad etilishi kerak.");

using var bitmap = new SKBitmap(2, 2);
bitmap.Erase(SKColors.Red);
using var image = SKImage.FromBitmap(bitmap);

foreach ((SKEncodedImageFormat format, string contentType) in new[]
{
    (SKEncodedImageFormat.Png, "image/png"),
    (SKEncodedImageFormat.Jpeg, "image/jpeg"),
    (SKEncodedImageFormat.Webp, "image/webp")
})
{
    using var data = image.Encode(format, 90);
    byte[] bytes = data.ToArray();
    Assert(await SupportImages.ValidateAsync(bytes, CancellationToken.None) == contentType,
        $"{format} rasmi qabul qilinishi kerak.");
}

Assert(await SupportImages.ValidateAsync(Array.Empty<byte>(), CancellationToken.None) is null,
    "Bo'sh fayl rad etilishi kerak.");
Assert(await SupportImages.ValidateAsync("rasm emas"u8.ToArray(), CancellationToken.None) is null,
    "Soxta rasm rad etilishi kerak.");
Assert(await SupportImages.ValidateAsync(new byte[SupportImages.MaxBytes + 1], CancellationToken.None) is null,
    "Chegaradan katta fayl rad etilishi kerak.");

using var png = image.Encode(SKEncodedImageFormat.Png, 100);
byte[] original = png.ToArray();
byte[] atLimit = AddPngChunk(original, SupportImages.MaxBytes - original.Length - 12);
Assert(atLimit.Length == SupportImages.MaxBytes, "Rasm aniq 15 MiB bo'lishi kerak.");
Assert(await SupportImages.ValidateAsync(atLimit, CancellationToken.None) == "image/png",
    "Aniq 15 MiB hajmdagi rasm qabul qilinishi kerak.");

Console.WriteLine("Rasm formatlari, mazmuni va hajm chegarasi sinovdan o'tdi.");
string? database = Environment.GetEnvironmentVariable("SUPPORT_TEST_DATABASE");
if (string.IsNullOrWhiteSpace(database))
    Console.WriteLine("Baza sinovi o'tkazilmadi: SUPPORT_TEST_DATABASE ko'rsatilmagan.");
else
    await SupportDatabaseTests.RunAsync(database);

static void Assert(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}

static byte[] AddPngChunk(byte[] png, int dataLength)
{
    byte[] result = new byte[png.Length + dataLength + 12];
    int position = png.Length - 12;
    png.AsSpan(0, position).CopyTo(result);
    System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(result.AsSpan(position, 4), dataLength);
    "tEXt"u8.CopyTo(result.AsSpan(position + 4, 4));
    result.AsSpan(position + 8, dataLength).Fill((byte)'X');
    uint crc = 0xffffffff;
    foreach (byte value in result.AsSpan(position + 4, dataLength + 4))
    {
        crc ^= value;
        for (int bit = 0; bit < 8; bit++)
            crc = (crc >> 1) ^ (0xedb88320u & (uint)-(int)(crc & 1));
    }
    System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(result.AsSpan(position + 8 + dataLength, 4), ~crc);
    png.AsSpan(position).CopyTo(result.AsSpan(position + dataLength + 12));
    return result;
}
