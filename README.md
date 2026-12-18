# RAMScope

[Русская версия](README.ru.md) · [Download for Windows x64](https://github.com/BegemotX99/RAMScope/releases/latest) · [Contributor guide](AGENTS.md)

RAMScope helps you decide whether recurring RAM errors point to the same **4 KiB physical page**. It reads Windows hardware events and memory-test reports, groups observations by page frame number (PFN), and lets you review selected pages before requesting an exclusion at boot.

**Windows 10 or 11 x64 · .NET Framework 4.8 · English and Russian · Portable, unsigned EXE**

> **Start with the report.** A faulty module can corrupt data. Back up important files and repeat a memory test at stock settings. Page exclusion is a temporary workaround. A critical error or failures across many pages call for hardware diagnosis.

![Synthetic example of repeated WHEA events and Memtest86+ pages. The last page is outside current RAM and cannot be selected.](docs/pages.png)

*Illustrative data only. Do not copy these addresses to your system.*

## Interface language

Use the **language menu in the upper right**. The first launch uses **Automatic (Windows)**. Russian Windows display languages select Russian. All other display languages select English. The button shows the active language, for example **Auto · EN**. The Windows display language is independent of the regional number format and the keyboard layout.

- Choose **English** or **Русский** to switch immediately. The current time period, loaded reports, individual addresses and checked pages stay in place. Switching languages does not run a new scan or change boot settings.
- Choose **Automatic (Windows)** or **Авто (Windows)** to detect the display language again. Automatic mode also checks it on the next launch.
- The application saves the language mode in `%LOCALAPPDATA%\RAMScope\language.txt` when you select a mode. It applies to the current Windows account across upgrades. A missing or invalid preference uses Automatic. If saving fails, RAMScope warns you and keeps the choice for this session.

The detailed report, future TXT exports, validation messages and elevated review use the chosen language. Previously saved reports stay unchanged. Windows owns the native file picker, UAC prompts and system error details, which can still appear in the Windows language. The UI language does not change the supported diagnostic input formats.

## Quick start

1. Open [Releases](https://github.com/BegemotX99/RAMScope/releases/latest) and download `RAMScope.exe` and `SHA256SUMS.txt`. Compare the output of `Get-FileHash .\RAMScope.exe -Algorithm SHA256` with the EXE entry. A matching hash checks the download against that release. The binary does not carry an Authenticode signature.
2. Run the EXE as a regular user. It reads the last 30 days of the local System log by default. Select 7, 30, 90 days or the retained log. Each query stops after the newest 50,000 WHEA events and reports the limit if reached.
3. Double-click a page number to inspect the source records and offsets. Open **Report and export** to review skipped events, memory details, timestamps and the last detailed Windows Memory Diagnostic result. Save a UTF-8 text copy if needed.
4. If WHEA has no usable physical addresses, use a bootable memory test. RAMScope's optional buffer test has limited coverage. It has no driver, background service, telemetry or automatic restart.

| English control | Russian control | Meaning |
| --- | --- | --- |
| Refresh WHEA | Обновить WHEA | Re-read the selected period and clear the selection. Imported observations stay until removed. |
| Import MemTest86 | Импорт MemTest86 | Load an HTML or text report. Click the import status below the table to clear imported data. |
| Enter addresses | Ввести адреса | Enter physical byte addresses or choose PFNs. These are different units. |
| Report and export | Отчёт и экспорт | Open the detailed report and save as TXT. |
| Review and exclude… | Проверить и исключить… | Request an elevated preview of selected exclusions. |
| BCD and undo | BCD и отмена | Read the current boot list and review undo if a matching snapshot exists. |
| Cancel | Отмена | Cancel without applying the proposed change. |

## Memory diagnostics in 1.3

### Watch new errors and find affected addresses

- **Watch WHEA** starts a local System log subscription while RAMScope is open, including when minimized. It groups bursts of new memory events and refreshes the table, retaining eligible checked pages. **Stop WHEA** ends the subscription. Each launch starts with monitoring off. Under **Settings** you can mute Windows notifications. Windows notification policies may also suppress them.
- **History** plots memory records by local calendar date for the selected window, up to the last 366 dates. A day with no matching records can reflect log rollover, missing data or a powered-off PC. Imported reports and manual entries stay out of the graph.
- **RAM map** groups physical pages into cells. Hover for the PFN range and number of distinct reported pages. Click repeatedly to zoom to one page, then right-click to reset. Red marks a critical record, amber marks repeats and blue marks a single report or listed PFN. Large cells can include both RAM and gaps. The colors summarize evidence and do not authorize an exclusion.

[Daily history](docs/history.png) · [Address map](docs/map.png) · [Dark theme](docs/dark.png)

### DIMMs, native timings and latency

Open **DIMMs** for populated slots, capacity, manufacturer, model and configured / rated speed in MT/s. The nominal DDR clock in MHz is half the configured data rate. Firmware sometimes omits or mislabels fields. A memory record links to the current SMBIOS Type 17 slot only when a valid [WHEA ModuleHandle](https://learn.microsoft.com/en-us/windows-hardware/drivers/ddi/ntddk/ns-ntddk-_whea_memory_error_section_validbits) matches uniquely. Check whether modules moved since that event. A slot match is a lead for testing.

| Reading | How to interpret it |
| --- | --- |
| Firmware timings in cycles | RAMScope reads SMBIOS OEM strings and queries Lenovo, HP and Dell BIOS WMI providers directly. Numeric fields can include CL, tRCD, tRP, tRAS and command rate. Auto, missing and conflicting values remain unknown. Firmware settings can differ from values trained at boot. |
| DDR4 SPD | On firmware exposing the [OEM Type 130 layout](https://github.com/acidanthera/OpenCorePkg/blob/master/Include/Apple/IndustryStandard/AppleSmBios.h), RAMScope checks the complete 128-byte base block, CRC and module handle. Supported CL values and minimum tAA, tRCD, tRP and tRAS in ns describe the module's capabilities. |
| **Stress test → Measure latency** | A 128 MiB randomized dependent-read test uses one warmup and the median of three measured traversals. Results include cache, CPU and Windows effects. Use the same settings and background load for comparisons. |

All three paths run inside RAMScope without CPU-Z, report imports or a kernel driver. On boards without the required firmware data, active controller timings remain unavailable. No timings are inferred from speed or part number.

### Test memory and compare results

**Save your work first.** An unstable computer can hang or restart under load. **Stress test** offers 64–4096 MiB and 1–20 passes. It restricts the buffer to half of the smaller available RAM and remaining commit budget, with a 512 MiB reserve. Each pass fills and verifies zeroes, ones, two alternating patterns and two index-based patterns. Stop at any time. A mismatch stops the test and reports a buffer offset, expected word and observed word. Never enter that virtual offset into BCD. A successful run covers only the allocated buffers.

1. Before changing hardware, select **Compare → Save snapshot**. A local `.ramscope` file records the scan time, period, completeness and source flags, unresolved count and PFN counts. It excludes raw events, serial numbers and report paths.
2. After repair, check the same PC again. Use **Compare with current** to open the earlier file, or **Compare two files** to pick both in chronological order.
3. Look for new pages, pages in both snapshots and pages no longer observed. Overlapping windows may repeat earlier events. Moving modules can remap addresses. A missing PFN alone does not prove a repair.

### Verify after a restart

Choose **Restart** in Windows, then **After restart** in RAMScope. A read-only elevated window compares the current BCD list, a matching RAMScope journal timestamp, estimated kernel start, physical memory ranges, Windows PFA data and retained WHEA observations since startup. Each PFN shows map visibility and recent record count. Missing journal data, fast startup, clock changes or log limits can affect the result. A visible page warrants review. A gap can have other causes. These are independent checks and cannot prove how the kernel allocator treats a specific PFN.

### Appearance and updates

**Settings** stores the theme, Windows notification preference and automatic download choice in `%LOCALAPPDATA%\RAMScope\options.txt`. Diagnostics are local. Network access for updates starts only on **Check and download** or after you opt into checks at startup. Elevated sessions skip downloads.

RAMScope checks [stable GitHub releases](https://docs.github.com/en/rest/releases/releases), verifies both asset digests, the SHA-256 list, assembly identity, version and architecture, then stores the portable EXE in `%LOCALAPPDATA%\RAMScope\Updates\vX.Y.Z\RAMScope.exe`. Open that file yourself to switch versions. The existing copy stays in place. Checksums from the same release do not provide independent publisher authentication. No reports or hardware inventories are uploaded.

## What counts as evidence

| Input | Interpretation |
| --- | --- |
| ECC and WHEA | IDs 23 and 47 describe corrected memory events. IDs 22 and 46 are fatal. RAMScope checks the physical-address validity flag and the address mask when present. SMBIOS reports firmware information and cannot prove ECC is active. |
| Other Windows records | IDs 1, 2, 48 and 49 need a supported CPER v2 memory section. A raw machine-check address alone cannot select a page. Simulated, informational and truncated records are excluded when identified. A Windows diagnostic count is shown as a count. |
| Non-ECC RAM | Windows may never receive corrected memory addresses. Import an offline test from the same machine and memory layout. An empty WHEA report does not prove the RAM is healthy. |
| PassMark MemTest86 | Accepts English `[Data Error]` lines containing Test, Address, Expected and Actual and standalone `badmemorylist` lines. Data errors from tests 1–5 and 7–12 can supply page candidates. Other tests are report-only. A summary with just lowest and highest addresses is insufficient. |
| Memtest86+ | Select **Bad Pages** in the test's error reporting menu. Import text headed `Bad pages` or select **Enter addresses → Page frame numbers (PFNs)**. Merged ranges can include healthy pages. Check each candidate independently. |

The importer accepts HTML, HTM, TXT and LOG files up to 16 MiB. It treats them as text. Some reports include only the last errors. A repeated import of the same file contents is rejected during the current session. Separate reports can still describe the same event. Keep private reports local.

Use hexadecimal values beginning with `0x`, separated by spaces. Manual PFN input also understands two dots between endpoints and accepts up to 256 values. For physical byte addresses RAMScope calculates `PFN = floor(address / 4096)`. It keeps distinct offsets in details. For a PFN it performs no further division. Never use application virtual addresses, Expected or Actual values as physical addresses.

## Optional boot exclusion

1. Check that each page recurs on the **current hardware configuration**. Moving DIMMs, changing firmware settings or replacing memory can change the address mapping. A PFN cannot identify a DIMM by itself. The tool cannot authenticate the origin of a report.
2. Select only verified pages. The default selection is empty. RAMScope excludes the first 1 MiB from selection and checks that each whole page is in the current Windows physical RAM map. Unsupported map formats prevent writes. The tool limits one operation to 64 pages and the BCD list to 1,024 entries.
3. Click **Review and exclude…**, check the PFNs and choose **Continue**. Windows may request administrator approval. Inspect **CURRENT**, **ADD** and **AFTER THE CHANGE**. Both acknowledgements and a final click on **Exclude pages** are required.
4. The shared `{badmemory}` object affects Windows boot. RAMScope merges existing PFNs, sets `badmemoryaccess` to `no` for **the entire list**, exports a backup before writing and checks the result again. An explicit override in `{current}`, an unexpected state or failed verification can prevent the operation. It never disables BitLocker or Secure Boot. Have your recovery key available when encryption is enabled.
5. After a verified change restart Windows manually. Review BCD and retest. A saved entry alone does not establish that the running OS excluded the page. Firmware patrol scrubbing can still report errors. The automatic WHEA registry list is displayed separately and never changed.

![Synthetic confirmation dialog showing the previous list, a proposed PFN and the resulting boot settings](docs/review.png)

## Undo and recovery

After hardware repair, open **BCD and undo**, check the proposed rollback, confirm both acknowledgements and choose **Restore settings**. Repeat for earlier changes in reverse order. Restart manually. Undo restores the two tracked values only when the current settings match the journal. It preserves pre-existing PFNs and distinguishes unset, yes and no.

Each change saves a protected folder under `%ProgramFiles%\RamScope\Backups` with a UTC timestamp. `backup.bcd` is the full export. The first and second lines of `before-and-after.txt` hold the original and planned values in the form `access|PFNs`. An empty list means the list was absent. `default` means no explicit access value. Keep these files private.

**If rollback cannot be confirmed, stop before restarting.** Review the two settings with an administrator. If Windows cannot start, use Windows Recovery Environment and the saved plan with a qualified technician. Avoid restoring a whole store over unrelated boot changes. A crash or power loss can interrupt multi-step BCD operations.

## Build and test

Use PowerShell on Windows x64 with .NET Framework 4.8 and a stable .NET SDK 8 or newer. The build uses the SDK's Roslyn compiler and local Framework assemblies. It downloads no NuGet packages.

```powershell
.\Build.ps1 -Test
.\bin\TestRamScope.exe --screens .\bin\screens
```

The application is `bin\RamScope.exe`. The rendering checks save synthetic previews under `bin\screens\en` and `bin\screens\ru`. Pass `--scan` to the test runner for an optional read-only local check. The automated suite simulates boot configuration changes, including rollback failures. It does not certify real boot behavior. See [AGENTS.md](AGENTS.md) for the source map and development safeguards.

## References

- Microsoft documents [WHEA memory fields](https://learn.microsoft.com/en-us/windows-hardware/drivers/ddi/ntddk/ns-ntddk-_whea_memory_error_section), [record flags](https://learn.microsoft.com/en-us/windows-hardware/drivers/ddi/ntddk/ns-ntddk-whea_error_record_header_flags), [PFA lists](https://learn.microsoft.com/en-us/windows-hardware/drivers/whea/how-to-manage-the-pfa-memory-list) and [BCDEdit risks](https://learn.microsoft.com/en-us/windows-hardware/drivers/devtest/bcdedit--set).
- The importers follow the [PassMark report format](https://www.memtest86.com/Sample_MemTest86_Report.html), [test descriptions](https://www.memtest86.com/tech_individual-test-descr.html) and the [Memtest86+ Bad Pages output](https://github.com/memtest86plus/memtest86plus/blob/main/app/badram.c). RAMScope is independent of both projects and bundles neither tester.
