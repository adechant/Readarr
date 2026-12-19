using System;
using System.IO;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using SkiaSharp;

namespace NzbDrone.Core.MediaCover
{
    public interface IImageResizer
    {
        void Resize(string source, string destination, int height);
    }

    public class ImageResizer : IImageResizer
    {
        private readonly IDiskProvider _diskProvider;
        private readonly bool _enabled;

        public ImageResizer(IDiskProvider diskProvider, IPlatformInfo platformInfo)
        {
            _diskProvider = diskProvider;

            _enabled = true;
        }

        public void Resize(string source, string destination, int height)
        {
            if (!_enabled)
            {
                return;
            }

            try
            {
                using var input = SKBitmap.Decode(source);
                if (input == null)
                {
                    throw new InvalidOperationException($"Unable to decode image '{source}'.");
                }

                var width = Math.Max(1, (int)Math.Round((double)input.Width * height / input.Height));
                var info = new SKImageInfo(width, height);
                using var resized = input.Resize(info, new SKSamplingOptions(SKCubicResampler.Mitchell));
                if (resized == null)
                {
                    throw new InvalidOperationException($"Unable to resize image '{source}'.");
                }

                using var image = SKImage.FromBitmap(resized);
                var (format, quality) = GetFormatAndQuality(destination);
                using var data = image.Encode(format, quality);
                if (data == null)
                {
                    throw new InvalidOperationException($"Unable to encode image '{destination}'.");
                }

                using var stream = File.Create(destination);
                data.SaveTo(stream);
            }
            catch
            {
                if (_diskProvider.FileExists(destination))
                {
                    _diskProvider.DeleteFile(destination);
                }

                throw;
            }
        }

        private static (SKEncodedImageFormat Format, int Quality) GetFormatAndQuality(string destination)
        {
            // Thumbnails don't need super high quality
            return Path.GetExtension(destination)?.ToLowerInvariant() switch
            {
                ".png" => (SKEncodedImageFormat.Png, 100),
                ".webp" => (SKEncodedImageFormat.Webp, 92),
                ".gif" => (SKEncodedImageFormat.Gif, 100),
                ".bmp" => (SKEncodedImageFormat.Bmp, 100),
                _ => (SKEncodedImageFormat.Jpeg, 92),
            };
        }
    }
}
