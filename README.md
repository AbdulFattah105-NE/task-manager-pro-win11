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
