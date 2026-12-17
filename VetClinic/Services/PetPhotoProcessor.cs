using SkiaSharp;

namespace VetClinic.Services;

public static class PetPhotoProcessor
{
    public const int MaxBytes = 5 * 1024 * 1024;

    public static async Task<OperationResult<byte[]>> ProcessAsync(IFormFile file)
    {
        if (file.Length is <= 0 or > MaxBytes)
            return OperationResult<byte[]>.Fail("En fazla 5 MB boyutunda bir fotoğraf seçin.");

        using var input = new MemoryStream();
        await file.CopyToAsync(input);
        input.Position = 0;
        using var codec = SKCodec.Create(input);
        if (codec is null || codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp))
            return OperationResult<byte[]>.Fail("Geçerli bir JPG, PNG veya WebP fotoğrafı seçin.");

        var w = codec.Info.Width;
        var h = codec.Info.Height;
        if ((long)w * h > 20_000_000 || w > 8192 || h > 8192)
            return OperationResult<byte[]>.Fail("Fotoğraf en fazla 20 megapiksel ve her kenarı en fazla 8192 piksel olabilir.");

        using var source = new SKBitmap(w, h, SKColorType.Bgra8888, SKAlphaType.Premul);
        if (codec.GetPixels(source.Info, source.GetPixels()) != SKCodecResult.Success)
            return OperationResult<byte[]>.Fail("Fotoğraf okunamadı. Başka bir dosya seçin.");

        // Telefon kamerasının yönünü uygula. Yalnızca yeniden kodlanan pikseller saklanır.
        var origin = codec.EncodedOrigin;
        var swap = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var scale = Math.Min(1f, 800f / Math.Max(w, h));
        int Size(int value) => Math.Max(1, (int)Math.Round(value * scale));
        using var target = new SKBitmap(Size(swap ? h : w), Size(swap ? w : h));
        using var canvas = new SKCanvas(target);
        canvas.Clear(SKColors.White);
        canvas.Translate(target.Width / 2f, target.Height / 2f);
        canvas.RotateDegrees(origin switch
        {
            SKEncodedOrigin.BottomRight or SKEncodedOrigin.BottomLeft => 180,
            SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom => 90,
            SKEncodedOrigin.LeftBottom or SKEncodedOrigin.LeftTop => -90,
            _ => 0
        });
        var mirror = origin is SKEncodedOrigin.TopRight or SKEncodedOrigin.BottomLeft or SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightBottom;
        canvas.Scale(mirror ? -scale : scale, scale);
        using var image = SKImage.FromBitmap(source);
        canvas.DrawImage(image, -w / 2f, -h / 2f, new SKSamplingOptions(SKFilterMode.Linear));
        using var encoded = target.Encode(SKEncodedImageFormat.Jpeg, 85);
        return OperationResult<byte[]>.Ok(encoded.ToArray());
    }
}
