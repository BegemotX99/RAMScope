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

## Для русскоязычных участников

Работайте из корня проекта. Соберите программу командой `.\Build.ps1 -Test`, затем проверьте окна через `.\bin\TestRamScope.exe --screens .\bin\screens`. Проверьте снимки на обоих языках. Строки приложения находятся в `src/Strings.cs`. Смена языка должна сохранять исходные адреса и выбор пользователя. Не переводите значения BCD, поля импорта и формат журнала отката. Параметр `--scan` читает локальный журнал. Не публикуйте его вывод, резервные копии BCD и сведения о реальном оборудовании.

Проверяйте запись и откат на тестовой реализации IStore. Сохраняйте права обычного пользователя при запуске, повторную проверку адресов, отдельное подтверждение и возможность отмены. При расхождении текущей конфигурации с ожидаемой остановите запись. Для каждой исправленной ошибки добавляйте воспроизводимый тест. При изменении поведения обновляйте обе версии руководства и описание релиза.
