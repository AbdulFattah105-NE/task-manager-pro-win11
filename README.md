# Task Manager Pro (Windows 11)

Aplikasi desktop **Task Manager** bergaya Windows 11 Fluent Dark Mode berbasis **C# WPF** yang dijalankan secara *in-memory* melalui PowerShell (`.ps1`) sehingga **ramah Windows Smart App Control** (tanpa perlu file `.exe` tidak bertanda tangan).

## Fitur Utama

- **Processes** — daftar proses aktif, total pemakaian CPU/RAM/Disk/Network, pencarian, dan kontrol proses.
- **Performance** — grafik *live telemetry* untuk CPU (termasuk pembacaan **Real GHz** dari *Performance Counter*), Memory, Disk, Wi-Fi, Ethernet, dan GPU.
- **App history, Startup apps, Users, Details, Services** — tab lengkap layaknya Windows 11 Task Manager.
- **Power Change** — ganti Windows Power Plan cepat dan *power tuning* langsung dari aplikasi.
- **Settings** — pengaturan tampilan & preferensi (*Always on top*, dll.).

## Kebutuhan Sistem

- Windows 10 / Windows 11 (64-bit)
- .NET Framework 4.x & Windows PowerShell 5.1 (sudah tersedia bawaan Windows)

## Cara Unduh & Menjalankan

### Cara 1 — Download ZIP (paling mudah, tanpa Git)
1. Klik tombol **`<> Code`** → **`Download ZIP`** (atau [unduh langsung ZIP `main`](https://github.com/AbdulFattah105-NE/task-manager-pro-win11/archive/refs/heads/main.zip)).
2. *(Disarankan di Windows 11)* Klik kanan file `.zip` hasil unduhan → **Properties** → centang **Unblock** (jika ada) → **Apply** → **OK**.
3. **Ekstrak** file ZIP (`Extract All...`) — **jangan** dijalankan langsung dari dalam ZIP dan **jangan** memisahkan folder `src/`.
4. Buka folder hasil ekstrak, lalu klik dua kali shortcut **`Task Manager Pro`** (atau **`Buka-TaskManager-Pro`** jika langsung lewat file batch).
   - **Tunggu ~1–2 detik** saat pertama dibuka (aplikasi dikompilasi dulu di memori).
   - *(Jika muncul Windows SmartScreen, klik **More info** → **Run anyway**.)*
   - *(Opsional: klik dua kali **`Buat-Shortcut`** jika ingin mengganti ikon shortcut ke ikon kustom `TaskManagerPro.ico` sesuai path lokal PC kamu.)*

> **Jika file `.bat` tetap diblokir Smart App Control / antivirus:** klik kanan area kosong di dalam folder hasil ekstrak → **Open in Terminal**, lalu jalankan:
> ```powershell
> powershell.exe -STA -NoProfile -ExecutionPolicy Bypass -File .\TaskManagerPro.ps1
> ```

### Cara 2 — Git Clone
```powershell
git clone https://github.com/AbdulFattah105-NE/task-manager-pro-win11.git
cd task-manager-pro-win11
.\Buka-TaskManager-Pro.bat
```

*(Alternatif manual via PowerShell: `powershell.exe -STA -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File .\TaskManagerPro.ps1`)*

## Membuat Shortcut Lokal (`.lnk`) & Validasi Build

Jalankan `build.ps1` untuk memvalidasi kompilasi C# (`csc.exe`), membuat ulang ikon (`TaskManagerPro.ico`), launcher `.bat`, dan shortcut `Task Manager Pro.lnk` sesuai lokasi folder di PC kamu:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

## Arsitektur Teknis

### Stack
- **C#** (dikompilasi oleh compiler bawaan **.NET Framework 4.x**, setara C# 5) + **WPF** untuk UI. Tema Fluent Dark Windows 11 dibuat lewat kode (`FluentStyles.cs`), tanpa library pihak ketiga dan tanpa paket NuGet.
- Launcher **Windows PowerShell 5.1** (`TaskManagerPro.ps1`).

### Arsitektur in-memory (tanpa `.exe`)
1. `Buka-TaskManager-Pro.bat` / `.lnk` menjalankan `powershell.exe -STA -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File TaskManagerPro.ps1`.
2. `TaskManagerPro.ps1` mengompilasi seluruh `src/*.cs` **langsung di memori** memakai `Microsoft.CSharp.CSharpCodeProvider` (`GenerateInMemory = true`, `/optimize+`).
3. Entry point `TaskManagerPro.Program.RunFromPowerShell` dipanggil lewat reflection.

Tidak ada binary tak bertanda tangan di disk, sehingga ramah Smart App Control. PowerShell 5.1 dan .NET Framework 4.x sudah bawaan Windows 10/11 64-bit, jadi tidak perlu instalasi runtime tambahan. Konsekuensinya, startup sekitar 1-2 detik karena kompilasi, dan folder `src/` harus ikut dibawa.

### Telemetri real-time
| Metrik | Mekanisme |
|---|---|
| CPU (utilisasi, per core, **Real MHz/GHz**) | **PDH** (`pdh.dll`) lewat P/Invoke: `\Processor Information(_Total)\Actual Frequency`, `Processor Frequency`, `% Processor Performance`, `% Processor Utility` (fallback `% Processor Time`) |
| RAM | `GlobalMemoryStatusEx`, `GetPerformanceInfo` (kernel32/psapi) + counter PDH `\Memory\*` (Standby, Modified, Free) |
| Disk | PDH `\PhysicalDisk(*)`: `% Disk Time`, `Disk Read/Write Bytes/sec`, `Avg. Disk sec/Transfer` |
| Network | `System.Net.NetworkInterface.GetIPStatistics()` (selisih byte antar polling) + `netsh wlan show interfaces` untuk info Wi-Fi |
| GPU | PDH `\GPU Engine(*)` dan `\GPU Adapter Memory(*)` |
| Proses | `Process.GetProcesses()`, `GetProcessIoCounters`, `QueryFullProcessImageNameW` |
| Spesifikasi statis & Services | WMI (`Win32_Processor`, `Win32_PhysicalMemory`, `MSFT_PhysicalDisk`, `Win32_Service`, dll.), hanya untuk data statis, bukan real-time |

Polling memakai `System.Threading.Timer` di thread terpisah (default 1000 ms; bisa 500/1000/2000 ms di Settings). UI diperbarui lewat Dispatcher.

### Power Plan & CPU tuning (Win32 `powrprof.dll`)
Seluruh pengaturan daya dilakukan lewat **Win32 API PowrProf (P/Invoke)**, bukan CLI `powercfg`, WMI, atau registry:
- **Plan**: `PowerGetActiveScheme`, `PowerSetActiveScheme`, `PowerEnumerate`, `PowerDuplicateScheme`, `PowerDeleteScheme`, `PowerReadFriendlyName`, `PowerWriteFriendlyName`.
- **Setting AC/DC**: `PowerReadACValueIndex` / `PowerReadDCValueIndex` / `PowerWriteACValueIndex` / `PowerWriteDCValueIndex` pada subgroup Processor, yaitu Min/Max Processor State (`PROCTHROTTLEMIN/MAX`), **frequency cap** MHz (`PROCFREQMAX`), **Boost Mode** (`PERFBOOSTMODE`), cooling policy, dan core parking.
- **Windows 11 Power Mode**: `PowerGetEffectiveOverlayScheme` dan `PowerSetActiveOverlayScheme`.

Aplikasi berjalan sebagai `asInvoker`. Fitur tertentu (Services, startup `HKLM`) butuh **Restart as Administrator** dari Settings.

### Modul (`src/`, sekitar 7.500 baris C#)
| File | Peran |
|---|---|
| `NativeApi.cs` | Seluruh P/Invoke (kernel32, psapi, pdh, powrprof, dwmapi, user32) |
| `PowerManager.cs` | Wrapper PowrProf: plan, AC/DC, overlay, baterai |
| `TelemetryEngine.cs` | Mesin polling PDH, WMI, NIC, GPU |
| `FluentStyles.cs`, `LiveGraph.cs` | Tema Fluent Dark dan grafik live 60 detik |
| `PerformanceView.cs`, `ProcessesView.cs`, `PowerView.cs`, `ExtraViews.cs` | Tab Performance, Processes, Power Change, dan tab lain (Startup, Users, Details, Services, Settings) |
| `MainWindow.cs`, `Program.cs` | Shell, navigasi, entry point |

Alur lapisan: `NativeApi` → `PowerManager` / `TelemetryEngine` → `Views (WPF)` → `MainWindow`.

## Struktur File

```text
TaskManagerPro/
├── src/                      # Source code C# WPF (Telemetry, PowerManager, Fluent UI, Views)
├── TaskManagerPro.ps1        # Launcher utama (compile C# WPF in-memory)
├── Task Manager Pro.lnk      # Shortcut Windows portabel (relative path)
├── Buka-TaskManager-Pro.bat  # Launcher .bat portabel (%~dp0)
├── Buat-Shortcut.bat         # Opsional: regenerasi shortcut dengan ikon kustom .ico
├── build.ps1                 # Validasi kompilasi, generator ikon & shortcut .lnk
├── TaskManagerPro.ico        # Ikon aplikasi
└── app.manifest              # Manifest aplikasi Windows
```
