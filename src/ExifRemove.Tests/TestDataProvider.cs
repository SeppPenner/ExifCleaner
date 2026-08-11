// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TestDataProvider.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   The test data provider class.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace ExifRemove.Tests;

/// <summary>
/// The test data provider class. Creates the images the tests work on, no image is checked into the repository.
/// </summary>
internal static class TestDataProvider
{
    /// <summary>
    /// The metadata query of the exif camera make, ifd tag 271.
    /// </summary>
    public const string CameraMakeQuery = "/app1/ifd/exif:{uint=271}";

    /// <summary>
    /// The camera make that is written into the test images.
    /// </summary>
    public const string CameraMake = "TestCamera";

    /// <summary>
    /// The edge length of the test images in pixels.
    /// </summary>
    public const int ImageSize = 32;

    /// <summary>
    /// Creates an empty directory below the temporary folder for a single test.
    /// </summary>
    /// <returns>The path of the created directory.</returns>
    public static string CreateTemporaryDirectory()
    {
        var directory = Path.Combine(Path.GetTempPath(), "ExifRemoveTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        return directory;
    }

    /// <summary>
    /// Creates an image of the format that belongs to the extension of the file name.
    /// </summary>
    /// <param name="directory">The directory to create the image in.</param>
    /// <param name="fileName">The file name including the extension.</param>
    /// <returns>The full path of the created image.</returns>
    public static string CreateImage(string directory, string fileName)
    {
        var encoder = GetEncoder(Path.GetExtension(fileName));
        encoder.Frames.Add(BitmapFrame.Create(CreateSource()));
        return Save(encoder, directory, fileName);
    }

    /// <summary>
    /// Creates a jpeg image that carries exif data.
    /// </summary>
    /// <param name="directory">The directory to create the image in.</param>
    /// <param name="fileName">The file name including the extension.</param>
    /// <returns>The full path of the created image.</returns>
    public static string CreateJpegWithExifData(string directory, string fileName)
    {
        var metadata = new BitmapMetadata("jpg");
        metadata.SetQuery(CameraMakeQuery, CameraMake);
        var encoder = new JpegBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(CreateSource(), null, metadata, null));
        var path = Save(encoder, directory, fileName);

        // The fixture is only useful if the exif data really made it into the file.
        Assert.AreEqual(CameraMake, ReadCameraMake(path), $"The test image {fileName} carries no exif data.");
        return path;
    }

    /// <summary>
    /// Reads the camera make out of the exif data of an image.
    /// </summary>
    /// <param name="filePath">The full path of the image.</param>
    /// <returns>The camera make or <c>null</c> if the image carries none.</returns>
    public static string? ReadCameraMake(string filePath)
    {
        var frame = ReadFrame(filePath);
        return frame.Metadata is not BitmapMetadata metadata ? null : metadata.GetQuery(CameraMakeQuery) as string;
    }

    /// <summary>
    /// Reads the first frame of an image without keeping the file open.
    /// </summary>
    /// <param name="filePath">The full path of the image.</param>
    /// <returns>The first frame of the image.</returns>
    public static BitmapFrame ReadFrame(string filePath)
    {
        using var stream = File.OpenRead(filePath);
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        return decoder.Frames[0];
    }

    /// <summary>
    /// Creates the pixels every test image is built from.
    /// </summary>
    /// <returns>The image content as <see cref="BitmapSource"/>.</returns>
    private static BitmapSource CreateSource()
    {
        var stride = ImageSize * 4;
        var pixels = new byte[stride * ImageSize];

        for (var index = 0; index < pixels.Length; index++)
        {
            // A gradient, so that a completely wrong image content would stand out.
            pixels[index] = (byte)(index % 256);
        }

        var source = BitmapSource.Create(ImageSize, ImageSize, 96, 96, PixelFormats.Bgr32, null, pixels, stride);
        source.Freeze();
        return source;
    }

    /// <summary>
    /// Gets the encoder that belongs to a file extension.
    /// </summary>
    /// <param name="extension">The file extension including the dot.</param>
    /// <returns>The matching <see cref="BitmapEncoder"/>.</returns>
    private static BitmapEncoder GetEncoder(string extension)
    {
        return extension.ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => new JpegBitmapEncoder(),
            ".png" => new PngBitmapEncoder(),
            ".gif" => new GifBitmapEncoder(),
            ".bmp" => new BmpBitmapEncoder(),
            ".tif" or ".tiff" => new TiffBitmapEncoder(),
            _ => throw new NotSupportedException($"The test data provider cannot write {extension} files.")
        };
    }

    /// <summary>
    /// Saves the encoder content to a file.
    /// </summary>
    /// <param name="encoder">The encoder to save.</param>
    /// <param name="directory">The directory to save to.</param>
    /// <param name="fileName">The file name including the extension.</param>
    /// <returns>The full path of the written file.</returns>
    private static string Save(BitmapEncoder encoder, string directory, string fileName)
    {
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, fileName);

        using (var stream = new FileStream(path, FileMode.Create))
        {
            encoder.Save(stream);
        }

        return path;
    }
}
