# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Commands

```bash
# Build (debug)
dotnet build RDP2U/RDP2U.csproj

# Run all tests
dotnet test RDP2U.Tests/RDP2U.Tests.csproj

# Run a single test class
dotnet test RDP2U.Tests/RDP2U.Tests.csproj --filter "FullyQualifiedName~ConnectionListViewModelTests"

# Run a single test method
dotnet test RDP2U.Tests/RDP2U.Tests.csproj --filter "FullyQualifiedName~ConnectionListViewModelTests.FilteredConnections_SearchByHost"

# Publish single-file release build (output → dist/)
build.bat
```

No linter configured. `dotnet build` with `Nullable enable` catches most issues at compile time.

## Architecture

RDP2U is a WPF/.NET 10 app that manages RDP connections and launches native `mstsc.exe`. The solution has two projects: `RDP2U` (app) and `RDP2U.Tests` (xUnit 2.9).

### Startup flow (`App.xaml.cs`)

Manual DI — no container. `OnStartup` wires everything by hand:
1. `LocalizationService.Apply(lang)` — must run before any window is created so `{DynamicResource}` bindings resolve.
2. `MasterPasswordDialog` loop — validates the master password against the encrypted store before proceeding.
3. All services and VMs are instantiated and wired up, then `MainWindow` is shown.
4. `RdpLauncherService.MinimizeWindow` / `RestoreWindow` are set as `Action` callbacks after `MainWindow` is created.

### Data model

`ConnectionStore` is the root object serialized to disk:
- `Folders: List<ConnectionFolder>` — tree (folders contain `Connections` and nested `Folders`)
- `Connections: List<ConnectionEntry>` — root-level (not in any folder)
- `AvailableTags: List<string>` — tag vocabulary for the whole store

`ConnectionEntry` carries credentials in plaintext within the store. The entire store is AES-GCM encrypted with PBKDF2 key derivation (600k iterations, SHA-256) — see `EncryptionService`. The file lives next to the exe (`connections.enc`).

### ViewModel layer (CommunityToolkit.Mvvm 8.3.2)

All VMs extend `ObservableObject`. Use `[ObservableProperty]` for auto-generated properties and `[RelayCommand]` for commands. Source generators require the field name to be `_camelCase`; the generated property is `PascalCase`.

Key VMs:
- **`MainViewModel`** — owns `FolderPanelViewModel` and `ConnectionListViewModel`. Wires `FolderPanel.SelectedFolder` → `ConnectionList.SelectedFolder` via `PropertyChanged`. Wires `FolderPanel.StoreChanged` → `ConnectionList.Refresh`.
- **`FolderPanelViewModel`** — manages the folder tree. `RootItems` is `ObservableCollection<object>` starting with `AllFoldersItem.Instance` (sentinel meaning "show all"). Raises `StoreChanged` after every save.
- **`ConnectionListViewModel`** — filters connections by `SelectedFolder` + `SearchText`. Maintains `_parentMap: Dictionary<ConnectionEntryViewModel, List<ConnectionEntry>>` for O(1) delete without tree traversal. Raises `EditRequested` event (handled in code-behind) to open the edit dialog.
- **`ConnectionEntryViewModel`** — mirrors `ConnectionEntry`. Call `SyncToModel()` before saving or launching.

`AllFoldersItem` is a sealed singleton. Selecting it in the tree means "no folder filter" (null `SelectedFolder`).

### Views

XAML code-behind handles only UI concerns: opening dialogs, wiring event-driven interactions that MVVM commands can't express cleanly (right-click selection, double-click, drag-drop). Business logic lives in VMs.

Critical pattern: **`DataContext = vm` must be set before `InitializeComponent()`** whenever XAML triggers events or reads bindings during init (e.g., `RadioButton IsChecked="True"` fires `Checked` during `InitializeComponent`).

Context menus on list items use a `PreviewMouseRightButtonDown` + VisualTree walk to select the item under the cursor before the context menu opens, so `SelectedItem` is always correct.

### Localization

Two resource dictionaries: `RDP2U/Resources/Strings.pl.xaml` and `Strings.en.xaml`. All UI strings use `{DynamicResource key}` in XAML. Code-behind strings go through `LocalizationService.L(key)`.

`LocalizationService.Apply(lang)` swaps the active dictionary in `Application.Current.Resources.MergedDictionaries` at runtime — all `{DynamicResource}` bindings update automatically. Language choice is persisted to `lang.cfg` next to the exe.

To add a new string: add it to **both** `Strings.pl.xaml` and `Strings.en.xaml` with the same key.

### RDP launch flow

`RdpLauncherService.Launch(entry)`:
1. Runs `cmdkey /add:TERMSRV/<host> /user:... /pass:...` to register credentials (must complete before mstsc starts — `WaitForExit`).
2. Calls `SignIfCertificateConfigured(rdpFilePath)` — runs `rdpsign.exe /sha256 <thumbprint>` if a certificate is configured; silently skips on failure.
3. Runs `mstsc "<rdpfile>"` (credentials embedded in file).
4. Schedules `cmdkey /delete:TERMSRV/<host>` via `Task.Delay(5000)` to clean up credentials.
5. Awaits `mstscProcess.WaitForExitAsync()` and calls `RestoreWindow` (marshalled to UI thread via `Dispatcher.Invoke`).
6. Calls `MinimizeWindow` to minimize the app while the RDP session is active.

`IProcessRunner` abstracts `Process.Start` for testability. Tests use a fake that returns `null`.

### Certificate service (`CertificateService.cs`)

Manages a self-signed code-signing certificate used to sign temporary RDP files.

- **Generate** — creates RSA-2048 cert with `DigitalSignature` + Code Signing OID (`1.3.6.1.5.5.7.3.3`). **Critical:** `CreateSelfSigned` produces an ephemeral key — must export to PFX and re-import with `PersistKeySet | UserKeySet | Exportable` before adding to `CurrentUser\My`, otherwise `rdpsign.exe` cannot access the private key.
- **Export/Import** — PFX with password; import also uses `PersistKeySet`.
- **Remove** — clears `cert.cfg` (does not remove from store).
- Active thumbprint persisted to `cert.cfg` next to the exe.
- On Generate/Import: installs cert to `TrustedPublisher` store via `certutil -addstore` elevated (`runas`).

### Settings window (`SettingsWindow`)

Three tabs: **General** (language), **Data** (master password change, import/export `.rdp2u`), **Certificate** (generate, export, import, remove).

Opened from the tray/menu via `MainWindow`. `CertificateViewModel` provides status bindings (thumbprint, subject, expiry).

### Debug log (`DebugService`)

`DebugService.Log(category, message)` writes timestamped lines to `debug.log` next to the exe and to `Debug.WriteLine`. Thread-safe (lock). Toggled via `MainWindow` debug menu. Categories used: `RDP`, `CMD`.

### Testing

Tests are in `RDP2U.Tests/` organized by layer (`Services/`, `ViewModels/`). Tests instantiate real services with temp file paths or in-memory fakes — no mocking framework. The fake `IProcessRunner` returns `null` from `Run()`.

`StorageService` and `EncryptionService` are tested with real encryption against temp files. `ImportExportService` wraps the same encryption for `.rdp2u` backup files.
