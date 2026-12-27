# SubGlobe

**Understand calls and videos in another language, right on your computer.** SubGlobe listens to what your Windows PC plays, such as WhatsApp, Telegram, Viber or Teams calls, videos, streams and lectures, and shows the translation as live subtitles in English, Czech or Ukrainian. Nothing you hear or read is sent anywhere.

[English](#english) · [Čeština](#čeština) · [Українська](#українська)

![Settings](SubtytryUA-source/settings-en.png)

## English

SubGlobe translates speech on the fly, while you listen:

- **Calls:** WhatsApp, Telegram, Viber, Teams and other apps on your computer. It hears the other person; your own voice is included only if you turn on the microphone.
- **Videos and more:** films, YouTube, streams, lectures, anything that plays sound.
- **Your language:** subtitles in English, Czech or Ukrainian on top of other windows, from 24 spoken languages.
- **Private:** recognition and translation run only on your computer. Audio, text and translations are never sent anywhere. The internet is needed only to download the models.

Translation is automatic and can contain mistakes.

### Install

1. Download `SubtytryUA-Setup.exe` from **Releases** and run it. No administrator rights are needed. The app is not digitally signed, so Windows may show a warning: choose "More info", then "Run anyway".
2. Open "SubGlobe" from the desktop and click "Download". The models (up to 600 MB) are downloaded once.
3. In settings (⚙) choose the app language, the spoken language (24 languages) and the subtitle language.

Click the tray icon to hide or show the window; right-click it to turn subtitles on or off. More in [README-EN.txt](SubtytryUA-source/SubtytryUA-source/README-EN.txt).

## Čeština

**Rozumějte hovorům a videím v cizím jazyce přímo ve svém počítači.** SubGlobe překládá řeč za běhu, zatímco posloucháte:

- **Hovory:** WhatsApp, Telegram, Viber, Teams a další aplikace v počítači. Slyší druhou osobu; váš hlas zahrne, jen když zapnete mikrofon.
- **Videa a další:** filmy, YouTube, streamy, přednášky, vše, co vydává zvuk.
- **Váš jazyk:** titulky v angličtině, češtině nebo ukrajinštině nad ostatními okny, z 24 jazyků řeči.
- **Soukromí:** rozpoznávání i překlad běží jen ve vašem počítači. Zvuk, text ani překlady se nikam neposílají. Internet je potřeba jen ke stažení modelů.

Překlad je automatický a může obsahovat chyby.

### Instalace

1. V části **Releases** stáhněte `SubtytryUA-Setup.exe` a spusťte jej. Práva správce nejsou potřeba. Aplikace nemá digitální podpis, proto může systém Windows zobrazit varování: zvolte „Další informace“ a potom „Přesto spustit“.
2. Otevřete „SubGlobe“ z plochy a klikněte na „Stáhnout“. Modely (až 600 MB) se stahují jen jednou.
3. V nastavení (⚙) zvolte jazyk aplikace, jazyk, kterým se mluví (24 jazyků), a jazyk titulků.

Kliknutím na ikonu u hodin okno skryjete nebo zobrazíte, pravým tlačítkem titulky zapnete či vypnete. Více v [README-CS.txt](SubtytryUA-source/SubtytryUA-source/README-CS.txt).

## Українська

**Розумійте дзвінки та відео іншою мовою просто на своєму комп'ютері.** SubGlobe перекладає мовлення на льоту, поки ви слухаєте:

- **Дзвінки:** WhatsApp, Telegram, Viber, Teams та інші програми на комп'ютері. Програма чує співрозмовника, а ваш голос додає, лише якщо ввімкнути мікрофон.
- **Відео та інше:** фільми, YouTube, трансляції, лекції, усе, що має звук.
- **Ваша мова:** субтитри англійською, чеською або українською поверх інших вікон, із 24 мов мовлення.
- **Приватність:** розпізнавання і переклад працюють лише на вашому комп'ютері. Звук, текст і переклад нікуди не надсилаються. Інтернет потрібен лише для завантаження моделей.

Переклад автоматичний і може містити помилки.

### Встановлення

1. Завантажте `SubtytryUA-Setup.exe` з розділу **Releases** і запустіть. Права адміністратора не потрібні.
2. Програма не має цифрового підпису, тому Windows може показати попередження: «Докладніше», потім «Усе одно запустити».
3. Відкрийте «SubGlobe» з робочого столу й натисніть «Завантажити». Моделі (до 600 МБ) завантажуються один раз.

### Мови

У налаштуваннях (⚙) окремо вибираються мова програми, мова мовця (24 мови) і мова субтитрів. Програма не визначає мову мовця сама. Якщо жодна з двох мов не англійська, переклад іде через англійську й менш точний.

### Трей

- Клацання по значку біля годинника або кнопка «—» ховає вікно, повторне клацання повертає його.
- Меню правої кнопки: увімкнути чи вимкнути субтитри, вікно, налаштування, вихід.
- Windows 11 може сховати значок під стрілкою «^». Його можна перетягнути звідти на панель завдань.

Інші можливості й обмеження описано в [ПРОЧИТАЙ.txt](SubtytryUA-source/SubtytryUA-source/ПРОЧИТАЙ.txt).

## Build

You need .NET SDK 10 and Inno Setup 7. In PowerShell, from the project root:

```powershell
.\build.ps1 -Dotnet dotnet -Iscc 'C:\path\to\ISCC.exe'
```

The installer appears in `dist`.

`build-msix.ps1` builds the unsigned MSIX package for Microsoft Store in `dist` (needs the Windows SDK). The `-Name`, `-Publisher` and `-PublisherName` values come from Partner Center, Product identity. Privacy policy: [PRIVACY.md](PRIVACY.md).

## Components

NVIDIA Parakeet TDT 0.6B v3 (CC BY 4.0), sherpa-onnx (Apache 2.0), Silero VAD (MIT), Bergamot Translator (MPL 2.0), Mozilla Firefox Translations models (MPL 2.0), Avalonia, NAudio, SharpZipLib (MIT), Node.js.

## Former name

Up to version 1.2.0 the app was called Subtytry UA / «Субтитри UA». The installer file is still named `SubtytryUA-Setup.exe`.
