# SentinelVault

Public User Guide (Release Version 1.0.0)

SentinelVault is an offline password manager for Windows. This guide is for the released program only.

## Release package

The release package includes:

- SentinelVault.exe
- SHA256.txt
- CONTENTS.txt
- README.md

## System requirements

- Windows 10 or Windows 11 (64-bit)
- No internet connection required
- No separate .NET installation required (self-contained release)

## Quick start

1. Open the release folder.
2. Run SentinelVault.exe.
3. On first run, create a master password.
4. On later runs, unlock using your master password.

## Files created by the app

SentinelVault stores its files in the same folder as SentinelVault.exe:

- vault.dat: encrypted vault database
- config.json: app settings
- vault.recovery: optional recovery data (if recovery is configured)

Keep these files with SentinelVault.exe if you move the app.

## Core usage

### Add a password entry

1. Unlock the vault.
2. Press Ctrl+N or use File > New Password.
3. Fill title, username, password, URL, notes, and category.
4. Save.

### Edit or delete an entry

1. Select an entry.
2. Edit fields and save, or delete and confirm.

### Search and filter

- Press Ctrl+F to focus search.
- Type title, username, URL, notes, or category terms.

### Favorites

Mark important entries as favorites for faster access.

### Password generator

Use File > Password Generator to create strong passwords.

## Locking and shortcuts

Shortcuts:

- Ctrl+N: New Password
- Ctrl+L: Lock Vault
- Ctrl+F: Focus Search

Vault lock behavior:

- Manual lock (Ctrl+L)
- Auto-lock after inactivity
- Optional lock on minimize
- Lock on app close

## Recovery

SentinelVault supports two recovery methods:

- Recovery Key
- Security Questions

### Set up recovery

1. Unlock the vault.
2. Go to File > Set Up Recovery.
3. Enable Recovery Key and/or Security Questions.
4. Save settings.

### Recovery key notes

- The recovery key is shown once.
- Store it safely offline.
- If lost, it cannot be shown again.

### Recover access

1. Open the unlock screen.
2. Click Forgot Password.
3. Use Recovery Key or Security Questions.
4. Set a new master password.
5. Unlock with the new password.

## Master password change

1. Unlock vault.
2. Go to File > Change Master Password.
3. Enter current and new password.

Important:

- Changing master password invalidates previous recovery setup.
- Reconfigure recovery after changing the master password.

## Export and import

### Encrypted export/import

Use encrypted export for secure backups and encrypted import for restore.

### TXT/CSV export

TXT and CSV exports are plain text (not encrypted).

- Use only when necessary
- Store securely
- Delete when no longer needed

## Security notes

- Vault data is encrypted on disk
- App is offline-first and local-only
- Clipboard copies are auto-cleared based on settings
- Keep release files private and backed up

## Backup recommendation

For safe recovery from disk issues, keep periodic copies of:

- vault.dat
- config.json
- vault.recovery (if used)

## Checksum verification (optional)

Compare SentinelVault.exe checksum with SHA256.txt before sharing or deployment.

## Troubleshooting

### Cannot unlock vault

- Verify master password
- Confirm you are opening the correct vault files

### Recovery failed

- Confirm vault.recovery exists
- Verify recovery key or answers exactly

### Entries not visible

- Check that vault.dat is in the same folder as SentinelVault.exe

## Privacy

This public guide intentionally contains no personal machine paths or user-specific information.
