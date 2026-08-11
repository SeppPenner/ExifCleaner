// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ExifCleanerTests.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   The exif cleaner tests class.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace ExifRemove.Tests;

/// <summary>
/// The exif cleaner tests class.
/// </summary>
[TestClass]
public class ExifCleanerTests
{
    /// <summary>
    /// The directory of the running test.
    /// </summary>
    private string temporaryDirectory = string.Empty;

    /// <summary>
    /// Creates the directory of the running test.
    /// </summary>
    [TestInitialize]
    public void Initialize()
    {
        this.temporaryDirectory = TestDataProvider.CreateTemporaryDirectory();
    }

    /// <summary>
    /// Deletes the directory of the running test. This also proves that the cleaner keeps no file open,
    /// deleting a locked file would fail here.
    /// </summary>
    [TestCleanup]
    public void Cleanup()
    {
        if (Directory.Exists(this.temporaryDirectory))
        {
            Directory.Delete(this.temporaryDirectory, true);
        }
    }

    /// <summary>
    /// Tests that the cleaned image is written to the output folder.
    /// </summary>
    [TestMethod]
    public void CleaningAnImageWritesTheImageToTheOutputFolder()
    {
        var source = TestDataProvider.CreateJpegWithExifData(this.temporaryDirectory, "Image.jpg");
        var outputPath = Path.Combine(this.temporaryDirectory, "Output");
        Directory.CreateDirectory(outputPath);

        var run = CleanRun.Execute(outputPath, source);

        AssertNoErrors(run);
        Assert.IsTrue(File.Exists(Path.Combine(outputPath, "Image.jpg")), "The cleaned image was not written.");
        Assert.IsTrue(File.Exists(source), "The source image is gone.");
    }

    /// <summary>
    /// Tests that the exif data is removed from the written image.
    /// </summary>
    [TestMethod]
    public void CleaningAnImageRemovesTheExifData()
    {
        var source = TestDataProvider.CreateJpegWithExifData(this.temporaryDirectory, "Image.jpg");
        var outputPath = Path.Combine(this.temporaryDirectory, "Output");

        var run = CleanRun.Execute(outputPath, source);

        AssertNoErrors(run);
        Assert.IsNull(
            TestDataProvider.ReadCameraMake(Path.Combine(outputPath, "Image.jpg")),
            "The cleaned image still carries the exif data.");
    }

    /// <summary>
    /// Tests that an image can be cleaned into the folder it came from. This is the case that failed
    /// before, the source file was still open while it was written.
    /// </summary>
    [TestMethod]
    public void CleaningIntoTheFolderOfTheSourceImageOverwritesTheImage()
    {
        var source = TestDataProvider.CreateJpegWithExifData(this.temporaryDirectory, "Image.jpg");

        var run = CleanRun.Execute(this.temporaryDirectory, source);

        AssertNoErrors(run);
        Assert.IsTrue(File.Exists(source), "The image is gone.");
        Assert.IsNull(TestDataProvider.ReadCameraMake(source), "The image still carries the exif data.");
        Assert.AreEqual(0, Directory.GetFiles(this.temporaryDirectory, "*.tmp").Length, "A temporary file was left over.");
    }

    /// <summary>
    /// Tests that the image content is not changed by the cleaning.
    /// </summary>
    [TestMethod]
    public void CleaningKeepsTheImageSize()
    {
        var source = TestDataProvider.CreateJpegWithExifData(this.temporaryDirectory, "Image.jpg");
        var outputPath = Path.Combine(this.temporaryDirectory, "Output");

        var run = CleanRun.Execute(outputPath, source);

        AssertNoErrors(run);
        var frame = TestDataProvider.ReadFrame(Path.Combine(outputPath, "Image.jpg"));
        Assert.AreEqual(TestDataProvider.ImageSize, frame.PixelWidth);
        Assert.AreEqual(TestDataProvider.ImageSize, frame.PixelHeight);
    }

    /// <summary>
    /// Tests that a file name with a number sign is cleaned. Such a name broke the file uri that was
    /// built before, everything behind the number sign was cut off as the uri fragment.
    /// </summary>
    [TestMethod]
    public void CleaningAFileNameWithANumberSignWorks()
    {
        var source = TestDataProvider.CreateJpegWithExifData(this.temporaryDirectory, "Holiday#1.jpg");
        var outputPath = Path.Combine(this.temporaryDirectory, "Output");

        var run = CleanRun.Execute(outputPath, source);

        AssertNoErrors(run);
        Assert.IsTrue(File.Exists(Path.Combine(outputPath, "Holiday#1.jpg")), "The cleaned image was not written.");
    }

    /// <summary>
    /// Tests that the output folder is created if it does not exist yet.
    /// </summary>
    [TestMethod]
    public void CleaningCreatesTheOutputFolderIfItDoesNotExist()
    {
        var source = TestDataProvider.CreateJpegWithExifData(this.temporaryDirectory, "Image.jpg");
        var outputPath = Path.Combine(this.temporaryDirectory, "New", "Deeper");

        var run = CleanRun.Execute(outputPath, source);

        AssertNoErrors(run);
        Assert.IsTrue(File.Exists(Path.Combine(outputPath, "Image.jpg")), "The cleaned image was not written.");
    }

    /// <summary>
    /// Tests that the progress runs up to 100 percent, one message per image.
    /// </summary>
    [TestMethod]
    public void CleaningReportsTheProgressUpTo100Percent()
    {
        var sources = new[]
        {
            TestDataProvider.CreateJpegWithExifData(this.temporaryDirectory, "Image1.jpg"),
            TestDataProvider.CreateJpegWithExifData(this.temporaryDirectory, "Image2.jpg"),
            TestDataProvider.CreateJpegWithExifData(this.temporaryDirectory, "Image3.jpg")
        };
        var outputPath = Path.Combine(this.temporaryDirectory, "Output");

        var run = CleanRun.Execute(outputPath, sources);

        AssertNoErrors(run);
        var progressMessages = run.GetProgressMessages(sources.Length);
        Assert.AreEqual(sources.Length, progressMessages.Count, "Not one progress message per image.");
        CollectionAssert.Contains(progressMessages.ToArray(), "33 %", "The first image reported the wrong progress.");
        CollectionAssert.Contains(progressMessages.ToArray(), "67 %", "The second image reported the wrong progress.");
        CollectionAssert.Contains(progressMessages.ToArray(), "100 %", "The last image did not report 100 percent.");
    }

    /// <summary>
    /// Tests that every supported format is written.
    /// </summary>
    /// <param name="extension">The file extension to test.</param>
    [TestMethod]
    [DataRow(".jpg")]
    [DataRow(".jpeg")]
    [DataRow(".png")]
    [DataRow(".gif")]
    [DataRow(".bmp")]
    [DataRow(".tif")]
    [DataRow(".tiff")]
    public void CleaningWritesEverySupportedFormat(string extension)
    {
        var source = TestDataProvider.CreateImage(this.temporaryDirectory, "Image" + extension);
        var outputPath = Path.Combine(this.temporaryDirectory, "Output");

        var run = CleanRun.Execute(outputPath, source);

        AssertNoErrors(run);
        var target = Path.Combine(outputPath, "Image" + extension);
        Assert.IsTrue(File.Exists(target), $"No {extension} file was written.");
        Assert.AreEqual(TestDataProvider.ImageSize, TestDataProvider.ReadFrame(target).PixelWidth);
    }

    /// <summary>
    /// Tests that a file without a supported extension is reported and does not stop the run.
    /// </summary>
    [TestMethod]
    public void CleaningAnUnsupportedFileReportsTheError()
    {
        var supported = TestDataProvider.CreateJpegWithExifData(this.temporaryDirectory, "Image.jpg");
        var unsupported = Path.Combine(this.temporaryDirectory, "Document.txt");
        File.WriteAllText(unsupported, "no image at all");
        var outputPath = Path.Combine(this.temporaryDirectory, "Output");

        var run = CleanRun.Execute(outputPath, unsupported, supported);

        Assert.AreEqual(1, run.Errors.Count, "The unsupported file was not reported.");
        StringAssert.Contains(run.Errors[0], ".txt", "The message does not name the extension.");
        Assert.IsTrue(File.Exists(Path.Combine(outputPath, "Image.jpg")), "The run stopped at the unsupported file.");
        StringAssert.Contains(run.CompletedMessage, "1 image(s) failed", "The failure is missing in the final message.");
    }

    /// <summary>
    /// Tests that a broken image leaves the source file alone. The cleaned image is written next to the
    /// target and moved over it afterwards, so a failure cannot truncate the source.
    /// </summary>
    [TestMethod]
    public void ABrokenImageDoesNotDestroyTheSourceFile()
    {
        var broken = Path.Combine(this.temporaryDirectory, "Broken.jpg");
        File.WriteAllText(broken, "this is not a jpeg");

        var run = CleanRun.Execute(this.temporaryDirectory, broken);

        Assert.AreEqual(1, run.Errors.Count, "The broken image was not reported.");
        Assert.AreEqual("this is not a jpeg", File.ReadAllText(broken), "The source file was destroyed.");
        Assert.AreEqual(0, Directory.GetFiles(this.temporaryDirectory, "*.tmp").Length, "A temporary file was left over.");
    }

    /// <summary>
    /// Tests that a run without any image completes instead of hanging.
    /// </summary>
    [TestMethod]
    public void CleaningAnEmptyListCompletes()
    {
        var run = CleanRun.Execute(Path.Combine(this.temporaryDirectory, "Output"));

        AssertNoErrors(run);
        StringAssert.Contains(run.CompletedMessage, "0 image(s)", "The final message does not name the number of images.");
    }

    /// <summary>
    /// Asserts that the run reported no exception.
    /// </summary>
    /// <param name="run">The finished run.</param>
    private static void AssertNoErrors(CleanRun run)
    {
        Assert.AreEqual(0, run.Errors.Count, string.Join(Environment.NewLine, run.Errors));
    }
}
