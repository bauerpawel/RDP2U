# RDP2U

A Windows desktop application for managing RDP connections with encrypted credential storage.

RDP2U lets you organize remote desktop connections into folders, store credentials securely, and launch sessions with a single double-click — without ever typing a password again.

## Features

- **Encrypted storage** — all connections and passwords are stored in a single AES-256-GCM encrypted file. The encryption key is derived with PBKDF2 (SHA-256, 600 000 iterations).
- **Master password** — one password unlocks the entire vault. Optionally saved to Windows Credential Manager so subsequent launches skip the prompt.
- **Folder tree** — organize connections into nested folders with drag-and-drop support.
- **Tag & search** — filter connections instantly by name, host, or tag.
- **One-click launch** — double-click a connection to start an `mstsc.exe` session. Credentials are injected automatically via `cmdkey` and cleaned up after the session ends.
- **RDP file signing** — optionally sign temporary RDP files with a code-signing certificate to suppress the "unknown publisher" warning.
- **Import / Export** — back up and restore your connection list as an encrypted `.rdp2u` file (with or without passwords).
- **Bilingual UI** — English and Polish interface, switchable at runtime.

## Download

Pre-built single-file executables are available on the [Releases](../../releases) page. No installer required — just download `RDP2U.exe` and run it.

**Requirements:** Windows 10/11 (x64), .NET 10 Desktop Runtime (bundled in the single-file build — no separate install needed).

## Usage

### First launch

1. Run `RDP2U.exe`.
2. You will be prompted to create a **master password**. This password encrypts all your data — keep it safe, it cannot be recovered.
3. Check **Remember password** to have Windows Credential Manager remember it for future sessions.

### Adding connections

- Click the **+** button in the folder panel to add a root-level connection, or right-click a folder to add one inside it.
- Fill in: display name, host/IP, port (default 3389), username, password, and optional domain/notes.
- Click **Save**.

### Organizing folders

- Right-click the folder panel to create a new folder.
- Drag and drop connections between folders to reorganize.
- Select **All** at the top of the tree to see every connection at once.

### Launching a session

Double-click any connection. `mstsc.exe` opens with credentials pre-filled. RDP2U minimizes to the taskbar while the session is active and restores when you disconnect.

### Searching

Type in the search box above the connection list. Results filter in real time by name, host, or tag.

### Import / Export

Go to **Settings → Data**:

- **Export** — saves your connections to a `.rdp2u` file. Choose whether to include passwords (file is encrypted with a separate export password) or export without passwords (plain JSON with empty password fields).
- **Import** — opens a `.rdp2u` file. If encrypted, you will be asked for the export password. Choose to replace your current data or merge (adds new entries, skips duplicates by ID).

### Certificate signing (optional)

Go to **Settings → Certificate** to generate or import a self-signed code-signing certificate. Once configured, RDP2U signs temporary RDP files before passing them to `mstsc.exe`, which removes the "The publisher of this remote connection can't be identified" warning.

### Changing language

Go to **Settings → General** and select English or Polish. The change takes effect immediately.

## Building from source

```bash
# Prerequisites: .NET 10 SDK, Windows

# Debug build
dotnet build RDP2U/RDP2U.csproj

# Run tests
dotnet test RDP2U.Tests/RDP2U.Tests.csproj

# Single-file release build → dist/RDP2U.exe
build.bat
```

## Security notes

- The encrypted file is stored next to the executable (`connections.enc`) and the language preference in `lang.cfg`.
- Credentials are stored in plaintext **inside** the encrypted file — the file-level AES-256-GCM encryption protects them. No additional per-field encryption is applied.
- The master password is never stored on disk by RDP2U. If you choose "Remember password," it is stored in Windows Credential Manager under the target name `RDP2U_MasterKey`.
- `cmdkey` credentials are injected immediately before each RDP session and deleted after 5 seconds via a background task.

## License

MIT
