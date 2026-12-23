using SkiaSharp;

namespace SRVIndia.Services
{
    /// <summary>How large an uploaded image is stored, per kind of image.</summary>
    /// <param name="MaxWidth">Longest allowed width in pixels (bigger images are scaled down).</param>
    /// <param name="MaxHeight">Longest allowed height in pixels.</param>
    /// <param name="Quality">WebP quality, 0–100.</param>
    /// <param name="SmallWidth">If set, a phone-sized copy is saved too (file name ends in "_sm.webp").</param>
    public sealed record ImageProfile(int MaxWidth, int MaxHeight, int Quality, int? SmallWidth = null)
    {
        /// <summary>Home page slider: 1920 px wide, plus a 960 px copy for phones.</summary>
        public static readonly ImageProfile Banner = new(1920, 1200, 80, 960);

        /// <summary>Product main and gallery images (shown up to ~600 px, sharp on high-DPI screens).</summary>
        public static readonly ImageProfile Product = new(1200, 1200, 82);
    }

    /// <summary>An upload that was rejected; <see cref="Exception.Message"/> is safe to show to the admin.</summary>
    public sealed class ImageUploadException(string message) : Exception(message);

    /// <summary>
    /// Validates uploaded images and stores them under wwwroot/images/{folder}, optimised for the web:
    /// scaled down to the profile's size, rotated upright (phone photos), metadata removed, saved as WebP.
    /// Animated GIFs are stored unchanged.
    /// </summary>
    public static class ImageUploader
    {
        public const long MaxBytes = 10 * 1024 * 1024; // 10 MB (images are compressed after upload)
        private const long MaxPixels = 60_000_000;     // ~60 MP: protects the server from huge decodes

        private const string LargeSuffix = "_lg.webp";
        private const string SmallSuffix = "_sm.webp";

        private static readonly HashSet<string> AllowedExtensions =
            new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp", ".gif" };

        /// <summary>Returns an error message, or null if the file is acceptable.</summary>
        public static string? Validate(IFormFile? file)
        {
            if (file == null || file.Length == 0) return "Please choose an image.";
            if (file.Length > MaxBytes) return $"\"{file.FileName}\" is larger than {MaxBytes / 1024 / 1024} MB.";
            var ext = Path.GetExtension(file.FileName);
            if (!AllowedExtensions.Contains(ext)) return $"\"{file.FileName}\" is not a supported image (JPG, PNG, WebP or GIF).";
            if (!string.IsNullOrEmpty(file.ContentType) && !file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
                return $"\"{file.FileName}\" is not an image.";
            return null;
        }

        /// <summary>
        /// Optimises and saves a validated file and returns its public URL path, e.g. /images/products/abc_lg.webp.
        /// Throws <see cref="ImageUploadException"/> if the file cannot be read as an image.
        /// </summary>
        public static async Task<string> SaveAsync(IFormFile file, string webRootPath, string folder, ImageProfile profile)
        {
            var dir = Path.Combine(webRootPath, "images", folder);
            Directory.CreateDirectory(dir);
            var id = Guid.NewGuid().ToString("N");

            byte[] bytes;
            using (var ms = new MemoryStream((int)Math.Min(file.Length, MaxBytes)))
            {
                await file.CopyToAsync(ms);
                bytes = ms.ToArray();
            }

            // GIFs may be animated; re-encoding would keep only the first frame.
            if (Path.GetExtension(file.FileName).Equals(".gif", StringComparison.OrdinalIgnoreCase))
            {
                var gifName = id + ".gif";
                await File.WriteAllBytesAsync(Path.Combine(dir, gifName), bytes);
                return $"/images/{folder}/{gifName}";
            }

            var (large, small) = Optimise(bytes, profile, file.FileName);

            var largeName = id + LargeSuffix;
            await File.WriteAllBytesAsync(Path.Combine(dir, largeName), large);
            if (small != null)
            {
                try { await File.WriteAllBytesAsync(Path.Combine(dir, id + SmallSuffix), small); }
                catch { TryDeleteFile(Path.Combine(dir, largeName)); throw; }
            }
            return $"/images/{folder}/{largeName}";
        }

        /// <summary>The phone-sized copy of an uploaded banner, or null if it has none (older uploads).</summary>
        public static string? SmallVariant(string? publicPath) =>
            publicPath != null && publicPath.EndsWith(LargeSuffix, StringComparison.OrdinalIgnoreCase)
                ? publicPath[..^LargeSuffix.Length] + SmallSuffix
                : null;

        /// <summary>Deletes a previously uploaded file (and its phone copy). Only paths inside /images/{folder}/ are touched.</summary>
        public static void TryDelete(string? publicPath, string webRootPath, string folder)
        {
            if (string.IsNullOrWhiteSpace(publicPath)) return;
            var prefix = $"/images/{folder}/";
            if (!publicPath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return;

            foreach (var path in new[] { publicPath, SmallVariant(publicPath) })
            {
                var name = Path.GetFileName(path);
                if (string.IsNullOrEmpty(name)) continue;
                TryDeleteFile(Path.Combine(webRootPath, "images", folder, name));
            }
        }

        private static void TryDeleteFile(string fullPath)
        {
            try { if (File.Exists(fullPath)) File.Delete(fullPath); }
            catch (IOException) { /* best effort */ }
            catch (UnauthorizedAccessException) { /* best effort */ }
        }

        // ------------------------------------------------------------------ image processing

        private static (byte[] Large, byte[]? Small) Optimise(byte[] bytes, ImageProfile profile, string fileName)
        {
            using var data = SKData.CreateCopy(bytes);
            using var codec = SKCodec.Create(data)
                ?? throw new ImageUploadException($"\"{fileName}\" could not be read as an image. Please save it again as JPG or PNG.");

            var info = codec.Info;
            if ((long)info.Width * info.Height > MaxPixels)
                throw new ImageUploadException($"\"{fileName}\" is {info.Width} × {info.Height} pixels, which is too large. Please resize it below 60 megapixels.");

            // Sizes as displayed (a 90°-rotated phone photo swaps width and height).
            var origin = codec.EncodedOrigin;
            var swap = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
            var shownW = swap ? info.Height : info.Width;
            var shownH = swap ? info.Width : info.Height;
            var scale = Math.Min(1f, Math.Min((float)profile.MaxWidth / shownW, (float)profile.MaxHeight / shownH));

            // Let the decoder downscale while decoding where it can (JPEG): much less memory for big photos.
            var decodeSize = codec.GetScaledDimensions(scale);
            if (decodeSize.Width < 1 || decodeSize.Height < 1) decodeSize = info.Size;
            var decodeInfo = new SKImageInfo(decodeSize.Width, decodeSize.Height, SKColorType.Rgba8888,
                info.AlphaType == SKAlphaType.Opaque ? SKAlphaType.Opaque : SKAlphaType.Premul);

            using var decoded = SKBitmap.Decode(codec, decodeInfo) ?? SKBitmap.Decode(codec)
                ?? throw new ImageUploadException($"\"{fileName}\" could not be read as an image. Please save it again as JPG or PNG.");

            // Helpers return their input unchanged when there is nothing to do; dispose only new bitmaps.
            var upright = ApplyOrigin(decoded, origin);
            var largeBmp = FitWithin(upright, profile.MaxWidth, profile.MaxHeight);
            try
            {
                var large = Encode(largeBmp, profile.Quality);

                byte[]? small = null;
                if (profile.SmallWidth is int sw)
                {
                    if (largeBmp.Width <= sw) small = large;
                    else
                    {
                        using var smallBmp = FitWithin(largeBmp, sw, int.MaxValue);
                        small = Encode(smallBmp, profile.Quality - 4);
                    }
                }
                return (large, small);
            }
            finally
            {
                if (!ReferenceEquals(largeBmp, upright)) largeBmp.Dispose();
                if (!ReferenceEquals(upright, decoded)) upright.Dispose();
            }
        }

        /// <summary>Returns a scaled-down copy, or <paramref name="src"/> itself when it already fits.</summary>
        private static SKBitmap FitWithin(SKBitmap src, int maxW, int maxH)
        {
            var scale = Math.Min(1d, Math.Min((double)maxW / src.Width, (double)maxH / src.Height));
            if (scale >= 1d) return src;

            var w = Math.Max(1, (int)Math.Round(src.Width * scale));
            var h = Math.Max(1, (int)Math.Round(src.Height * scale));
            return src.Resize(new SKImageInfo(w, h, src.ColorType, src.AlphaType),
                       new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear))
                   ?? throw new ImageUploadException("The image could not be resized.");
        }

        /// <summary>Rotates/flips a bitmap so it displays upright, per its EXIF orientation. Returns <paramref name="src"/> when already upright.</summary>
        private static SKBitmap ApplyOrigin(SKBitmap src, SKEncodedOrigin origin)
        {
            if (origin is SKEncodedOrigin.TopLeft or SKEncodedOrigin.Default) return src;

            int w = src.Width, h = src.Height;
            var swap = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
            var dst = new SKBitmap(swap ? h : w, swap ? w : h, src.ColorType, src.AlphaType);
            using (var canvas = new SKCanvas(dst))
            {
                switch (origin)
                {
                    case SKEncodedOrigin.TopRight:    canvas.Translate(w, 0); canvas.Scale(-1, 1); break;
                    case SKEncodedOrigin.BottomRight: canvas.Translate(w, h); canvas.RotateDegrees(180); break;
                    case SKEncodedOrigin.BottomLeft:  canvas.Translate(0, h); canvas.Scale(1, -1); break;
                    case SKEncodedOrigin.LeftTop:     canvas.Scale(-1, 1); canvas.RotateDegrees(90); break;
                    case SKEncodedOrigin.RightTop:    canvas.Translate(h, 0); canvas.RotateDegrees(90); break;
                    case SKEncodedOrigin.RightBottom: canvas.Translate(h, w); canvas.Scale(1, -1); canvas.RotateDegrees(90); break;
                    case SKEncodedOrigin.LeftBottom:  canvas.Translate(0, w); canvas.RotateDegrees(270); break;
                }
                canvas.DrawBitmap(src, 0, 0, new SKSamplingOptions(SKFilterMode.Nearest), null);
            }
            return dst;
        }

        private static byte[] Encode(SKBitmap bmp, int quality)
        {
            using var image = SKImage.FromBitmap(bmp);
            using var webp = image.Encode(SKEncodedImageFormat.Webp, Math.Clamp(quality, 40, 100));
            if (webp != null) return webp.ToArray();
            throw new ImageUploadException("The image could not be converted for the website.");
        }
    }
}
