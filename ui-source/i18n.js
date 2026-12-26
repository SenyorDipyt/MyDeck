let i = -1;
export const setLang = l => { i = l === 'en' ? 0 : l === 'uk' ? 1 : -1; };
export const HELP = ["Откроет программу, файл, папку или сайт.", "Нажмёт сочетание клавиш в активном окне.", "Напечатает текст там, где стоит курсор.", "Выполнит команду cmd без окна. Добавляйте только то, что понимаете.", "Управляет музыкой и громкостью.", "Переключает набор действий деки.", "Шаги: open, key, text, cmd, media, wait, obs, sound, move, click, scroll, point, repeat.", "Проиграет файл .wav. Другие форматы не поддерживаются.", "Команда отправляется в OBS. Сначала укажите пароль в настройках.", "Запоминает или возвращает положение курсора.", "Повторное нажатие клавиши выключает автокликер."];
// ключ|English|Українська
const map = Object.fromEntries(`Изменить клавишу|Change key|Змінити клавішу
Выберите свободную клавишу на экране или нажмите её на деке|Choose a free key below or press it on the deck|Виберіть вільну клавішу на екрані або натисніть її на деці
Клавиша занята. Выберите другую.|Key in use. Choose another.|Клавіша зайнята. Виберіть іншу.
Клавиша изменена|Key changed|Клавішу змінено
Отмена|Cancel|Скасувати
Перетащите или используйте Alt + ↑ / ↓|Drag or use Alt + ↑ / ↓|Перетягніть або використайте Alt + ↑ / ↓
Не удалось сохранить изменение|Could not save change|Не вдалося зберегти зміну
Открыть|Open|Відкрити
Хоткей|Hotkey|Гаряча клавіша
Напечатать текст|Type text|Надрукувати текст
Команда|Command|Команда
Медиа|Media|Медіа
Сменить профиль|Switch profile|Змінити профіль
Цепочка действий|Action chain|Ланцюжок дій
Звук (.wav)|Sound (.wav)|Звук (.wav)
Точка мыши|Mouse point|Точка миші
Автокликер|Autoclicker|Автоклікер
notepad.exe, путь к файлу или https://…|notepad.exe, file path or https://…|notepad.exe, шлях до файлу або https://…
Нажмите «Записать» или введите Ctrl+Shift+M|Press Record or type Ctrl+Shift+M|Натисніть «Записати» або введіть Ctrl+Shift+M
Текст для вставки|Text to type|Текст для друку
по шагу в строке:~open notepad.exe~wait 1000~text Привет~key Ctrl+S|one step per line:~open notepad.exe~wait 1000~text Hello~key Ctrl+S|по кроку в рядку:~open notepad.exe~wait 1000~text Привіт~key Ctrl+S
Переключить сцену|Switch scene|Перемкнути сцену
Мут источника|Mute source|Вимкнути звук джерела
Запись вкл/выкл|Start/stop recording|Запис увімк/вимк
Пауза записи|Pause recording|Пауза запису
Стрим вкл/выкл|Start/stop stream|Стрім увімк/вимк
Сохранить повтор|Save replay|Зберегти повтор
Виртуальная камера|Virtual camera|Віртуальна камера
Пауза / пуск|Play / pause|Пауза / пуск
Следующий трек|Next track|Наступний трек
Прошлый трек|Previous track|Попередній трек
Без звука|Mute|Без звуку
Громче|Volume up|Гучніше
Тише|Volume down|Тихіше
Графит|Graphite|Графіт
Бумага|Paper|Папір
Неон|Neon|Неон
Ретро|Retro|Ретро
Океан|Ocean|Океан
Лес|Forest|Ліс
Сакура|Sakura|Сакура
Дракула|Dracula|Дракула
Терминал|Terminal|Термінал
Контраст|Contrast|Контраст
Пробел|Space|Пробіл
Откроет программу, файл, папку или сайт.|Opens an app, file, folder or website.|Відкриє програму, файл, теку або сайт.
Нажмёт сочетание клавиш в активном окне.|Presses a key combination in the active window.|Натисне комбінацію клавіш в активному вікні.
Напечатает текст там, где стоит курсор.|Types the text at the cursor.|Надрукує текст там, де стоїть курсор.
Выполнит команду cmd без окна. Добавляйте только то, что понимаете.|Runs a hidden cmd command. Only add what you understand.|Виконає команду cmd без вікна. Додавайте лише те, що розумієте.
Управляет музыкой и громкостью.|Controls music and volume.|Керує музикою та гучністю.
Переключает набор действий деки.|Switches the deck action set.|Перемикає набір дій деки.
Шаги: open, key, text, cmd, media, wait, obs, sound, move, click, scroll, point, repeat.|Steps: open, key, text, cmd, media, wait, obs, sound, move, click, scroll, point, repeat.|Кроки: open, key, text, cmd, media, wait, obs, sound, move, click, scroll, point, repeat.
Проиграет файл .wav. Другие форматы не поддерживаются.|Plays a .wav file. Other formats are not supported.|Відтворить файл .wav. Інші формати не підтримуються.
Команда отправляется в OBS. Сначала укажите пароль в настройках.|Sends a command to OBS. Set the password in Settings first.|Надсилає команду в OBS. Спершу вкажіть пароль у налаштуваннях.
Запоминает или возвращает положение курсора.|Saves or restores the cursor position.|Запам’ятовує або повертає позицію курсора.
Повторное нажатие клавиши выключает автокликер.|Press the key again to stop the autoclicker.|Повторне натискання вимикає автоклікер.
Переключить|Switch|Перемкнути
Загрузка…|Loading…|Завантаження…
Нет связи с MyDeck. Откройте окно из значка в трее.|No connection to MyDeck. Reopen it from the tray icon.|Немає зв’язку з MyDeck. Відкрийте вікно зі значка в треї.
OBS подключён|OBS connected|OBS підключено
Наведите мышь, запоминаю через 3 секунды|Point the mouse, saving in 3 seconds|Наведіть мишу, запам’ятаю за 3 секунди
клавиша|key|клавіша
Нажмите клавишу на деке…|Press a key on the deck…|Натисніть клавішу на деці…
Дека:|Deck:|Дека:
Дека не выбрана|No deck selected|Деку не вибрано
Определить клавиатуру|Detect keyboard|Визначити клавіатуру
Профиль|Profile|Профіль
Новый профиль|New profile|Новий профіль
Название профиля|Profile name|Назва профілю
Удалить профиль|Delete profile|Видалити профіль
Удалить профиль «|Delete profile “|Видалити профіль «
»?|”?|»?
Темы, язык, автозагрузка и OBS|Themes, language, autostart and OBS|Теми, мова, автозапуск та OBS
⚙ Настройки|⚙ Settings|⚙ Налаштування
Режим настройки|Setup mode|Режим налаштування
Пока окно активно, клавиши деки только выбираются|While this window is active, deck keys are only selected|Поки вікно активне, клавіші деки лише вибираються
Пауза действий|Pause actions|Пауза дій
Временно отключает все действия деки|Temporarily disables all deck actions|Тимчасово вимикає всі дії деки
Мышь|Mouse|Миша
Курсор:|Cursor:|Курсор:
● идёт запись|● recording|● триває запис
Остановить макросы|Stop macros|Зупинити макроси
Ctrl+Alt+C запомнить и скопировать точку, Ctrl+Alt+V вернуть курсор, Ctrl+Alt+R запись кликов, Ctrl+Alt+S стоп.|Ctrl+Alt+C save and copy a point, Ctrl+Alt+V restore cursor, Ctrl+Alt+R record clicks (Esc stops), Ctrl+Alt+S stop.|Ctrl+Alt+C запам’ятати й скопіювати точку, Ctrl+Alt+V повернути курсор, Ctrl+Alt+R запис кліків, Ctrl+Alt+S стоп.
Вернуть курсор|Restore cursor|Повернути курсор
Копировать|Copy|Копіювати
Удалить|Delete|Видалити
Скопировано|Copied|Скопійовано
Мои действия|My actions|Мої дії
Пока пусто. Нажмите клавишу на деке и сохраните действие.|Nothing yet. Press a deck key and save an action.|Поки порожньо. Натисніть клавішу на деці та збережіть дію.
, активный|, active|, активний
Запустить сейчас|Run now|Запустити зараз
Запуск через 3 секунды|Running in 3 seconds|Запуск за 3 секунди
Клавиша|Key|Клавіша
Что сделать…|What to do…|Що зробити…
Запомнить позицию|Save position|Запам’ятати позицію
Вернуть и кликнуть|Restore and click|Повернути та клікнути
Точка №|Point #|Точка №
Левая|Left|Ліва
Правая|Right|Права
Средняя|Middle|Середня
Интервал, мс|Interval, ms|Інтервал, мс
Кликов (0 = без конца)|Clicks (0 = endless)|Кліків (0 = без кінця)
Взять эти значения|Use these values|Узяти ці значення
Команда…|Command…|Команда…
Выберите…|Choose…|Виберіть…
Подключить OBS|Connect OBS|Підключити OBS
Жду сочетание…|Waiting for keys…|Чекаю на комбінацію…
Записать|Record|Записати
+ позиция мыши|+ mouse position|+ позиція миші
+ клик|+ click|+ клік
+ правый клик|+ right click|+ правий клік
+ двойной|+ double|+ подвійний
+ прокрутка|+ scroll|+ прокрутка
+ пауза|+ wait|+ пауза
+ записанные клики|+ recorded clicks|+ записані кліки
Подпись|Label|Підпис
Без значка|No icon|Без значка
Цвет клавиши|Key color|Колір клавіші
Без цвета|No color|Без кольору
Сохранить|Save|Зберегти
Сохранено|Saved|Збережено
Проверить|Test|Перевірити
Удалено|Deleted|Видалено
Нажмите клавишу на деке или щёлкните по ней здесь, чтобы назначить действие.|Press a deck key or click it here to assign an action.|Натисніть клавішу на деці або клацніть її тут, щоб призначити дію.
Настройки|Settings|Налаштування
Закрыть (Esc)|Close (Esc)|Закрити (Esc)
Тема|Theme|Тема
Язык|Language|Мова
Общие|General|Загальні
Запускать вместе с Windows|Start with Windows|Запускати разом із Windows
Программа стартует в трее при входе в систему|Starts in the tray when you sign in|Програма стартує в треї після входу
Звук при нажатии|Sound on key press|Звук при натисканні
Системный сигнал на каждое нажатие деки|System beep on every deck key|Системний сигнал на кожне натискання
Подсказка на экране|On-screen popup|Підказка на екрані
Показывает название действия внизу экрана|Shows the action name at the bottom of the screen|Показує назву дії внизу екрана
В OBS: Сервис → Настройки сервера WebSocket.|In OBS: Tools → WebSocket Server Settings.|В OBS: Сервіс → Налаштування сервера WebSocket.
Пароль сохранён|Password saved|Пароль збережено
Пароль WebSocket|WebSocket password|Пароль WebSocket
Порт|Port|Порт
Записать клики|Record clicks|Записати кліки
Остановить запись|Stop recording|Зупинити запис
Звуки программы|App sounds|Звуки програми
Сигналы при настройке, определении клавиатуры и записи|Signals for setup, keyboard detection and recording|Сигнали під час налаштування, визначення клавіатури та запису
Проверить связь|Test connection|Перевірити зв’язок`.split('\n').map(l => { const [k, ...v] = l.replace(/~/g, '\n').split('|'); return [k, v]; }));
export const _ = k => (i < 0 || !map[k] ? k : map[k][i]);
