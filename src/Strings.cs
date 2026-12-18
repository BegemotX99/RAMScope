// Application-owned text. Input tokens, event fields and BCD values are deliberately invariant.
namespace RamScope {
    static class T {
        static string Pick(string en,string ru) { return Language.Russian ? ru : en; }

        // Boot configuration and history
        public static string BcdInvalid => Pick("The BCD list is nonstandard or too long. Changes are blocked.","Нестандартный или слишком большой список BCD. Изменения запрещены.");
        public static string BcdUnknown => Pick("Unrecognized BCD entry.","Неизвестная запись BCD.");
        public static string DefaultSetting => Pick("default","по умолчанию");
        public static string NoEntries => Pick("no entries","нет записей");
        public static string ChoosePages => Pick("Select 1 to 64 pages from the current physical RAM map.","Выберите от 1 до 64 страниц из текущей карты ОЗУ.");
        public static string AlreadyListed => Pick("All selected pages are already listed in BCD.","Все выбранные страницы уже перечислены в BCD.");
        public static string AdminRequired => Pick("Administrator privileges are required.","Нужны права администратора.");
        public static string ReadAdmin => Pick("Administrator privileges are required to read BCD.","Для чтения BCD нужны права администратора.");
        public static string WmiUnavailable => Pick("WMI did not return the BCD settings.","Служба WMI не вернула параметры BCD.");
        public static string EmptyElement => Pick("Empty BCD element.","Пустой элемент BCD.");
        public static string BcdMismatch => Pick("BCDEdit and WMI disagree. Changes are blocked.","Показания BCDEdit и WMI не совпали. Запись запрещена.");
        public static string CurrentOverride => Pick("The {current} boot entry has its own memory settings. Review them before proceeding.","В {current} заданы отдельные настройки памяти. Сначала проверьте их вручную.");
        public static string BackupInvalid => Pick("Could not verify the BCD backup.","Резервную копию BCD проверить не удалось.");
        public static string ChangedSincePreview => Pick("BCD has changed since the preview. Refresh and review again.","BCD изменён после просмотра. Обновите данные.");
        public static string ListMismatch => Pick("The page list does not match the plan.","Список PFN не совпал с планом.");
        public static string VerificationFailed => Pick("The BCD settings read back do not match the plan.","Контрольное чтение BCD не совпало с планом.");
        public static string UnexpectedState => Pick("BCD is in an unexpected state.","Обнаружено другое состояние BCD.");
        public static string RollbackFailed => Pick("\r\nRollback could not be verified. Check BCD before restarting. ","\r\nОткат не подтверждён. Проверьте BCD до перезагрузки. ");
        public static string OriginalVerified => Pick("\r\nThe original settings have been verified.","\r\nПроверено, исходное состояние сохранено.");
        public static string JournalInvalid => Pick("The change journal is damaged.","Журнал изменений повреждён.");
        public static string UnknownChange => Pick("The journal contains an unrecognized change.","Журнал содержит неизвестное изменение.");
        public static string LinkedFolder => Pick("Links cannot be used as backup folders.","Каталог-ссылка недопустим для резервных копий.");
        public static string JournalSize => Pick("The change journal is too large.","Журнал изменений слишком велик.");
        public static string SettingsChanged => Pick("The settings changed. Check them again.","Настройки изменились. Повторите проверку.");
        public static string InvalidPlan => Pick("Invalid change plan.","Недопустимый план.");
        public static string UndoConflict => Pick("BCD or the journal changed. Undo stopped.","BCD или журнал изменился. Отмена остановлена.");
        public static string JournalVerification => Pick("Could not verify the undo journal.","Не удалось проверить журнал отмены.");
        public static string BackupSaved => Pick("The BCD backup and plan are saved in ","Копия BCD и план сохранены в ");
        public static string RecoveryTip => Pick("\r\nIf a write was interrupted, compare both values with the first line of before-and-after.txt.","\r\nЕсли запись прервалась, сверьте оба параметра с первой строкой before-and-after.txt.");

        // Findings and report
        public static string CriticalPrefix => Pick("CRITICAL  ","КРИТИЧНО  ");
        public static string OutsideMap => Pick("Outside RAM map","Вне карты ОЗУ");
        public static string Critical => Pick("Critical","Критическая");
        public static string CheckRange => Pick("Verify range","Проверить диапазон");
        public static string ManualEntry => Pick("Manual entry","Введено вручную");
        public static string PageList => Pick("PFN list","Список PFN");
        public static string Repeated => Pick("Repeated","Есть повторы");
        public static string CheckAgain => Pick("Retest","Перепроверить");
        public static string PfnOnly => Pick("PFN only","только PFN");
        public static string IncompleteLog => Pick("The WHEA log could not be read in full. ","Журнал WHEA прочитан не полностью. ");
        public static string CriticalCount => Pick("Critical memory records — ","Критических записей памяти — ");
        public static string ProtectFiles => Pick(". Back up your files and check the hardware.",". Сохраните данные и проверьте оборудование.");
        public static string ExclusionUnavailable => Pick("Page exclusion is unavailable. ","Блокировка недоступна. ");
        public static string WindowsBad => Pick("The last Windows memory test reported bad pages (","Последняя диагностика Windows обнаружила проблемные страницы (");
        public static string WindowsDetails => Pick("). See the report for details.","). Подробности есть в отчёте.");
        public static string ParseCount => Pick("Some events could not be parsed (","Не удалось разобрать часть событий (");
        public static string Incomplete => Pick("). Results are incomplete.","). Результат неполный.");
        public static string FilteredRecords => Pick("Unreliable or simulated WHEA records were excluded. See the report for details.","Записи WHEA с недостоверными или тестовыми данными исключены. Подробности в отчёте.");
        public static string NoErrors => Pick("No RAM error addresses found. This does not confirm that the memory is healthy.","Адреса ошибок ОЗУ не найдены. Это не гарантирует исправность памяти.");
        public static string NoPageCount => Pick("Records without an exact page — ","Записей без точной страницы — ");
        public static string DetailsHint => Pick(". See the report for details.",". Подробности есть в отчёте.");
        public static string ManyPages => Pick("Errors span many pages. Check the modules and memory settings before changing BCD.","Ошибки на многих страницах. Проверьте модули и настройки памяти до изменения BCD.");
        public static string Retest => Pick("Verify the addresses with another test. Page exclusion cannot repair faulty memory.","Сверьте адреса с повторным тестом. Блокировка страницы не устраняет неисправность.");
        public static string ReportHeading => Pick("RAMScope    /    Memory diagnostics","RAMScope    /    Диагностика оперативной памяти");
        public static string Period => Pick("WHEA period    ","Период WHEA    ");
        public static string Total => Pick("WHEA events    ","Всего WHEA    ");
        public static string Others => Pick("    Other events    ","    Прочие    ");
        public static string NoSection => Pick("    No recognized memory section    ","    Без распознанной секции памяти    ");
        public static string ParsingErrors => Pick("    Parsing errors    ","    Ошибки разбора    ");
        public static string ExcludedCount => Pick("Simulated, informational or incomplete CPER records excluded    ","Тестовых, информационных или неполных записей CPER исключено    ");
        public static string EventIds => Pick("WHEA event IDs    ","Коды WHEA    ");
        public static string EventTypes => Pick("IDs 23 and 47 describe corrected memory errors. IDs 22 and 46 are fatal. IDs 48 and 49 require a CPER section.","Типы 23 и 47 — исправленные ошибки памяти. 22 и 46 — фатальные. 48 и 49 проверяются по секции CPER.");
        public static string EvidenceHint => Pick("Records without a verified physical address cannot be selected. Repetition alone does not diagnose a faulty module.","Записи без подтверждённого физического адреса не участвуют в выборе. Повтор не доказывает дефект модуля.");
        public static string LastTest => Pick("Last detailed Windows Memory Diagnostic result in the retained log","Последний подробный тест Windows за всё время журнала");
        public static string CountHint => Pick("The test count contains no addresses. Run a bootable memory test for more details.","Счётчик ошибок теста не содержит адресов. Используйте для уточнения загрузочный тест.");
        public static string NoMap => Pick("RAM map unavailable. ","Карта ОЗУ недоступна. ");
        public static string RamMap => Pick("Physical RAM map    ","Текущая карта ОЗУ    ");
        public static string MapRangeHint => Pick(" ranges. The first 1 MiB cannot be selected."," диапазонов. Первые 1 МиБ исключены из выбора.");
        public static string PagesHeading => Pick("PAGES    /    4096 bytes","СТРАНИЦЫ    /    4096 байт");
        public static string NoPfns => Pick("No confirmed page numbers.","Нет подтверждённых номеров страниц.");
        public static string PageColumns => Pick("PFN  |  Range  |  Records excluding PFN lists  |  Sources  |  Status","PFN  |  Диапазон  |  Записи без строк списка PFN  |  Источники  |  Статус");
        public static string RecordColumns => Pick("MEMORY RECORDS    /    Time or line number  |  Source  |  Address  |  PFN  |  Details","ЗАПИСИ ПАМЯТИ    /    Время или номер строки  |  Источник  |  Адрес  |  PFN  |  Причина");
        public static string NoRecords => Pick("No memory test records.","Нет записей с результатами проверки памяти.");
        public static string MappingHint => Pick("Replacing or moving DIMMs can change the address map. Verify the addresses with a new test before writing BCD.","Адреса после замены или перестановки модулей могли измениться. Сопоставьте их с новым тестом до записи BCD.");
        public static string FullLog => Pick("Entire available log","Весь доступный журнал");
        public static string DayUnit => Pick(" days"," дн.");
        public static string LogLimit => Pick("Only the latest 50,000 events are shown.","Показаны только 50 000 последних событий.");
        public static string NoTest => Pick("No detailed records.","Подробных записей нет.");
        public static string TestUnavailable => Pick("Results unavailable. ","Результаты недоступны. ");
        public static string Completion => Pick("    Completion    ","    Завершение    ");
        public static string PagesTested => Pick("    Pages tested    ","    Проверено страниц    ");
        public static string BadPages => Pick("    Bad pages    ","    Проблемных    ");
        public static string NoCper => Pick(" has no CPER physical address. For diagnosis only."," без физического адреса CPER. Только для диагностики.");
        public static string InvalidBits => Pick("ValidBits does not confirm the address.","Адрес не подтверждён ValidBits.");
        public static string AddressBounds => Pick("Address outside the supported range.","За пределами допустимых адресов.");
        public static string UnclearMask => Pick("The mask does not identify a single page.","Маска не определяет одну страницу.");
        public static string UnknownErrorType => Pick("The error type does not identify a faulty cell.","Тип ошибки не подтверждает дефект ячейки.");
        public static string FatalError => Pick("Fatal error","Фатальная ошибка");
        public static string MemoryRecord => Pick("Memory record","Запись памяти");
        public static string NoMask => Pick("no mask supplied","маска не указана");
        public static string Mask => Pick("mask ","маска ");

        // MemTest86 import
        public static string TooLong => Pick("The list is too long.","Слишком длинный список.");
        public static string HexInput => Pick("Enter space-separated values starting with 0x. Ranges are accepted in PFN mode only.","Укажите значения в формате 0x… через пробел. Диапазоны допустимы только в режиме PFN.");
        public static string InputBounds => Pick("Check the range. Enter up to 256 nonzero values.","Проверьте границы. Допускается до 256 значений без нулевого адреса.");
        public static string Input => Pick("Input","Ввод");
        public static string Manual => Pick("Manual","Вручную");
        public static string RangeCaution => Pick("This Memtest86+ range may include healthy pages.","Диапазон Memtest86+ может включать исправные страницы.");
        public static string TestPfn => Pick("Page number from the memory test.","Номер страницы из теста.");
        public static string TestAddress => Pick("Physical address from the memory test.","Физический адрес из теста.");
        public static string FileLimit => Pick("The report exceeds 16 MiB.","Размер отчёта превышает 16 МиБ.");
        public static string ReportTooLarge => Pick("The report is too large.","Слишком большой отчёт.");
        public static string IncompleteHtml => Pick("Unclosed HTML section. Check the original file.","Незакрытый фрагмент HTML. Проверьте исходный файл.");
        public static string ResultLimit => Pick("More than 20,000 results. Split the log before importing.","Более 20 000 результатов. Разделите журнал.");
        public static string ErrorNumber => Pick("Error ","Ошибка ");
        public static string TestNumber => Pick("Test ","Тест ");
        public static string ReportOnly => Pick(" • No exact location. Report only."," • Без точной локализации, только отчёт.");
        public static string PfnLimit => Pick("The PFN list is too long.","Слишком длинный список PFN.");
        public static string List => Pick("List","Список");
        public static string PfnFromReport => Pick("PFN from the report's badmemorylist. The report may omit errors.","PFN из badmemorylist в отчёте. Возможна неполная выборка ошибок.");
        public static string UnconfirmedPage => Pick("Report only. PFN ","Только отчёт. PFN ");
        public static string UnconfirmedReason => Pick(" was not confirmed by a test with an exact address."," не подтверждён точным тестом.");
        public static string Unsupported => Pick("No supported entries found. Use a report with [Data Error], badmemorylist or Bad Pages. Errors may still exist.","Поддерживаемые строки не найдены. Нужен отчёт с [Data Error], badmemorylist или Bad Pages. Это не доказывает отсутствие ошибок.");

        // Windows and commands
        public static string ReportWindow => Pick("RAMScope   /   Report","RAMScope   /   Отчёт");
        public static string ReportTitle => Pick("Memory report","Отчёт о памяти");
        public static string SaveText => Pick("Save TXT…","Сохранить TXT…");
        public static string TextFilter => Pick("UTF-8 text|*.txt","Текст UTF-8|*.txt");
        public static string Close => Pick("Close","Закрыть");
        public static string InputWindow => Pick("RAMScope   /   Add results","RAMScope   /   Добавить результаты");
        public static string InputTitle => Pick("Memory test values","Значения из теста памяти");
        public static string ByteOption => Pick("Physical byte addresses  •  Address field","Физические адреса в байтах  •  поле Address");
        public static string PfnOption => Pick("Page frame numbers (PFNs)  •  Memtest86+ Bad Pages","Номера страниц PFN  •  Bad Pages в Memtest86+");
        public static string AddressHelp => Pick("Enter space-separated values starting with 0x. Do not use virtual addresses or the Expected and Actual columns.","Введите значения с префиксом 0x через пробел. Не используйте виртуальные адреса программы или данные из столбцов Expected и Actual.");
        public static string PfnHelp => Pick("A PFN already identifies a page. Separate range endpoints with two dots. A range may include healthy pages.","Каждый PFN уже обозначает страницу. Для диапазона введите две точки между PFN. Диапазон может включать исправные страницы.");
        public static string InputHint => Pick("Adding entries to the report leaves Windows settings unchanged.","Добавление в таблицу не меняет конфигурацию Windows.");
        public static string AddToReport => Pick("Add to report","Добавить в отчёт");
        public static string Cancel => Pick("Cancel","Отмена");
        public static string MainTitle => Pick("RAMScope 1.2   /   Memory diagnostics","RAMScope 1.2   /   Диагностика оперативной памяти");
        public static string Subtitle => Pick("MEMORY DIAGNOSTICS","ДИАГНОСТИКА ОЗУ");
        public static string ReadingHardware => Pick("Reading hardware…","Чтение конфигурации…");
        public static string AllTime => Pick("Entire log","Весь журнал");
        public static string Days => Pick(" days"," дней");
        public static string Refresh => Pick("Refresh WHEA","Обновить WHEA");
        public static string Import => Pick("Import MemTest86","Импорт MemTest86");
        public static string EnterAddresses => Pick("Enter addresses","Ввести адреса");
        public static string ManualSource => Pick("Manual input","Ручной ввод");
        public static string Manage => Pick("BCD and undo","BCD и отмена");
        public static string ReportExport => Pick("Report and export","Отчёт и экспорт");
        public static string EventCount => Pick("All WHEA events","Все события WHEA");
        public static string MemoryCount => Pick("RAM error records","Записи об ошибках ОЗУ");
        public static string PageCount => Pick("Identified pages","Страницы с адресом");
        public static string ReadingEvents => Pick("Reading the System log…","Читаем системный журнал…");
        public static string Select => Pick("Select","Выбор");
        public static string PfnHeading => Pick("Page (PFN)","Страница PFN");
        public static string Sample => Pick("Sample address","Пример адреса");
        public static string Records => Pick("Records","Записи");
        public static string Source => Pick("Source","Источник");
        public static string Status => Pick("Assessment","Оценка");
        public static string Page => Pick("Page ","Страница ");
        public static string Searching => Pick("Looking for memory records…","Поиск записей памяти…");
        public static string PrivilegeHint => Pick("Changing boot settings requires administrator privileges and confirmation.","Изменения загрузки потребуют прав администратора и подтверждения.");
        public static string Review => Pick("Review and exclude…","Проверить и исключить…");
        public static string Imported => Pick("Imported  ","Загружено  ");
        public static string PartialImport => Pick(". PFN lists and the last reported errors may be incomplete.",". Список PFN и последние строки отчёта могут быть неполными.");
        public static string CheckAccess => Pick("Check access to the event log","Проверьте доступ к журналу");
        public static string NoPages => Pick("No pages to exclude","Нет страниц для исключения");
        public static string NoAddresses => Pick("No exact addresses","Нет точных адресов");
        public static string EmptyHint => Pick("For non-ECC memory, import a MemTest86 report from your USB drive\r\nor enter page numbers from Bad Pages in Memtest86+.","Для проверки памяти без ECC загрузите отчёт MemTest86 с флешки\r\nили введите номера из режима Bad Pages в Memtest86+.");
        public static string FileCount => Pick("External entries — ","Внешних записей — ");
        public static string ClearImport => Pick(". Click here to clear imports. Double-click a page for details.",". Нажмите здесь, чтобы убрать импорт. Двойной щелчок по странице откроет подробности.");
        public static string DataTime => Pick("As of ","Данные на ");
        public static string OtherCount => Pick("    /    Other events ","    /    Другие события ");
        public static string SkippedCount => Pick("    /    Skipped ","    /    Пропущено ");
        public static string OpenHint => Pick("    /    Double-click a page for details.","    /    Двойной щелчок по странице откроет подробности.");
        public static string OutsideTip => Pick("The address is outside the permitted RAM ranges.","Адрес вне разрешённых диапазонов ОЗУ.");
        public static string NoSelection => Pick("No pages selected","Страницы не выбраны");
        public static string SelectionLimit => Pick("Select up to 64 pages","Выберите не более 64 страниц");
        public static string SelectionPrompt => Pick("Selected pages    ","Выбрано страниц    ");
        public static string SelectionDivider => "   /   ";
        public static string KiB => Pick(" KiB"," КиБ");
        public static string ClearFirst => Pick("Clear the previous import first.","Сначала уберите предыдущий импорт.");
        public static string FileFilter => Pick("MemTest86 reports|*.html;*.htm;*.txt;*.log|All files|*.*","Отчёты MemTest86|*.html;*.htm;*.txt;*.log|Все файлы|*.*");
        public static string DuplicateReport => Pick("This report was already imported. No duplicate records were added.","Этот отчёт уже импортирован. Повторные записи не добавлены.");
        public static string DuplicateName => Pick("A report with this name is already loaded. Rename the second report to distinguish the sources.","Такое имя уже используется. Переименуйте второй отчёт для различения источников.");
        public static string PreviewTitle => Pick("Review exclusions","Проверка исключений");
        public static string RestartHint => Pick("BCD updated. Restart Windows manually and test the memory again.","BCD изменён. Перезагрузите Windows вручную и повторно проверьте память.");

        // Hardware
        public static string InvalidNumber => Pick("Invalid number format.","Неверный формат числа.");
        public static string RangesMissing => Pick("No RAM range information is available.","Нет данных о диапазонах ОЗУ.");
        public static string MapReadFailed => Pick("Could not read the physical RAM map.","Не удалось получить карту памяти.");
        public static string MapFormat => Pick("Unsupported physical RAM map format.","Неизвестный формат карты физической памяти.");
        public static string GiB => Pick(" GiB"," ГиБ");
        public static string UnknownSize => Pick("Capacity unknown","Объём неизвестен");
        public static string UnknownEcc => Pick("ECC unknown","ECC неизвестно");
        public static string NonEcc => Pick("Non-ECC","без ECC");
        public static string Smbios => Pick(" per SMBIOS"," по SMBIOS");
        public static string NoPfa => Pick("No WHEA\\BadPages entry.","Запись WHEA\\BadPages отсутствует.");
        public static string PfaFormat => Pick("WHEA\\BadPages exists but the format was not recognized.","WHEA\\BadPages обнаружен, формат не распознан.");
        public static string PfaList => Pick("Automatic WHEA\\BadPages list (64-bit values, read-only)  ","Автоматический список WHEA\\BadPages (значения 64 бит, только чтение)  ");
        public static string PfaUnavailable => Pick("WHEA\\BadPages unavailable. ","WHEA\\BadPages недоступен. ");

        // Launch
        public static string UseMain => Pick("Open BCD review from the main window.","Откройте проверку BCD из основного окна.");
        public static string HexRequired => Pick("Hexadecimal page frame numbers are required.","Ожидаются шестнадцатеричные PFN.");
        public static string NoArguments => Pick("Start RAMScope without arguments.","Запустите RAMScope без аргументов.");

        // Elevated review
        public static string NoHistory => Pick("No saved RAMScope changes.","Нет сохранённых изменений RAMScope.");
        public static string ExternalChange => Pick("BCD was changed elsewhere. Automatic undo is unavailable.","BCD изменён другим способом. Автоматическая отмена недоступна.");
        public static string BootTitle => Pick("RAMScope   /   Windows boot settings","RAMScope   /   Загрузка Windows");
        public static string CurrentPageList => Pick("Current BCD exclusions","Текущие исключения BCD");
        public static string UndoQuestion => Pick("Undo the last change?","Отменить последнее изменение?");
        public static string ExcludeQuestion => Pick("Exclude the selected memory pages?","Исключить страницы из использования?");
        public static string UndoExplanation => Pick("The two settings will return to their previous values. All other settings will be preserved.","Вернутся значения двух параметров до изменения. Другие параметры сохранятся.");
        public static string AddCount => Pick("Pages to add to the shared Windows boot setting {badmemory} — ","Добавится ");
        public static string SharedSetting => Pick("."," стр. к списку {badmemory}. Это общая настройка загрузки Windows.");
        public static string Current => Pick("CURRENT\r\n","СЕЙЧАС\r\n");
        public static string Remove => Pick("REMOVE","УБРАТЬ");
        public static string Add => Pick("ADD","ДОБАВИТЬ");
        public static string After => Pick("\r\n\r\nAFTER THE CHANGE\r\n","\r\n\r\nПОСЛЕ ИЗМЕНЕНИЯ\r\n");
        public static string AffectsAll => Pick("Warning! The access restriction will also apply to previously listed PFNs.\r\n\r\n","Внимание! Запрет доступа затронет и ранее заданные PFN.\r\n\r\n");
        public static string SavedCaution => Pick("A BCD entry does not prove that Windows excluded a page. The automatic Windows list is shown separately.","Запись в BCD не доказывает физическое исключение страницы. Данные автоматического списка Windows приведены отдельно.");
        public static string UndoWarning => Pick("Undo will allow Windows to use the removed pages again. ","После отмены Windows сможет снова использовать снятые с блокировки страницы. ");
        public static string Temporary => Pick("This is a temporary measure. ","Это временная мера. ");
        public static string BootRisk => Pick("A BCD error may prevent Windows from starting. A backup will be saved. The PC will not restart automatically.","Ошибка в BCD может помешать запуску Windows. Будет создана резервная копия. Автоматической перезагрузки нет.");
        public static string UndoCheck => Pick("I have checked the memory and want to restore the previous settings.","Я проверил исправность памяти и хочу вернуть прежние настройки.");
        public static string AddressCheck => Pick("I verified these PFNs on this PC with the current memory configuration.","Я сверил PFN с ошибками на этом ПК при текущей конфигурации памяти.");
        public static string BackupCheck => Pick("I have backed up my files and have the recovery key if BitLocker is enabled.","Важные данные сохранены. Если включён BitLocker, ключ восстановления доступен.");
        public static string Restore => Pick("Restore settings","Вернуть настройки");
        public static string Exclude => Pick("Exclude pages","Исключить страницы");
        public static string BackupFolder => Pick("Backup folder\r\n","Папка резервных копий\r\n");
        public static string Confirmed => Pick("BCD settings verified by reading them back. Restart Windows manually and retest the memory.\r\n\r\nBackup\r\n","Запись BCD подтверждена повторным чтением. Перезагрузите Windows вручную. После перезагрузки проверьте память.\r\n\r\nРезервная копия\r\n");
        public static string Saved => Pick("Changes saved","Изменения сохранены");

        // Language selection and consent
        public static string Auto => Pick("Automatic (Windows)","Авто (Windows)");
        public static string AutoShort => Pick("Auto","Авто");
        public static string LanguageLabel => Pick("Interface language","Язык интерфейса");
        public static string PreferenceWarning => Pick(
            "The language was changed for this session. The preference could not be saved.",
            "Язык изменён для текущего сеанса. Сохранить выбор не удалось.");
        public static string Continue => Pick("Continue","Продолжить");
        public static string GoToPreview => Pick("Review the selected pages?","Проверить выбранные страницы?");
        public static string SelectedTotal => Pick("Selected pages","Выбрано страниц");
        public static string PreviewAction => Pick(
            "The next screen shows your boot settings. You can review the proposed change or cancel. Nothing has been written yet.",
            "На следующем экране можно сверить параметры загрузки и подтвердить изменение или отказаться. Запись ещё не выполнена.");
        public static string FileOpen => Pick("Open a memory test report","Открыть отчёт теста памяти");
        public static string LanguageInvalid => Pick("Unsupported language option.","Неизвестный параметр языка.");
        public static string LabelForDays(int days) { return days==0 ? AllTime : days + Days; }
    }
}
