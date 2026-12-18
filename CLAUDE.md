# Project rules for Claude

## What this is

ExifCleaner is a small WPF desktop application that copies images without their exif data. The user
picks images, picks an output folder, and gets the same images written again with the metadata
dropped. There is no exif parser in this repository, the whole cleaning is one detail of the WPF
imaging stack, see "Known quirks". The repository is **not** published as a NuGet package: no
`GeneratePackageOnBuild`, no push script. What ships is the Inno Setup installer
`Setup/ExifRemove-Setup.exe`.

Five names for the same thing, all of them are correct where they stand:

- `ExifCleaner` is the repository and the GitHub project.
- `ExifRemove` is the solution, the project, the assembly, the root namespace and the installer.
- `ExifRemover` is the window class (`Gui/ExifRemover.xaml`) and the window title.
- `ExifCleaner` is also the class that does the work (`Implementation/ExifCleaner.cs`).
- `ExifItem` is one image in the list.

One solution `src/ExifRemove.sln` with exactly two projects:

- `src/ExifRemove/ExifRemove.csproj`, `OutputType` `WinExe`, `UseWPF`, the application.
- `src/ExifRemove.Tests/ExifRemove.Tests.csproj`, MSTest, added in version 1.0.8.0.

Layout inside `src/ExifRemove`:

- `App.xaml` plus `App.xaml.cs`: nothing but `StartupUri="Gui/ExifRemover.xaml"`, the class is empty.
- `Gui/ExifRemover.xaml` plus `Gui/ExifRemover.xaml.cs`: the only window. Four buttons (select images,
  select output folder, clean exif data, clear list), a `ListView` and two read only text boxes. There
  is no view model and no binding besides the `ItemsSource` of the list, the code behind touches the
  controls directly. Keep new UI logic in that shape.
- `Implementation/ExifCleaner.cs` plus `Interfaces/IExifCleaner.cs`: the worker. `Start` runs a
  `BackgroundWorker` over the items, `SavePurgedImage` does one image, `GetEncoderFromItem` maps the
  extension to a `BitmapEncoder`, `LoadImage` reads the source.
- `Events/`: `ExifCleanCompletedEventArgs`, `ExifCleanProgressEventArgs` and
  `ExceptionThrownEventArgs`, all three carry nothing but a `Message`. The cleaner reports everything
  through them, it never shows UI itself.
- `Models/ExifItem.cs`: one image, `Name` (without extension), `Extension` (with the dot), `FilePath`
  (the folder) and `FullPath`. The output file name is built from `Name` and `Extension` again.
- `GlobalUsings.cs`: all usings of the project.

Layout inside `src/ExifRemove.Tests`:

- `ExifCleanerTests.cs`: the output folder, the removed exif data, cleaning into the folder of the
  source image, the image size, a file name with a number sign, a missing output folder, the
  progress, every supported format, an unsupported file, a broken image and an empty list.
- `CleanRun.cs`: runs the cleaner and collects the three events. The completed event is awaited with
  a `ManualResetEventSlim`, the progress messages are awaited separately, because progress and
  completed are delivered independently of each other.
- `TestDataProvider.cs`: writes the test images. No image is checked into the repository, every
  fixture is created at runtime, including the jpeg that carries the exif data the tests look for.
- `GlobalUsings.cs`: all usings of the test project.

Repository root: `README.md` (the only user documentation, with a usage sample), `Changelog.md`,
`License.txt` (MIT), `Screenshot.PNG`, `.gitattributes`, `.gitignore` and the `Setup` folder. There
is no `Updating.md` and no `HowToUse.md`.

## Build

```powershell
dotnet build src/ExifRemove.sln -c Release
```

```powershell
dotnet test src/ExifRemove.sln -c Release
```

- Single target framework `net11.0-windows` in both projects, no multi-targeting.
  `RuntimeIdentifiers` is `win-x64`, the application is Windows only by nature (WPF).
- All build properties live directly in the two `.csproj` files and are duplicated there. There is
  **no** `Directory.Build.props` in this repository.
- `TreatWarningsAsErrors` is enabled in both projects, so every warning breaks the build, NuGet
  warnings (`NU****`) from restore included. A clean build reports zero warnings, keep it that way.
- `NU1803` (HTTP source usage during restore) is the one warning suppressed via `NoWarn`. Fix
  warnings instead of extending that list. `NuGetAudit` and `NuGetAuditMode=all` are on, so a
  vulnerable transitive package fails the build too.
- Versions come from GitVersion.MsBuild out of the git tags, for example `1.0.8-1` for the first
  commit after tag `1.0.8`. Never edit a version property or an assembly version by hand. The window
  title shows the assembly version, so the running application tells which build it is.
- Restore needs nuget.org. If a private feed is configured globally on the machine and answers 404
  for public packages, restore fails with `NU1301`. Then build with an explicit source:
  `dotnet build src/ExifRemove.sln --source https://api.nuget.org/v3/index.json`.
- Tests are MSTest in the single test project `src/ExifRemove.Tests`, which follows the same package
  set as the sibling repositories: `Microsoft.NET.Test.Sdk`, `MSTest.TestAdapter`,
  `MSTest.TestFramework`, `coverlet.collector` and `GitVersion.MsBuild`. `dotnet test` runs 17 tests,
  they need no network and no fixture outside the repository. Each test writes into its own directory
  below `Path.GetTempPath()` and deletes it afterwards, which also proves that the cleaner keeps no
  file open. Never claim a test run happened without running it.
- Beyond the tests, a behaviour change in the window is verified by starting the application. The
  dialogs are shell windows, they are visible with `EnumWindows` but not as children of the UI
  Automation root element, so a check that a dialog opened goes through `EnumWindows` and the window
  title (`Öffnen` for the images, `Ordner auswählen` for the output folder).

## Code conventions

Follow the surrounding code, it is consistent throughout every file:

- File header comment block with `<copyright file="..." company="Hämmer Electronics">` and a
  `<summary>`, then the file-scoped namespace.
- XML doc comments on every type and every member, private members included, no exceptions.
  Implementations of an interface member additionally carry `<inheritdoc cref="..."/>` and
  `<seealso cref="..."/>` pointing at that interface.
- `Nullable`, `ImplicitUsings` and `LangVersion latest` are enabled.
- New `using` directives go into the `GlobalUsings.cs` of the respective project, inside the
  existing `#pragma warning disable IDE0065` block, never at the top of a file. The editorconfig
  requires usings inside the namespace (`csharp_using_directive_placement=inside_namespace:warning`),
  which global usings cannot satisfy, that is what the pragma is for. Do not add other pragmas. The
  comment text in that block is German because Visual Studio generated it, leave it alone.
- Fields, properties, methods and events are always accessed with `this.` qualification
  (`dotnet_style_qualification_for_*` at severity `warning`).
- `src/.editorconfig` also enforces braces everywhere, no multiple blank lines, four spaces, CRLF,
  UTF-8, file scoped namespaces, `System` usings sorted first and `IDE0005` as warning. Analyzer
  warnings are fixed, not silenced.
- The event handlers of the window are wired in XAML (`Click="ButtonSelectImages"`), the handlers of
  the cleaner are wired in `InitializeHandlers` with the `!` null forgiving operator, because the
  interface declares the events without the nullable annotation.

## Known quirks

Do not silently "clean up" these, they are existing behaviour:

- **There is no exif code.** `BitmapFrame.Create(BitmapSource)` builds a frame without metadata,
  thumbnail and color context. Encoding that frame writes an image without exif data. That single
  call is the whole feature. Anything that hands a `BitmapFrame` of the source to the encoder instead
  would copy the metadata straight back into the file.
- **The source image must not stay open.** `LoadImage` reads through a `FileStream` with
  `BitmapCacheOption.OnLoad` and freezes the result. `new BitmapImage(new Uri(path))` looks shorter
  and is wrong twice: the file stays locked, so cleaning into the folder the image came from fails
  with "The process cannot access the file", and `"file://" + path` turns a `#` in the file name into
  a uri fragment, so `Holiday#1.jpg` is looked up as `Holiday`.
- **The image is written to `<target>.tmp` and moved over the target.** `File.Move(..., true)` is the
  last step. Without it a failed encode truncates the source image when the output folder is the
  folder of the source image.
- **The png encoder gets no palette.** `new PngBitmapEncoder { Palette = BitmapPalettes.WebPaletteTransparent }`
  makes `BitmapEncoder.Save` throw `NotSupportedException` for the 32 bit frames the decoder
  produces, png files were not written at all up to version 1.0.7.0. The gif encoder keeps that
  palette, gif is written through a palette anyway and it works.
- **Only the extension decides the format.** `GetEncoderFromItem` switches over the extension of the
  file name, the content is never sniffed. A png named `.jpg` is decoded as png and written as jpeg.
- **Same name means one file.** The output file is `Name + Extension` inside the output folder, so
  two images of the same name from two folders overwrite each other, the second one wins.
- **The cleaner runs on a `BackgroundWorker`.** All three events are raised on the worker thread,
  `ExifCleanProgress` and the completed event go through the `AsyncOperation` of the worker. The
  window marshals them with `this.Dispatcher.Invoke`, and the tests wait on handles instead of
  assuming an order. Never touch a control from inside the cleaner.
- **`OpenFolderDialog`, not `OpenFileDialog`.** The output folder was picked with a file dialog up to
  version 1.0.7.0, and the folder of the chosen file was used. That is why the output folder usually
  ended up being the folder of the images, which is exactly the case that could not be written.
- **The sample of the readme has no project.** `README.md` shows how the cleaner is driven without
  the window, that code exists nowhere in the repository, so nothing compiles it. It went out of
  sync with the API once already (it called `e.Text`, the event args carry `Message`), check it
  against `IExifCleaner` and `ExifItem` when either of them changes.
- **AppVeyor badge without CI in the repository.** `README.md` links an AppVeyor build that is
  configured outside of this repository. There is no `.github` folder and no pipeline file here.
- **The installer is not tracked, it hangs on the release.** `Setup/ExifRemove-Setup.exe` was in the
  repository up to and including 1.0.8, committed with `git add -f` against the `*.exe` rule, and it
  grew the repository by the size of a self contained build with every release. Do not add it back.
- **`Setup/ExifRemove-Setup.iss` is UTF-8 with BOM.** Inno Setup 6 reads a script as UTF-8 only when
  the BOM is there, otherwise it uses the system code page and `Hämmer Electronics` becomes
  `HÃ¤mmer Electronics` in the installer. Keep the BOM, keep CRLF.
- **The Inno Setup compile is warning free, keep it that way.** The quick launch icon of the script
  template is gone. It wrote into `{userappdata}` while `PrivilegesRequired` defaults to `admin`,
  which Inno Setup 6 warns about, and `OnlyBelowVersion: 0,6.1` limited it to Windows Vista and
  older, so it was never created on a machine that can run this application. Anything new that
  writes into a per user area brings that warning back.
- **`src/ExifRemove.sln.DotSettings`** is tracked and holds nothing but a ReSharper user dictionary.
  Leave it alone.
- **`.gitattributes` sets `* text=auto`**, every rule of the Visual Studio template below it is
  commented out. Test images are created at runtime, so there is no binary fixture that would need a
  rule of its own. A new binary file in the repository needs one.

## Releasing

1. Make the change.
2. Add an entry at the top of `Changelog.md` in the existing format:
   `* **Version 1.0.8.0 (2026-08-11)** : Short description.`
3. Set `MyAppVersion` in `Setup/ExifRemove-Setup.iss` to the same four part version. Keep the BOM and
   the CRLF line endings when editing that file.
4. Commit that.
5. Tag the commit with the plain version number, no `v` prefix (`1.0.8`, `1.0.7`, ...). The existing
   tags are lightweight tags, create new ones the same way.
6. Only now build the installer, the version of the executable comes from the tag. Run
   `Setup/build-setup-files.bat` (deletes `bin` and `obj` below `src`, publishes self contained for
   `win-x64` into `src/ExifRemove/bin/publish`, deletes the `*.pdb`), then compile
   `Setup/ExifRemove-Setup.iss` with `ISCC.exe`.
7. Push the commits and the tag.
8. Attach `Setup/ExifRemove-Setup.exe` to the GitHub release of that tag. **Never commit the
   installer.** `Setup/` is the `OutputDir` of the Inno Setup script, so the file lands there during
   the build and `.gitignore` covers it afterwards.

The version in the `Changelog.md` has four parts (`1.0.8.0`), the tag has three (`1.0.8`). GitVersion
turns the tag into the assembly version, so a build before the tag produces something like
`1.0.8-3+Branch.master.Sha...` and that string would end up in the shipped executable.

In this environment `NoDefaultCurrentDirectoryInExePath` is set, so the batch file is started as
`call .\build-setup-files.bat` from inside the `Setup` folder, its `cd ..\src` is relative to the
starting directory.

For step 8 there is no `gh` on this machine. The GitHub API does the job, with the token that
`git push` already uses, so nothing has to be stored anywhere:

```bash
c=$(printf "protocol=https\nhost=github.com\n\n" | git credential fill)
tok=$(printf "%s" "$c" | grep '^password=' | cut -d= -f2-)
id=$(curl -s -X POST -H "Authorization: Bearer $tok" \
  https://api.github.com/repos/SeppPenner/ExifCleaner/releases \
  -d '{"tag_name":"1.0.9","name":"1.0.9"}' | grep -m1 '"id"' | tr -dc 0-9)
curl -s -X POST -H "Authorization: Bearer $tok" -H "Content-Type: application/octet-stream" \
  --data-binary @Setup/ExifRemove-Setup.exe \
  "https://uploads.github.com/repos/SeppPenner/ExifCleaner/releases/$id/assets?name=ExifRemove-Setup.exe"
```

Never print that token, and never write it into a file.

## Git

- **Never amend a commit.** No `git commit --amend`, not for a typo in the message, not to add a
  forgotten file, not even when the commit is still local. Write a follow-up commit instead. The
  release versions come from tags on exact commits, an amended commit leaves its tag pointing at a
  commit that no longer exists in the branch.

## Writing style

- Commit messages are written **in English only**: short, precise subject line, explanatory body
  when needed.
- Code comments and comments in project files such as `.csproj` are **always English**, regardless
  of the language used in the conversation.
- **No em dashes or en dashes** (`—`, `–`), neither in prose, commit messages, code comments nor
  documentation. Use a regular hyphen, comma, colon, parentheses or a separate sentence.
- German texts (documentation, chat replies) always use real umlauts and ß, never ASCII
  transliterations such as `ae`, `oe`, `ue` or `ss`. Identifiers, file names and configuration keys
  stay unchanged where umlauts are technically undesirable.
