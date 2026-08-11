// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ExifCleaner.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   The exif cleaner class.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace ExifRemove.Implementation;

/// <inheritdoc cref="IExifCleaner"/>
/// <summary>
/// The exif cleaner class.
/// </summary>
/// <seealso cref="IExifCleaner"/>
public class ExifCleaner : IExifCleaner
{
    /// <summary>
    /// The background worker.
    /// </summary>
    private readonly BackgroundWorker backgroundWorker = new() { WorkerReportsProgress = true };

    /// <summary>
    /// The exif items.
    /// </summary>
    private readonly ObservableCollection<ExifItem> exifItems = new();

    /// <summary>
    /// The output path.
    /// </summary>
    private readonly string outputPath = string.Empty;

    /// <summary>
    /// The number of images that were cleaned successfully.
    /// </summary>
    private int cleanedCount;

    /// <summary>
    /// The number of images that could not be cleaned.
    /// </summary>
    private int failedCount;

    /// <summary>
    /// Initializes a new instance of the <see cref="ExifCleaner"/> class.
    /// </summary>
    /// <param name="outputPath">The output path.</param>
    /// <param name="exifItems">The exif items.</param>
    public ExifCleaner(string outputPath, ObservableCollection<ExifItem> exifItems)
    {
        this.outputPath = outputPath;
        this.exifItems = exifItems;
    }

    /// <inheritdoc cref="IExifCleaner"/>
    /// <summary>
    /// The exif clean completed event handler.
    /// </summary>
    /// <seealso cref="IExifCleaner"/>
    public event EventHandler<ExifCleanCompletedEventArgs>? ExifCleanCompleted;

    /// <inheritdoc cref="IExifCleaner"/>
    /// <summary>
    /// The exif clean progress event handler.
    /// </summary>
    /// <seealso cref="IExifCleaner"/>
    public event EventHandler<ExifCleanProgressEventArgs>? ExifCleanProgress;

    /// <inheritdoc cref="IExifCleaner"/>
    /// <summary>
    /// The exception thrown event handler.
    /// </summary>
    /// <seealso cref="IExifCleaner"/>
    public event EventHandler<ExceptionThrownEventArgs>? ExceptionThrown;

    /// <inheritdoc cref="IExifCleaner"/>
    /// <summary>
    /// The start method.
    /// </summary>
    /// <seealso cref="IExifCleaner"/>
    public void Start()
    {
        this.InitializeAndRunBackgroundWorker();
    }

    /// <summary>
    /// Gets the <see cref="BitmapEncoder"/> from the <see cref="ExifItem"/>.
    /// </summary>
    /// <param name="item">The exif item.</param>
    /// <returns>A new <see cref="BitmapEncoder"/>.</returns>
    private static BitmapEncoder? GetEncoderFromItem(ExifItem item)
    {
        var extension = item.Extension.ToLowerInvariant();
        BitmapEncoder? bitmapEncoder = null;

        if (extension.Equals(".jpeg") || extension.Equals(".jpg"))
        {
            bitmapEncoder = new JpegBitmapEncoder();
        }

        if (extension.Equals(".png"))
        {
            // No palette here, png is written with the pixel format of the frame. A palette that does not
            // match that format lets BitmapEncoder.Save throw a NotSupportedException.
            bitmapEncoder = new PngBitmapEncoder();
        }

        if (extension.Equals(".gif"))
        {
            bitmapEncoder = new GifBitmapEncoder { Palette = BitmapPalettes.WebPaletteTransparent };
        }

        if (extension.Equals(".bmp"))
        {
            bitmapEncoder = new BmpBitmapEncoder();
        }

        if (extension.Equals(".tif") || extension.Equals(".tiff"))
        {
            bitmapEncoder = new TiffBitmapEncoder();
        }

        return bitmapEncoder;
    }

    /// <summary>
    /// Loads the image without keeping the file open.
    /// </summary>
    /// <param name="fullPath">The full path of the image.</param>
    /// <returns>The loaded image as <see cref="BitmapImage"/>.</returns>
    private static BitmapImage LoadImage(string fullPath)
    {
        var image = new BitmapImage();

        // The stream is read completely while it is open, so the file is released again right away.
        // Without this the source file stays locked and cannot be overwritten.
        using (var inputStream = File.OpenRead(fullPath))
        {
            image.BeginInit();
            image.StreamSource = inputStream;
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.EndInit();
        }

        image.Freeze();
        return image;
    }

    /// <summary>
    /// Initializes and runs the background worker.
    /// </summary>
    private void InitializeAndRunBackgroundWorker()
    {
        this.backgroundWorker.DoWork += this.BackgroundWork!;
        this.backgroundWorker.ProgressChanged += this.BackgroundProgressChanged!;
        this.backgroundWorker.RunWorkerCompleted += this.BackgroundRunWorkerCompleted!;
        this.backgroundWorker.RunWorkerAsync();
    }

    /// <summary>
    /// Handles the background work.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The event args.</param>
    private void BackgroundWork(object sender, DoWorkEventArgs e)
    {
        var worker = (BackgroundWorker)sender;
        double num = this.exifItems.Count;
        double counter = 0;
        this.cleanedCount = 0;
        this.failedCount = 0;

        foreach (var item in this.exifItems)
        {
            try
            {
                this.SavePurgedImage(item);
                this.cleanedCount++;
            }
            catch (Exception ex)
            {
                this.failedCount++;
                this.ExceptionThrown?.Invoke(
                    this,
                    new ExceptionThrownEventArgs($"{ex.Message}{Environment.NewLine}{Environment.NewLine}{ex.StackTrace}"));
            }

            var percentage = Convert.ToInt32(++counter / num * 100);
            worker.ReportProgress(percentage > 100 ? 100 : percentage);
        }
    }

    /// <summary>
    /// Handles the progress changed event.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The event args.</param>
    private void BackgroundProgressChanged(object sender, ProgressChangedEventArgs e)
    {
        this.ExifCleanProgress?.Invoke(this, new ExifCleanProgressEventArgs(e.ProgressPercentage + " %"));
    }

    /// <summary>
    /// Handles the background worker completed event.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The event args.</param>
    private void BackgroundRunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
    {
        var message = this.failedCount == 0
            ? $"All exif data removed and saved ({this.cleanedCount} image(s))"
            : $"Exif data removed and saved for {this.cleanedCount} image(s), {this.failedCount} image(s) failed";
        this.ExifCleanCompleted?.Invoke(this, new ExifCleanCompletedEventArgs(message));
    }

    /// <summary>
    /// Saves the purged image.
    /// </summary>
    /// <param name="item">The exif item.</param>
    private void SavePurgedImage(ExifItem item)
    {
        var bitmapEncoder = GetEncoderFromItem(item);

        if (bitmapEncoder is null)
        {
            throw new InvalidOperationException($"There is no encoder for the file extension {item.Extension}.");
        }

        // BitmapFrame.Create(BitmapSource) builds a frame without metadata, that is what drops the exif data.
        var source = LoadImage(item.FullPath);
        bitmapEncoder.Frames.Add(BitmapFrame.Create(source));

        Directory.CreateDirectory(this.outputPath);
        var path = Path.Combine(this.outputPath, item.Name + item.Extension);

        // Written next to the target first, so that the source image survives a failed run
        // when the output folder is the folder the image came from.
        var temporaryPath = path + ".tmp";

        using (var fileStream = new FileStream(temporaryPath, FileMode.Create))
        {
            bitmapEncoder.Save(fileStream);
        }

        File.Move(temporaryPath, path, true);
    }
}
