# SubGlobe

Live subtitles for Windows. Up to version 1.2.0 the app was called «Субтитри UA» / Subtytry UA. Do verze 1.2.0 se aplikace jmenovala Subtytry UA. До версії 1.2.0 програма називалася «Субтитри UA».

[English](#english) · [Čeština](#čeština) · [Українська](#українська)

![Settings](SubtytryUA-source/settings-en.png)

## English

An app for Windows 10/11 (x64) that listens to your computer's audio, recognizes speech and shows live subtitles in English, Czech or Ukrainian on top of other windows. Everything runs locally; audio is not sent anywhere.

1. Download `SubtytryUA-Setup.exe` from **Releases** and run it. No administrator rights are needed. The app is not digitally signed, so Windows may show a warning: choose "More info", then "Run anyway".
2. Open "SubGlobe" from the desktop and click "Download". The models (up to 600 MB) are downloaded once.
3. In settings (⚙) choose the app language, the spoken language (24 languages) and the subtitle language.

Click the tray icon to hide or show the window; right-click it to turn subtitles on or off. More in [README-EN.txt](SubtytryUA-source/SubtytryUA-source/README-EN.txt).

## Čeština

Aplikace pro Windows 10/11 (x64), která poslouchá zvuk počítače, rozpoznává řeč a zobrazuje živé titulky v angličtině, češtině nebo ukrajinštině nad ostatními okny. Vše běží ve vašem počítači, zvuk se nikam neposílá.

1. V části **Releases** stáhněte `SubtytryUA-Setup.exe` a spusťte jej. Práva správce nejsou potřeba. Aplikace nemá digitální podpis, proto může systém Windows zobrazit varování: zvolte „Další informace“ a potom „Přesto spustit“.
2. Otevřete „SubGlobe“ z plochy a klikněte na „Stáhnout“. Modely (až 600 MB) se stahují jen jednou.
3. V nastavení (⚙) zvolte jazyk aplikace, jazyk, kterým se mluví (24 jazyků), a jazyk titulků.

Kliknutím na ikonu u hodin okno skryjete nebo zobrazíte, pravým tlačítkem titulky zapnete či vypnete. Více v [README-CS.txt](SubtytryUA-source/SubtytryUA-source/README-CS.txt).

## Українська

Програма для Windows 10/11 (x64), яка слухає звук комп'ютера, розпізнає мовлення і показує субтитри англійською, чеською або українською поверх інших вікон. Інтерфейс теж є цими трьома мовами. Розпізнавання і переклад працюють локально, звук нікуди не надсилається.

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
