using System.Diagnostics;
using System.IO;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;

namespace EmergencyArchive.UI;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Closed += (_, _) => ViewModel.Lock();
        Opened += (_, _) => FocusPasswordBox();

        // When the archive locks (button or window close), put the caret back
        // into the password box so the next attempt can start immediately.
        DataContextChanged += (_, _) =>
        {
            if (DataContext is MainWindowViewModel vm)
            {
                vm.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(MainWindowViewModel.IsUnlocked) && !vm.IsUnlocked)
                    {
                        Dispatcher.UIThread.Post(FocusPasswordBox);
                    }
                };
            }
        };
    }

    private MainWindowViewModel ViewModel => (MainWindowViewModel)DataContext!;

    private void FocusPasswordBox() => PasswordBox.Focus();

    /// <summary>Copies a plain (non-secret) field such as the username.</summary>
    private void OnCopyUsernameClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { Tag: string value })
        {
            CopyToClipboard(value, "Username");
        }
    }

    /// <summary>
    /// Copies a secret field's real value (works whether revealed or hidden).
    /// Secrets are auto-cleared from the clipboard after a grace period.
    /// </summary>
    private void OnCopySecretClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { Tag: SecretFieldViewModel secret })
        {
            CopyToClipboard(secret.CopyValue, secret.Label, isSecret: true);
        }
    }

    /// <summary>
    /// Copies a value to the clipboard. Secrets are overwritten with an empty
    /// string after a 30-second grace period (password-related attack review,
    /// 2026-11): otherwise any local application — or Windows clipboard
    /// history — sees the secret indefinitely.
    /// </summary>
    private async void CopyToClipboard(string value, string label, bool isSecret = false)
    {
        try
        {
            var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
            if (clipboard is null)
            {
                ViewModel.StatusMessage = "Clipboard is unavailable on this system.";
                return;
            }

            await clipboard.SetTextAsync(value);
            ViewModel.NoteCredentialCopied(label);
            ViewModel.StatusMessage = isSecret
                ? $"Copied '{label}' to the clipboard — cleared automatically in 30 seconds."
                : $"Copied '{label}' to the clipboard.";

            if (isSecret)
            {
                _ = ClearClipboardAfterGraceAsync(clipboard, grace: TimeSpan.FromSeconds(30));
            }
        }
        catch (Exception ex)
        {
            // Never swallow silently: record it and tell the user.
            AppLog.Handled("CopyToClipboard", ex);
            ViewModel.StatusMessage = $"Could not copy '{label}': {ex.Message}";
        }
    }

    /// <summary>
    /// Overwrites the clipboard with an empty string once the grace period has
    /// passed. This clears the CURRENT clipboard unconditionally (a read-back
    /// comparison would use an obsolete API on this Avalonia line); OS
    /// clipboard history (Win+V) may still hold the earlier entry, which is
    /// documented in the guides.
    /// </summary>
    private static async Task ClearClipboardAfterGraceAsync(
        Avalonia.Input.Platform.IClipboard clipboard, TimeSpan grace)
    {
        await Task.Delay(grace);
        try
        {
            await clipboard.SetTextAsync(string.Empty);
        }
        catch (Exception ex)
        {
            // Best effort only — the window may already be gone.
            AppLog.Handled("Clipboard clear after grace period", ex);
        }
    }

    private static readonly FilePickerFileType KdbxFileType = new("KeePass database")
    {
        Patterns = ["*.kdbx"],
    };

    /// <summary>Picks a .kdbx file, reads its bytes, then asks the viewer for the file password.</summary>
    private async void OnImportKdbxClicked(object? sender, RoutedEventArgs e)
    {
        CredentialViewModel? credentials = ViewModel.Credentials;
        if (credentials is null)
        {
            return;
        }

        IStorageProvider? storage = TopLevel.GetTopLevel(this)?.StorageProvider;
        if (storage is null)
        {
            return;
        }

        try
        {
            IReadOnlyList<IStorageFile> files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Choose a KeePass (.kdbx) file to import",
                AllowMultiple = false,
                FileTypeFilter = [KdbxFileType],
            });

            if (files.Count == 0)
            {
                return;
            }

            // Bounded read: the picked file is untrusted input, and an
            // unbounded CopyToAsync would balloon memory on a mislabeled or
            // hostile giant file before any validation runs.
            const long MaxKdbxBytes = 512L * 1024 * 1024;
            await using Stream input = await files[0].OpenReadAsync();
            using var buffer = new MemoryStream();
            byte[] copyBuffer = new byte[81920];
            long total = 0;
            int read;
            while ((read = await input.ReadAsync(copyBuffer)) > 0)
            {
                total += read;
                if (total > MaxKdbxBytes)
                {
                    ViewModel.StatusMessage = "That KeePass file is too large to import (512 MB limit).";
                    return;
                }

                buffer.Write(copyBuffer, 0, read);
            }

            credentials.BeginImport(buffer.ToArray());
        }
        catch (Exception ex)
        {
            AppLog.Handled("OnImportKdbxClicked", ex);
            ViewModel.StatusMessage = $"Could not read the KeePass file: {ex.Message}";
        }
    }

    /// <summary>Picks a save location, then asks the viewer for the export password and writes the bytes.</summary>
    private async void OnExportKdbxClicked(object? sender, RoutedEventArgs e)
    {
        CredentialViewModel? credentials = ViewModel.Credentials;
        if (credentials is null)
        {
            return;
        }

        IStorageProvider? storage = TopLevel.GetTopLevel(this)?.StorageProvider;
        if (storage is null)
        {
            return;
        }

        IStorageFile? file = await storage.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Export credentials to a KeePass (.kdbx) file",
            SuggestedFileName = "credentials.kdbx",
            FileTypeChoices = [KdbxFileType],
            DefaultExtension = "kdbx",
        });

        if (file is null)
        {
            return;
        }

        // The viewer produces the encrypted bytes (after prompting for the
        // export password); this closure writes them to the chosen file.
        credentials.BeginExport(async bytes =>
        {
            await using Stream target = await file.OpenWriteAsync();
            TruncateIfSeekable(target);
            await target.WriteAsync(bytes);
        });
    }

    /// <summary>
    /// Overwriting an existing, larger file must not leave its old tail behind
    /// (a stale plaintext remnant after a document export, or trailing garbage
    /// that corrupts a .kdbx). Not every storage provider truncates on open.
    /// </summary>
    private static void TruncateIfSeekable(Stream target)
    {
        if (target.CanSeek && target.CanWrite)
        {
            target.SetLength(0);
        }
    }

    private void OnOpenClicked(object? sender, RoutedEventArgs e) => OpenSelectedDocument();

    private void OnDocumentDoubleTapped(object? sender, Avalonia.Input.TappedEventArgs e)
    {
        if (ViewModel.SelectedDocument is not null)
        {
            OpenSelectedDocument();
        }
    }

    private void OpenSelectedDocument()
    {
        DocumentItemViewModel? document = ViewModel.SelectedDocument;
        if (document is null)
        {
            return;
        }

        try
        {
            string targetPath = ViewModel.BuildSafeOpenTargetPath(document.Name);
            ViewModel.ExportDocumentTo(document.RelativePath, targetPath);
            ViewModel.NoteExternalOpen(document.Name);

            Process.Start(new ProcessStartInfo(targetPath) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            AppLog.Handled("OpenSelectedDocument", ex);
            ViewModel.StatusMessage = $"Could not open '{document.Name}': {ex.Message}";
        }
    }

    private async void OnExportClicked(object? sender, RoutedEventArgs e)
    {
        DocumentItemViewModel? document = ViewModel.SelectedDocument;
        if (document is null)
        {
            return;
        }

        IStorageProvider? storage = TopLevel.GetTopLevel(this)?.StorageProvider;
        if (storage is null)
        {
            return;
        }

        IStorageFile? file = await storage.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Export document",
            SuggestedFileName = document.Name,
        });

        if (file is null)
        {
            return;
        }

        try
        {
            await using var target = await file.OpenWriteAsync();
            TruncateIfSeekable(target);
            ViewModel.ExportDocumentTo(document.RelativePath, target);
            ViewModel.NoteExport(document.Name);
            ViewModel.StatusMessage = $"Exported '{document.Name}'. Remember where you saved it — the copy is NOT encrypted.";
        }
        catch (Exception ex)
        {
            AppLog.Handled("ExportDocument", ex);
            ViewModel.StatusMessage = $"Could not export '{document.Name}': {ex.Message}";
        }
    }

    private async void OnAddSourceClicked(object? sender, RoutedEventArgs e)
    {
        var setup = ViewModel.Setup;
        if (setup is null)
        {
            return;
        }

        var storage = TopLevel.GetTopLevel(this)?.StorageProvider;
        if (storage is null)
        {
            return;
        }

        var folders = await storage.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Choose a source directory",
            AllowMultiple = false,
        });

        if (folders.Count > 0 && folders[0].TryGetLocalPath() is { } localPath)
        {
            setup.AddSourceFromPath(localPath);
        }
    }

    private async void OnAddFilesClicked(object? sender, RoutedEventArgs e)
    {
        var setup = ViewModel.Setup;
        if (setup is null)
        {
            return;
        }

        var storage = TopLevel.GetTopLevel(this)?.StorageProvider;
        if (storage is null)
        {
            return;
        }

        IReadOnlyList<IStorageFile> files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Add document(s) to the archive",
            AllowMultiple = true,
        });

        var paths = files
            .Select(f => f.TryGetLocalPath())
            .Where(p => !string.IsNullOrEmpty(p))
            .Select(p => p!)
            .ToList();

        if (paths.Count > 0)
        {
            setup.AddFilesFromPaths(paths);
        }
    }

    private async void OnReplaceDocumentClicked(object? sender, RoutedEventArgs e)
    {
        var setup = ViewModel.Setup;
        if (setup is null)
        {
            return;
        }

        var storage = TopLevel.GetTopLevel(this)?.StorageProvider;
        if (storage is null)
        {
            return;
        }

        IReadOnlyList<IStorageFile> files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Choose the replacement file",
            AllowMultiple = false,
        });

        if (files.Count > 0 && files[0].TryGetLocalPath() is { } localPath)
        {
            setup.ReplaceDocumentFromPath(localPath);
        }
    }

    private void OnSetupDoneClicked(object? sender, RoutedEventArgs e)
    {
        ViewModel.ExitSetup();
    }
}
