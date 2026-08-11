// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ExifRemover.xaml.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   The exif remover form.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace ExifRemove.Gui;

/// <summary>
/// The exif remover form.
/// </summary>
public partial class ExifRemover
{
    /// <summary>
    /// The exif items.
    /// </summary>
    private readonly ObservableCollection<ExifItem> exifItems = new();

    /// <summary>
    /// The exif cleaner.
    /// </summary>
    private IExifCleaner? cleaner;

    /// <summary>
    /// Initializes a new instance of the <see cref="ExifRemover"/> class.
    /// </summary>
    public ExifRemover()
    {
        var version = Assembly.GetExecutingAssembly().GetName().Version;
        this.Title = "ExifRemover " + version;
        this.InitializeComponent();
    }

    /// <summary>
    /// Handles the exception thrown event.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The event args.</param>
    private void HandleExceptionThrown(object sender, ExceptionThrownEventArgs e)
    {
        // The event is raised on the worker thread of the cleaner.
        this.Dispatcher.Invoke(
            () => MessageBox.Show(e.Message, "Exif remover", MessageBoxButton.OK, MessageBoxImage.Error));
    }

    /// <summary>
    /// Initializes the handlers.
    /// </summary>
    private void InitializeHandlers()
    {
        if (this.cleaner is null)
        {
            return;
        }

        this.cleaner.ExifCleanCompleted += this.HandleCleanCompleted!;
        this.cleaner.ExifCleanProgress += this.HandleCleanProcess!;
        this.cleaner.ExceptionThrown += this.HandleExceptionThrown!;
    }

    /// <summary>
    /// Handles the button to select images.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The event args.</param>
    private void ButtonSelectImages(object sender, RoutedEventArgs e)
    {
        var openFileDialog = new OpenFileDialog
        {
            Filter = "All images|*.jpg;*.jpeg;*.png;*.gif;*.bmp;*.tif;*.tiff|Jp(e)g images|*.jpg;*.jpeg|Png images|*.png|Gif images|*.gif|Bmp images|*.bmp|Tif(f) images|*.tif;*.tiff",
            Multiselect = true
        };

        var isDialogShown = openFileDialog.ShowDialog();

        if (isDialogShown == null || isDialogShown == false)
        {
            return;
        }

        if (openFileDialog.FileNames.Length > 0)
        {
            this.AddImagesToList(openFileDialog.FileNames);
            this.BtnClearList.IsEnabled = true;
            this.CheckCleanExifEnabled();
        }
        else
        {
            MessageBox.Show("Please select at least one image", "Exif remover", MessageBoxButton.OK, MessageBoxImage.Exclamation);
        }
    }

    /// <summary>
    /// Adds the images to the list.
    /// </summary>
    /// <param name="fileNames">The file names.</param>
    private void AddImagesToList(string[] fileNames)
    {
        if (fileNames == null)
        {
            throw new ArgumentNullException(nameof(fileNames));
        }

        // A second selection adds to the list, the list is emptied by the clear list button only.
        var knownFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var exifItem in this.exifItems)
        {
            knownFiles.Add(exifItem.FullPath);
        }

        foreach (var file in fileNames)
        {
            if (!knownFiles.Add(file))
            {
                continue;
            }

            this.exifItems.Add(
                new ExifItem(
                    Path.GetExtension(file),
                    Path.GetFileNameWithoutExtension(file),
                    Path.GetDirectoryName(file) ?? string.Empty,
                    file));
        }

        this.ExifItemsView.ItemsSource = this.exifItems;
    }

    /// <summary>
    /// Handles the button click to select a folder.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The event args.</param>
    private void ButtonSelectFolder(object sender, RoutedEventArgs e)
    {
        var openFolderDialog = new OpenFolderDialog
        {
            Multiselect = false
        };

        // The folder of the first selected image is the most likely starting point.
        if (this.exifItems.Count > 0 && Directory.Exists(this.exifItems[0].FilePath))
        {
            openFolderDialog.InitialDirectory = this.exifItems[0].FilePath;
        }

        var isDialogShown = openFolderDialog.ShowDialog();

        if (isDialogShown == null || isDialogShown == false)
        {
            return;
        }

        this.TextBoxOutput.Text = openFolderDialog.FolderName;
        this.CheckCleanExifEnabled();
    }

    /// <summary>
    /// Handles the button click to clear the list.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The event args.</param>
    private void ButtonClearList(object sender, RoutedEventArgs e)
    {
        this.exifItems.Clear();
        this.BtnClearList.IsEnabled = false;
        this.CheckCleanExifEnabled();
    }

    /// <summary>
    /// Checks whether the clean exif button is enabled or not.
    /// </summary>
    private void CheckCleanExifEnabled()
    {
        if (this.exifItems != null && this.exifItems.Count > 0 && !string.IsNullOrEmpty(this.TextBoxOutput.Text))
        {
            this.ButtonExifClean.IsEnabled = true;
        }
        else
        {
            this.ButtonExifClean.IsEnabled = false;
        }
    }

    /// <summary>
    /// Handles the button click to clean the images.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The event args.</param>
    private void ButtonCleanExif(object sender, RoutedEventArgs e)
    {
        if (this.exifItems.Count <= 0)
        {
            MessageBox.Show("Please select at least one image", "Exif remover", MessageBoxButton.OK, MessageBoxImage.Exclamation);
            return;
        }

        if (string.IsNullOrEmpty(this.TextBoxOutput.Text))
        {
            MessageBox.Show("Please select the output folder", "Exif remover", MessageBoxButton.OK, MessageBoxImage.Exclamation);
            return;
        }

        this.SetHandlerAndStart();
    }

    /// <summary>
    /// Sets the handler and starts the cleaner.
    /// </summary>
    private void SetHandlerAndStart()
    {
        this.cleaner = new ExifCleaner(this.TextBoxOutput.Text, this.exifItems);
        this.InitializeHandlers();
        this.SetGuiToStart();
        this.cleaner.Start();
    }

    /// <summary>
    /// Disables the UI while the cleaner is running.
    /// </summary>
    private void SetGuiToStart()
    {
        this.BtnSelectImages.IsEnabled = false;
        this.BtnSelectFolder.IsEnabled = false;
        this.ButtonExifClean.IsEnabled = false;
        this.BtnClearList.IsEnabled = false;
    }

    /// <summary>
    /// Handles the clean completed event.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The event args.</param>
    private void HandleCleanCompleted(object sender, ExifCleanCompletedEventArgs e)
    {
        this.exifItems.Clear();
        this.SetGuiToStop();
        MessageBox.Show(e.Message, "Exif remover", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    /// <summary>
    /// Handles the clean process event.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The event args.</param>
    private void HandleCleanProcess(object sender, ExifCleanProgressEventArgs e)
    {
        this.TextBoxFinished.Text = e.Message;
    }

    /// <summary>
    /// Stops the actions enables the UI.
    /// </summary>
    private void SetGuiToStop()
    {
        this.BtnSelectImages.IsEnabled = true;
        this.BtnSelectFolder.IsEnabled = true;
        this.ButtonExifClean.IsEnabled = false;
        this.BtnClearList.IsEnabled = false;
    }
}
