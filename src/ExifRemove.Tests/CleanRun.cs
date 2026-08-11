// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CleanRun.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   The clean run class.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace ExifRemove.Tests;

/// <summary>
/// The clean run class. Runs the <see cref="ExifCleaner"/> and collects everything it reports.
/// </summary>
internal sealed class CleanRun
{
    /// <summary>
    /// The time a single run may take.
    /// </summary>
    private static readonly TimeSpan RunTimeout = TimeSpan.FromSeconds(30);

    /// <summary>
    /// The time the progress messages may need after the completed event.
    /// </summary>
    private static readonly TimeSpan ProgressTimeout = TimeSpan.FromSeconds(5);

    /// <summary>
    /// The progress messages.
    /// </summary>
    private readonly ConcurrentQueue<string> progressMessages = new();

    /// <summary>
    /// The messages of the exception thrown event.
    /// </summary>
    private readonly ConcurrentQueue<string> errorMessages = new();

    /// <summary>
    /// The handle that is set when the completed event was raised.
    /// </summary>
    private readonly ManualResetEventSlim completedHandle = new(false);

    /// <summary>
    /// Gets the message of the completed event.
    /// </summary>
    public string CompletedMessage { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the messages of the exception thrown event.
    /// </summary>
    public IReadOnlyList<string> Errors => [.. this.errorMessages];

    /// <summary>
    /// Runs the cleaner over the given files and waits for the completed event.
    /// </summary>
    /// <param name="outputPath">The output path.</param>
    /// <param name="filePaths">The full paths of the images to clean.</param>
    /// <returns>The finished <see cref="CleanRun"/>.</returns>
    public static CleanRun Execute(string outputPath, params string[] filePaths)
    {
        var run = new CleanRun();
        var exifItems = new ObservableCollection<ExifItem>();

        foreach (var filePath in filePaths)
        {
            exifItems.Add(
                new ExifItem(
                    Path.GetExtension(filePath),
                    Path.GetFileNameWithoutExtension(filePath),
                    Path.GetDirectoryName(filePath) ?? string.Empty,
                    filePath));
        }

        var cleaner = new ExifCleaner(outputPath, exifItems);
        cleaner.ExifCleanCompleted += run.HandleCompleted;
        cleaner.ExifCleanProgress += run.HandleProgress;
        cleaner.ExceptionThrown += run.HandleException;
        cleaner.Start();

        if (!run.completedHandle.Wait(RunTimeout))
        {
            Assert.Fail("The cleaner did not raise the completed event in time.");
        }

        return run;
    }

    /// <summary>
    /// Gets the progress messages. The progress events and the completed event are delivered
    /// independently of each other, so the expected number of messages is waited for.
    /// </summary>
    /// <param name="expectedCount">The number of messages that is expected.</param>
    /// <returns>The progress messages.</returns>
    public IReadOnlyList<string> GetProgressMessages(int expectedCount)
    {
        var deadline = DateTime.UtcNow + ProgressTimeout;

        while (this.progressMessages.Count < expectedCount && DateTime.UtcNow < deadline)
        {
            Thread.Sleep(10);
        }

        return [.. this.progressMessages];
    }

    /// <summary>
    /// Handles the completed event.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The event args.</param>
    private void HandleCompleted(object? sender, ExifCleanCompletedEventArgs e)
    {
        this.CompletedMessage = e.Message;
        this.completedHandle.Set();
    }

    /// <summary>
    /// Handles the progress event.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The event args.</param>
    private void HandleProgress(object? sender, ExifCleanProgressEventArgs e)
    {
        this.progressMessages.Enqueue(e.Message);
    }

    /// <summary>
    /// Handles the exception thrown event.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The event args.</param>
    private void HandleException(object? sender, ExceptionThrownEventArgs e)
    {
        this.errorMessages.Enqueue(e.Message);
    }
}
