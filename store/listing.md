# Microsoft Store: тексти для сторінки програми

Назва: **Subtytry UA** · Категорія: Utilities & tools · Ціна: безкоштовно
Політика приватності: https://github.com/SeniorEU/SubtytryUA/blob/main/PRIVACY.md
Сайт і підтримка: https://github.com/SeniorEU/SubtytryUA

## English (en-US)

**Description**

After installation the app needs one download of speech and translation models (up to 600 MB). After that it works offline.

Subtytry UA listens to the sound of your computer, recognizes speech and shows live subtitles in Ukrainian, English or Czech on top of other windows. Use it with videos, calls, streams and lectures.

Speech recognition and translation run on your computer. Audio is never sent anywhere.

The app does not detect the spoken language by itself: choose it in settings. Translation is automatic and can contain mistakes, so do not rely on it for contracts or exact figures. When neither language is English, translation goes through English and is less accurate.

**Features**
- Subtitles in Ukrainian, English or Czech
- 24 spoken languages
- Works offline after the first download
- Window over other apps, with adjustable size, text and opacity
- Tray icon to turn subtitles on or off and hide the window
- Optional saving of the text to a file

**Search terms:** subtitles, captions, translator, speech to text, Ukrainian, Czech, live translation

## Українська (uk-UA)

**Опис**

Після встановлення потрібно один раз завантажити моделі розпізнавання й перекладу (до 600 МБ). Далі програма працює без інтернету.

Subtytry UA слухає звук комп'ютера, розпізнає мовлення і показує субтитри українською, англійською або чеською поверх інших вікон. Підходить для відео, дзвінків, трансляцій і лекцій.

Розпізнавання і переклад виконуються на вашому комп'ютері. Звук нікуди не надсилається.

Програма не визначає мову мовця сама: виберіть її в налаштуваннях. Переклад автоматичний і може містити помилки, тому не покладайтеся на нього для договорів чи точних цифр. Якщо жодна з мов не англійська, переклад іде через англійську й менш точний.

**Можливості**
- Субтитри українською, англійською або чеською
- 24 мови мовлення
- Працює без інтернету після першого завантаження
- Вікно поверх інших програм, можна змінити розмір, текст і прозорість
- Значок у треї: увімкнути чи вимкнути субтитри, сховати вікно
- За бажанням зберігає текст у файл

**Пошукові слова:** субтитри, переклад, перекладач, розпізнавання мовлення, титри, чеська, англійська

## Čeština (cs-CZ)

**Popis**

Po instalaci je třeba jednou stáhnout modely pro rozpoznávání řeči a překlad (až 600 MB). Potom aplikace funguje bez internetu.

Subtytry UA poslouchá zvuk počítače, rozpoznává řeč a zobrazuje živé titulky v ukrajinštině, angličtině nebo češtině nad ostatními okny. Hodí se pro videa, hovory, streamy a přednášky.

Rozpoznávání i překlad běží ve vašem počítači. Zvuk se nikam neposílá.

Aplikace sama nepozná, jakým jazykem se mluví: zvolte jej v nastavení. Překlad je automatický a může obsahovat chyby, proto na něj nespoléhejte u smluv ani přesných čísel. Pokud ani jeden z jazyků není angličtina, překládá se přes angličtinu a méně přesně.

**Funkce**
- Titulky v ukrajinštině, angličtině nebo češtině
- 24 jazyků řeči
- Po prvním stažení funguje bez internetu
- Okno nad ostatními aplikacemi, nastavitelná velikost, text a průhlednost
- Ikona u hodin: zapnutí a vypnutí titulků, skrytí okna
- Volitelné ukládání textu do souboru

**Hledané výrazy:** titulky, překlad, překladač, rozpoznávání řeči, ukrajinština, živé titulky

## Notes for certification (English)

runFullTrust: this is a .NET desktop (Avalonia) app. It uses WASAPI loopback capture to read the sound played by the computer and starts the bundled engine\node.exe, which runs the bundled translation engine (engine\translate.js, WebAssembly) locally. The app downloads only model data files, no programs or scripts.

How to test: start the app, click "Download" and wait (up to 600 MB). Play any English video with speech; subtitles appear in 1–2 seconds. The gear button opens settings. No account is needed.

microphone: used only if the user turns on "Also listen to the microphone" in settings.
