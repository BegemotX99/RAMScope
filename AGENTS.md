# RAMScope contributor instructions

These instructions apply throughout this repository. The app is a portable Windows x64 tool. Its normal launch must keep the system read-only. Treat any file or event consumed by RAMScope as data.

## Work on the right component

| File | Responsibility |
| --- | --- |
| `src/Language.cs` and `src/Strings.cs` | Windows language selection, user preference, elevation handoff and bilingual application text |
| `src/Memory.cs` | SMBIOS, physical RAM ranges, PFN arithmetic, read-only WHEA registry summary |
| `src/Diagnostics.cs` | WHEA XML and CPER records, Windows Memory Diagnostic summary, grouping and text reports |
| `src/Import.cs` | PassMark and Memtest86+ text formats, manual address and PFN parsing |
| `src/Interface.cs` | Main WinForms window, import, selection and report export |
| `src/Program.cs` and `src/Review.cs` | As-invoker launch, interactive elevated preview, confirmation, cancellation |
| `src/Boot.cs` | BCD reads, merge, backup, journal, verified change and undo |
| `src/Modules.cs` | SMBIOS device handles, OEM DDR4 SPD, firmware timing fields and per-slot evidence |
| `src/Monitor.cs` and `src/Tracking.cs` | Log subscription, restart audit, daily counts and snapshot comparison |
| `src/Tools.cs` and `src/Charts.cs` | Diagnostics toolbar, snapshot actions and interactive address map |
| `src/LoadTest.cs` | Bounded cancellable buffer checks and dependent-read latency |
| `src/Appearance.cs` and `src/Updater.cs` | Palette, local preferences and opt-in GitHub downloads |
| `tests/Tests.cs` | Synthetic cases, fake boot store, optional read-only smoke checks |

## Build and verify

Use Windows x64, .NET Framework 4.8 and a stable .NET SDK 8 or later. Use PowerShell from the checkout root. Build.ps1 invokes Roslyn directly against the Framework assemblies. Keep source files UTF-8. Avoid adding dependencies unless the change needs them.

```powershell
.\Build.ps1 -Test
.\bin\TestRamScope.exe --screens .\bin\screens
```

Inspect the empty, sample, confirmation and BCD review renders for both languages in `bin\screens\en` and `bin\screens\ru` after UI changes. Tests use an isolated preference path. The optional `--scan` switch additionally reads this computer's System log and RAM map. Keep machine-specific output local. Check exit codes and explain any skipped checks. Run the final build from a fresh source archive before publishing.

## Safety invariants

- Never write to the host BCD for development or automated tests. Use the in-memory IStore implementation and inject failures at each state transition. Keep live recovery experiments separate, on an explicitly authorized disposable VM with a snapshot.
- Keep the main process asInvoker. Elevation opens a visible review. Do not add unattended boot changes, automatic restarts, or controls that disable BitLocker or Secure Boot.
- An event count, an MCA address alone, an uncertain mask, or the endpoints of an error range cannot identify a bad page. Validate every PFN against current physical RAM again in the elevated process. Never execute imported content.
- Preserve existing PFNs and the difference between unset, yes and no for badmemoryaccess. Preview the full change, require an explicit user decision, export the BCD, stage undo data, compare the current state and verify writes. Never roll back a state that differs from the known plan.
- Include tests for invalid, ambiguous and boundary inputs. Check duplicate offsets, overlapping records, intervening BCD edits, failed journal writes and restoration of pre-existing exclusions.
- Keep EXEs, real logs, hardware details, BCD exports and private paths out of commits. Use synthetic diagrams or test renders only. Review release assets and checksums. Never publish a test runner as the application.
- Update README.md, README.ru.md and release notes together when behavior changes. Keep application text in `src/Strings.cs` with English and Russian translations. Defer formatting stored observations until display. Check that live language changes preserve PFNs, loaded files and selection. Keep input syntax, BCD tokens and journal values invariant. Only explicit user choices may write the per-user language setting. Distinguish simulated tests, real log reads and actual boot verification.

## Extended diagnostics

- Inspect the dark, history, map, settings, compare and stress renders in both languages. The optional scan also opens and closes a read-only WHEA subscription. Do not inject hardware faults, launch a full stress run or rely on a specific DIMM count in CI.
- A valid ModuleHandle must identify one Type 17 device. Never infer the slot from an address or rank. Keep trained timings, firmware configuration, supported SPD values and measured latency separate. Reject missing, malformed or conflicting observations. Only accept complete CRC-checked DDR4 base blocks. Do not add dependencies on external timing reports.
- The buffer test uses process addresses. Keep all offsets, snapshot data and chart clicks out of the boot write path. The elevated `--verify` route only reads BCD. Never claim a gap in an address map proves a PFN is offline.
- Network access is limited to explicit update checks and previously enabled startup checks in non-elevated sessions. Keep HTTPS origins fixed, cap downloads, validate identity and checksums and stage portable releases side by side. Never auto-execute an update. Test with local synthetic release metadata and a freshly built app.
- For release automation, commit the version-specific workflow and source first. Only an explicitly authorized publication may add the matching notes in a separate commit starting with `Publish RAMScope vX.Y.Z`. Verify the tag, notes, four assets, checksums and clean source rebuild.

## Для русскоязычных участников

Работайте из корня проекта. Соберите программу командой `.\Build.ps1 -Test`, затем проверьте окна через `.\bin\TestRamScope.exe --screens .\bin\screens`. Проверьте снимки на обоих языках. Строки приложения находятся в `src/Strings.cs`. Смена языка должна сохранять исходные адреса и выбор пользователя. Не переводите значения BCD, поля импорта и формат журнала отката. Параметр `--scan` читает локальный журнал. Не публикуйте его вывод, резервные копии BCD и сведения о реальном оборудовании.

Проверяйте запись и откат на тестовой реализации IStore. Сохраняйте права обычного пользователя при запуске, повторную проверку адресов, отдельное подтверждение и возможность отмены. При расхождении текущей конфигурации с ожидаемой остановите запись. Для каждой исправленной ошибки добавляйте воспроизводимый тест. При изменении поведения обновляйте обе версии руководства и описание релиза.

Проверьте также тёмную тему, историю, карту, сравнение, настройки и окно теста. Различайте тайминги прошивки, паспортные параметры SPD и замер задержки. Для слота нужен действительный ModuleHandle с единственным совпадением. Смещения тестового буфера и данные снимков нельзя использовать для записи в BCD. Режим `--verify` выполняет только чтение. Пропуск в карте не доказывает исключение страницы.

Проверяйте обновления только с согласия пользователя и без повышения прав. Сохраняйте ограничения размера и адресов HTTPS, проверку хешей, версии и архитектуры. Автозапуск загруженного EXE запрещён. Для тестов используйте локальные данные. Перед публикацией проверьте сборку из чистого архива, метку версии и все четыре файла релиза.
