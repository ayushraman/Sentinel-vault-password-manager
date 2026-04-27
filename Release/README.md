# SentinelVault

SentinelVault is an offline Windows password manager built with WPF and MVVM. It stores your vault locally in the application folder and encrypts the vault database with AES-256-GCM.

## What it does

- Create and unlock a local password vault
- Store website, username, password, URL, notes, category, and favorite status
- Search, filter, and sort entries
- Copy usernames and passwords to the clipboard with automatic clearing
- Generate strong passwords
- Export encrypted backups, or plain TXT/CSV exports when needed
- Lock automatically after inactivity
- Change the master password
- Set up recovery with an emergency recovery key and/or security questions

## Requirements

- Windows 10 or Windows 11
- .NET 8 runtime if you run from source
- No internet connection is required after installation

If you use the published build, SentinelVault is self-contained and does not require the .NET runtime.

## Where the data lives

SentinelVault stores its files next to the executable:

- `vault.dat` - encrypted vault database
- `config.json` - application settings
- `vault.recovery` - optional recovery data used for password recovery

Keep these files together when moving the app to another folder or device.

## First-time use

When you launch SentinelVault for the first time, it checks whether a vault already exists.

### If no vault exists

1. The app opens the setup screen.
2. Enter a strong master password.
3. Confirm the password.
4. Create the vault.

The master password must meet the password policy shown in the setup screen.

### If a vault already exists

1. The app opens the unlock screen.
2. Enter the master password.
3. Click Unlock.

If the password is correct, the vault opens.

## Main navigation

After unlocking, the app shows the vault screen.

### Main areas

- Left side: list of saved entries
- Center/right side: entry details and editing area
- Top menu: file actions, recovery setup, password generator, settings, and help

## Daily tasks

### Add a password entry

1. Unlock the vault.
2. Press Ctrl+N or choose File > New Password.
3. Enter the title, username, password, URL, notes, and category.
4. Save the entry.

### Edit an entry

1. Select an entry from the list.
2. Open it for editing.
3. Update the fields.
4. Save changes.

### Delete an entry

1. Select an entry.
2. Delete it from the entry controls.
3. Confirm the prompt if shown.

### Mark a favorite

Use the favorite toggle on an entry to pin important accounts.

### Search and filter

- Press Ctrl+F to focus the search box.
- Type part of a title, username, URL, notes, or category.
- Use the category filter to narrow the list further.

### Copy credentials

- Copy a username or password from an entry.
- Copied text is cleared automatically after the configured timeout.

### Reveal or hide passwords

Use the password reveal toggle when you need to inspect a password on screen.

## Keyboard shortcuts

- Ctrl+N - New Password
- Ctrl+L - Lock Vault
- Ctrl+F - Focus Search

## Password generator

You can open the password generator from File > Password Generator.

Use it when you want a strong random password instead of typing one manually.

## Locking and auto-lock

The vault can lock in several ways:

- Manually with Ctrl+L or File > Lock Vault
- Automatically after inactivity
- Automatically when the app is minimized, if that setting is enabled
- When the app closes

When the vault locks, the in-memory decrypted data is cleared from the UI state.

## Changing the master password

1. Unlock the vault.
2. Choose File > Change Master Password.
3. Enter the current master password.
4. Enter and confirm the new password.
5. Save the change.

After a master password change, any existing recovery configuration is invalidated and must be set up again.

## Recovery setup

SentinelVault supports two recovery methods:

- Emergency recovery key
- Security questions

You can enable one or both.

### Set up recovery

1. Unlock the vault.
2. Choose File > Set Up Recovery.
3. Enable the recovery key option, security questions, or both.
4. If using the recovery key, generate the key and store it somewhere safe.
5. If using security questions, choose three different questions and enter answers.
6. Save the recovery settings.

### Important recovery notes

- The recovery key is shown only once.
- Write it down or store it offline.
- Security question answers are case-insensitive and trimmed before matching.
- If you change the master password, recovery data is removed and must be set up again.

### Recover access

1. Open the app on the unlock screen.
2. Click Forgot Password.
3. Choose the recovery key or security questions method.
4. Enter the recovery information.
5. Set a new master password.
6. After recovery, use the new password to unlock the vault.

## Export and import

### Encrypted export

Use the encrypted export option when you want to back up the vault securely. This keeps the export protected.

### TXT and CSV export

SentinelVault also supports plain text and CSV export.

Important:

- TXT and CSV exports are not encrypted
- Only use them when you truly need a human-readable export
- Store them carefully and delete them when no longer needed

### Import

Use encrypted import to restore entries from a previous SentinelVault backup.

## Settings

The settings screen lets you adjust app behavior such as:

- Auto-lock timeout
- Clipboard clear timeout
- Window size persistence
- Password generator preferences
- Master password lockout behavior
- Other vault UI preferences

Settings are stored in `config.json`.

## Security notes

SentinelVault is designed to stay local and offline.

- Vault data is encrypted on disk
- Master passwords are never stored in plain text
- Clipboard contents are cleared automatically
- Recovery data is stored separately in `vault.recovery`
- TXT and CSV exports are intentionally unencrypted and should be treated as sensitive

## Running from source

If you want to build the app yourself:

```powershell
cd c:\Users\ayush\Downloads\GH\PSWDMGR
dotnet build .\src\VaultGuard\SentinelVault.csproj
```

To create a production build:

```powershell
cd c:\Users\ayush\Downloads\GH\PSWDMGR
dotnet publish .\src\VaultGuard\SentinelVault.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o .\publish\SentinelVault
```

## Troubleshooting

### I forgot my master password

Use the recovery flow if you previously set up a recovery key or security questions.

### The vault will not unlock

- Make sure you are using the correct master password
- Check whether you are opening the right `vault.dat` file
- If you changed the master password recently, use the updated one

### Recovery does not work

- Confirm that `vault.recovery` exists
- Make sure the recovery key was copied exactly
- Check that the security answers match what was entered during setup

### My entries disappeared

- Confirm that you are using the same folder where `vault.dat` is stored
- Make sure the app has permission to read and write files in the folder

## File layout in the repo

- `src/VaultGuard/` - application source
- `publish/SentinelVault/` - production build output
- `ARCHITECTURE.md` - internal architecture reference

## Support

If you are using this in a shared or portable folder, keep `vault.dat`, `config.json`, and `vault.recovery` together.

If you move the executable, move those files with it.
