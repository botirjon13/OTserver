using SkiaSharp;

internal static class SupportImages
{
    public const int MaxBytes = 15 * 1024 * 1024;
    private const long MaxPixels = 40_000_000;
    private static readonly SemaphoreSlim DecodeSlots = new(2, 2);

    public static async Task<string?> ValidateAsync(byte[] bytes, CancellationToken cancellationToken)
    {
        if (bytes.Length is 0 or > MaxBytes)
            return null;
        if (!await DecodeSlots.WaitAsync(TimeSpan.FromSeconds(5), cancellationToken))
            throw new InvalidOperationException("Rasmlarni tekshirish band. Keyinroq qayta urinib ko'ring.");
        try
        {
            using var stream = new MemoryStream(bytes, writable: false);
            using SKCodec? codec = SKCodec.Create(stream);
            if (codec is null || codec.Info.Width <= 0 || codec.Info.Height <= 0 ||
                (long)codec.Info.Width * codec.Info.Height > MaxPixels || codec.FrameCount > 1)
                return null;
            string? type = codec.EncodedFormat switch
            {
                SKEncodedImageFormat.Png => "image/png",
                SKEncodedImageFormat.Jpeg => "image/jpeg",
                SKEncodedImageFormat.Webp => "image/webp",
                _ => null
            };
            if (type is null)
                return null;
            using var bitmap = new SKBitmap(codec.Info.Width, codec.Info.Height);
            if (bitmap.GetPixels() == IntPtr.Zero)
                throw new InvalidOperationException("Rasmni tekshirish uchun xotira yetarli emas.");
            return codec.GetPixels(bitmap.Info, bitmap.GetPixels()) == SKCodecResult.Success ? type : null;
        }
        finally
        {
            DecodeSlots.Release();
        }
    }
}
