# SentinelVault — Offline Password Manager

## Architecture Document (Production-Level)

---

## 1. PROJECT ARCHITECTURE BREAKDOWN

### High-Level Architecture

```
┌─────────────────────────────────────────────────────┐
│                    WPF UI Layer                      │
│  ┌──────────┐ ┌──────────┐ ┌──────────────────────┐ │
│  │ Views    │ │ Dialogs  │ │ Resources/Styles     │ │
│  └────┬─────┘ └────┬─────┘ └──────────────────────┘ │
│       │             │                                │
│  ┌────▼─────────────▼─────────────────────────────┐  │
│  │           ViewModel Layer (MVVM)               │  │
│  │  MainVM │ UnlockVM │ EntryVM │ SettingsVM      │  │
│  └────┬───────────────────────────────────────────┘  │
│       │                                              │
│  ┌────▼──────────────────────────────────────────┐   │
│  │           Service Layer                       │   │
│  │  VaultService │ CryptoService │ ConfigService │   │
│  │  ClipboardService │ ExportService             │   │
│  │  PasswordGeneratorService │ InactivityService │   │
│  └────┬──────────────────────────────────────────┘   │
│       │                                              │
│  ┌────▼──────────────────────────────────────────┐   │
│  │           Model / Domain Layer                │   │
│  │  VaultData │ PasswordEntry │ VaultMetadata    │   │
│  │  VaultFileHeader │ AppConfig                  │   │
│  └───────────────────────────────────────────────┘   │
└─────────────────────────────────────────────────────┘
                        │
                   ┌────▼────┐
                   │ vault.dat│  (AES-256-GCM encrypted)
                   │ config.json│ (plaintext settings)
                   └─────────┘
```

### Pattern: MVVM (Model-View-ViewModel)
- **Models**: Pure data classes, no UI logic
- **ViewModels**: Implement INotifyPropertyChanged, expose commands
- **Views**: XAML only, bind to ViewModels via DataContext
- **Services**: Business logic, injected into ViewModels

---

## 2. FOLDER STRUCTURE

```
PSWDMGR/
├── ARCHITECTURE.md
├── SentinelVault.sln
└── src/
    └── SentinelVault/
        ├── SentinelVault.csproj
        ├── App.xaml
        ├── App.xaml.cs
        ├── AssemblyInfo.cs
        │
        ├── Models/
        │   ├── PasswordEntry.cs          # Single vault credential
        │   ├── VaultData.cs              # Decrypted vault contents
        │   ├── VaultMetadata.cs          # Vault-level metadata (version, created date)
        │   ├── VaultFileFormat.cs        # Binary file format constants/header
        │   └── AppConfig.cs             # Non-sensitive user prefs
        │
        ├── Services/
        │   ├── Interfaces/
        │   │   ├── ICryptoService.cs
        │   │   ├── IVaultService.cs
        │   │   ├── IConfigService.cs
        │   │   ├── IClipboardService.cs
        │   │   ├── IExportService.cs
        │   │   ├── IPasswordGeneratorService.cs
        │   │   └── IInactivityService.cs
        │   │
        │   ├── CryptoService.cs          # AES-256-GCM, PBKDF2, key derivation
        │   ├── VaultService.cs           # Load/Save/Create vault
        │   ├── ConfigService.cs          # Read/Write config.json
        │   ├── ClipboardService.cs       # Copy + auto-clear
        │   ├── ExportService.cs          # Encrypted export/import
        │   ├── PasswordGeneratorService.cs
        │   └── InactivityService.cs      # Track idle, trigger lock
        │
        ├── ViewModels/
        │   ├── Base/
        │   │   ├── ViewModelBase.cs      # INotifyPropertyChanged
        │   │   └── RelayCommand.cs       # ICommand implementation
        │   │
        │   ├── MainViewModel.cs          # Orchestrates app state
        │   ├── UnlockViewModel.cs        # Master password entry
        │   ├── SetupViewModel.cs         # First-time vault creation
        │   ├── EntryListViewModel.cs     # Left panel list logic
        │   ├── EntryDetailViewModel.cs   # Right panel detail/edit
        │   ├── EntryEditorViewModel.cs   # Add/Edit dialog logic
        │   ├── SettingsViewModel.cs      # App preferences
        │   └── PasswordGeneratorViewModel.cs
        │
        ├── Views/
        │   ├── MainWindow.xaml / .cs
        │   ├── UnlockView.xaml / .cs
        │   ├── SetupView.xaml / .cs
        │   ├── VaultView.xaml / .cs          # Master-detail layout
        │   ├── EntryListView.xaml / .cs      # Left panel
        │   ├── EntryDetailView.xaml / .cs    # Right panel
        │   ├── Dialogs/
        │   │   ├── EntryEditorDialog.xaml / .cs
        │   │   ├── SettingsDialog.xaml / .cs
        │   │   ├── PasswordGeneratorDialog.xaml / .cs
        │   │   ├── ExportDialog.xaml / .cs
        │   │   └── ConfirmDeleteDialog.xaml / .cs
        │   └── Controls/
        │       └── RevealablePasswordBox.xaml / .cs
        │
        ├── Converters/
        │   ├── BoolToVisibilityConverter.cs
        │   ├── InverseBoolConverter.cs
        │   └── CategoryColorConverter.cs
        │
        ├── Helpers/
        │   ├── SecureStringHelper.cs
        │   └── ValidationHelper.cs
        │
        └── Resources/
            ├── Styles.xaml
            ├── Colors.xaml
            └── Icons.xaml
```

---

## 3. CLASS DESIGN

### Models

**PasswordEntry**
```
- Id: Guid
- Title: string
- Username: string
- Password: string (in-memory only while unlocked)
- Url: string?
- Notes: string?
- Category: string
- CreatedUtc: DateTime
- ModifiedUtc: DateTime
- IsFavorite: bool
```

**VaultData** (serialized to JSON, then encrypted)
```
- Version: int
- CreatedUtc: DateTime
- LastModifiedUtc: DateTime
- Entries: List<PasswordEntry>
```

**VaultFileFormat** (binary header before encrypted payload)
```
- MagicBytes: byte[4]  → [0x56, 0x47, 0x52, 0x44] "VGRD"
- FormatVersion: ushort → 1
- KdfAlgorithm: byte   → 1 (PBKDF2-SHA512)
- EncAlgorithm: byte   → 1 (AES-256-GCM)
- IterationCount: int   → 600000+
- SaltLength: ushort
- Salt: byte[]          → 32 bytes
- NonceLength: ushort
- Nonce: byte[]         → 12 bytes (GCM standard)
- TagLength: ushort
- Tag: byte[]           → 16 bytes
- PayloadLength: int
- Payload: byte[]       → AES-GCM ciphertext
```

**AppConfig** (config.json)
```
- AutoLockMinutes: int (default 5)
- ClearClipboardSeconds: int (default 30)
- Theme: string ("Light" | "Dark")
- WindowWidth: double
- WindowHeight: double
- PasswordGeneratorLength: int (default 20)
- PasswordGeneratorIncludeSymbols: bool (default true)
- PasswordGeneratorIncludeNumbers: bool (default true)
- PasswordGeneratorIncludeUppercase: bool (default true)
- PasswordGeneratorIncludeLowercase: bool (default true)
- AutoHidePasswordSeconds: int (default 5)
- MaxFailedAttempts: int (default 5)
- LockoutSeconds: int (default 30)
```

### Services

**ICryptoService**
```
+ DeriveKey(password, salt, iterations) → byte[32]
+ Encrypt(plaintext, key) → (ciphertext, nonce, tag)
+ Decrypt(ciphertext, key, nonce, tag) → plaintext
+ GenerateSalt(length) → byte[]
+ ValidateMasterPassword(password) → (bool valid, string? error)
```

**IVaultService**
```
+ VaultExists() → bool
+ CreateVault(masterPassword) → VaultData
+ UnlockVault(masterPassword) → VaultData
+ SaveVault() → void
+ LockVault() → void
+ AddEntry(PasswordEntry) → void
+ UpdateEntry(PasswordEntry) → void
+ DeleteEntry(Guid) → void
+ GetEntries() → IReadOnlyList<PasswordEntry>
+ SearchEntries(query) → IReadOnlyList<PasswordEntry>
+ IsUnlocked → bool
```

**IConfigService**
```
+ Load() → AppConfig
+ Save(AppConfig) → void
+ GetDefaultConfig() → AppConfig
```

**IClipboardService**
```
+ CopyWithAutoClear(text, delaySeconds) → void
+ ClearClipboard() → void
```

**IExportService**
```
+ ExportEncrypted(path, password, entries) → void
+ ImportEncrypted(path, password) → List<PasswordEntry>
```

**IPasswordGeneratorService**
```
+ Generate(length, options) → string
+ EstimateStrength(password) → PasswordStrength
```

**IInactivityService**
```
+ Start(timeoutMinutes) → void
+ Stop() → void
+ Reset() → void
+ event InactivityTimeout
```

### ViewModels

**MainViewModel** — Top-level state machine
```
States: Setup → Unlock → Vault → Locked
- CurrentView: ViewModelBase
- LockCommand, ExitCommand
- Listens to InactivityService timeout
- Coordinates navigation between views
```

**UnlockViewModel**
```
- MasterPassword: SecureString
- FailedAttempts: int
- IsLockedOut: bool
- LockoutRemainingSeconds: int
- UnlockCommand → calls VaultService.UnlockVault
- ErrorMessage: string
```

**EntryListViewModel**
```
- Entries: ObservableCollection<PasswordEntry>
- FilteredEntries: ICollectionView
- SelectedEntry: PasswordEntry
- SearchText: string
- SelectedCategory: string
- Categories: List<string>
```

**EntryDetailViewModel**
```
- Entry: PasswordEntry (read-only display)
- IsPasswordRevealed: bool
- RevealPasswordCommand → auto-hide after 5s
- CopyUsernameCommand
- CopyPasswordCommand
- EditCommand → opens EntryEditorDialog
- DeleteCommand → confirm then delete
```

---

## 4. CRYPTOGRAPHIC FLOW

### Vault Creation
```
1. User enters master password (≥ 12 chars)
2. Validate strength requirements
3. Generate 32-byte random salt (RandomNumberGenerator)
4. Derive 256-bit key via PBKDF2-SHA512 (600,000 iterations)
5. Create empty VaultData, serialize to JSON bytes
6. Generate 12-byte random nonce
7. AES-256-GCM encrypt JSON → (ciphertext, tag)
8. Write vault.dat: header + salt + nonce + tag + ciphertext
9. Wipe key, password from memory (Array.Clear, CryptographicOperations.ZeroMemory)
```

### Vault Unlock
```
1. Read vault.dat header → validate magic bytes, version
2. Extract salt, iteration count, nonce, tag, ciphertext
3. Derive key from entered password using extracted salt/iterations
4. AES-256-GCM decrypt with key, nonce, tag
5. If decryption fails (tag mismatch) → invalid password
6. Deserialize JSON → VaultData
7. Hold decrypted VaultData in memory
8. Wipe key from memory
```

### Vault Save (after edit)
```
1. Serialize current VaultData to JSON
2. Generate NEW 12-byte nonce (never reuse nonce!)
3. Re-derive key from cached salt + password hash? NO.
   → We re-derive from the master password held as SecureString
   OR we keep the derived key in a ProtectedMemory block
4. AES-GCM encrypt → new ciphertext + tag
5. Write new vault.dat (salt stays the same, nonce changes)
6. Wipe key from memory
```

### Key Lifecycle
```
- Master password: SecureString in UnlockViewModel, disposed after key derivation
- Derived key: Kept in ProtectedMemory (DPAPI) while vault is unlocked
  → Unprotect only when needed for encrypt/decrypt, then re-protect
- On lock: Wipe derived key, wipe VaultData, GC.Collect
```

---

## 5. VAULT FILE FORMAT SPECIFICATION

### Binary Layout (vault.dat)

| Offset | Size | Field           | Description                               |
|--------|------|-----------------|-------------------------------------------|
| 0      | 4    | Magic           | `0x56 0x47 0x52 0x44` ("VGRD")           |
| 4      | 2    | Version         | Format version (uint16 LE), currently 1   |
| 6      | 1    | KDF Algorithm   | 1 = PBKDF2-SHA512                        |
| 7      | 1    | Enc Algorithm   | 1 = AES-256-GCM                          |
| 8      | 4    | Iterations      | PBKDF2 iteration count (int32 LE)        |
| 12     | 2    | Salt Length      | Typically 32 (uint16 LE)                 |
| 14     | 32   | Salt            | Random salt bytes                         |
| 46     | 2    | Nonce Length     | 12 for GCM (uint16 LE)                  |
| 48     | 12   | Nonce           | Random nonce / IV                         |
| 60     | 2    | Tag Length       | 16 for GCM (uint16 LE)                  |
| 62     | 16   | Tag             | GCM authentication tag                    |
| 78     | 4    | Payload Length   | Ciphertext length (int32 LE)             |
| 82     | N    | Payload         | AES-GCM encrypted JSON vault data        |

**Total header size (before payload): 82 bytes**

### Integrity
- AES-GCM provides authenticated encryption (AEAD)
- Tag validates both ciphertext and associated data integrity
- Associated data = header bytes [0..77] (everything before tag+payload)
  → Prevents header tampering

---

## 6. STEP-BY-STEP DEVELOPMENT PLAN

| Phase | Task                                          | Priority |
|-------|-----------------------------------------------|----------|
| 1     | Create solution, project, folder structure    | P0       |
| 2     | Implement Models (PasswordEntry, VaultData)   | P0       |
| 3     | Implement CryptoService (PBKDF2 + AES-GCM)   | P0       |
| 4     | Implement VaultFileFormat read/write          | P0       |
| 5     | Implement VaultService (create/unlock/save)   | P0       |
| 6     | Implement MVVM base (ViewModelBase, RelayCommand) | P0   |
| 7     | Implement UnlockViewModel + UnlockView        | P0       |
| 8     | Implement SetupViewModel + SetupView          | P0       |
| 9     | Implement MainViewModel (state machine)       | P0       |
| 10    | Implement MainWindow shell                    | P0       |
| 11    | Implement EntryListViewModel + View           | P0       |
| 12    | Implement EntryDetailViewModel + View         | P0       |
| 13    | Implement EntryEditorDialog                   | P1       |
| 14    | Implement PasswordGeneratorService + Dialog   | P1       |
| 15    | Implement ConfigService + config.json         | P1       |
| 16    | Implement SettingsDialog                      | P1       |
| 17    | Implement InactivityService + auto-lock       | P1       |
| 18    | Implement ClipboardService + auto-clear       | P1       |
| 19    | Implement ExportService + Import/Export UI    | P2       |
| 20    | Implement Lock on minimize                    | P2       |
| 21    | UI polish, styles, theming                    | P2       |
| 22    | Security hardening pass                       | P2       |
| 23    | Testing and verification                      | P2       |

---

## 7. SECURITY HARDENING CHECKLIST

- [x] Master password never stored (only derived key, protected)
- [x] PBKDF2 >= 600,000 iterations with SHA-512
- [x] AES-256-GCM (authenticated encryption)
- [x] New random nonce on every save
- [x] 32-byte random salt per vault
- [x] Header included as Associated Data in GCM
- [x] CryptographicOperations.ZeroMemory on all key material
- [x] SecureString for master password in UI
- [x] ProtectedMemory (DPAPI) for derived key at rest
- [x] Auto-lock on inactivity (default 5 min)
- [x] Lock on minimize
- [x] Brute-force delay (exponential backoff after failed attempts)
- [x] Clipboard auto-clear (30 seconds)
- [x] Password auto-hide (5 seconds)
- [x] Confirm before delete
- [x] No plaintext export by default
- [x] No debug logging of sensitive data
- [x] GC.Collect after lock to reclaim sensitive memory
- [x] File written atomically (write temp → rename)
- [x] config.json contains zero sensitive data

---

## 8. RECOMMENDED CODING ORDER

```
1.  Models (data classes)
2.  CryptoService (core security — test independently)
3.  VaultService (file I/O + crypto integration)
4.  ViewModelBase + RelayCommand (MVVM plumbing)
5.  ConfigService (settings persistence)
6.  MainWindow + MainViewModel (app shell + navigation)
7.  SetupView/VM (first-time vault creation)
8.  UnlockView/VM (master password entry)
9.  VaultView (master-detail container)
10. EntryListView/VM (left panel)
11. EntryDetailView/VM (right panel)
12. EntryEditorDialog/VM (add/edit)
13. PasswordGeneratorService + Dialog
14. InactivityService (auto-lock)
15. ClipboardService (copy + auto-clear)
16. SettingsDialog/VM
17. ExportService + Import/Export dialogs
18. Styles, colors, polish
19. Security review pass
```

This order ensures each layer is testable before the next depends on it.
