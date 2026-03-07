# 🛡️ TypoShield

> System-weite Echtzeit-Rechtschreibprüfung für Windows – läuft unsichtbar im Hintergrund und zeigt Korrekturvorschläge direkt am Cursor in jeder App.

![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11-blue)
![.NET](https://img.shields.io/badge/.NET-8.0-purple)
![License](https://img.shields.io/badge/License-MIT-green)

---

## ⬇️ Download

**[→ Neueste Version unter Releases herunterladen](../../releases/latest)**

1. `TypoShieldV2-vX.X.X-win-x64.zip` herunterladen
2. ZIP entpacken
3. `TypoShieldV2.exe` starten — fertig!

> Kein .NET Installation nötig. Kein Installer. Einfach starten.

---

## ✨ Features

| | Feature | Beschreibung |
|---|---|---|
| 📖 | Wörterbuch-basiert | Prüft gegen Hunspell-Wörterbücher (DE + EN) |
| 🌍 | Automatische Spracherkennung | Wechselt nahtlos zwischen Deutsch und Englisch |
| 🖱️ | Cursor-Popup | Vorschläge erscheinen direkt an der Schreibposition |
| ⚡ | Klick-Korrektur | Vorschlag anklicken → Wort wird sofort ersetzt |
| 🌐 | System-weit | Word, Browser, Slack, Teams, Notepad – überall |
| ⬇️ | Auto-Setup | Wörterbücher beim ersten Start automatisch herunterladen |
| 🔒 | Passwortschutz | Passwortfelder werden automatisch ignoriert |
| 🔕 | Ressourcenschonend | Minimaler Tray-Icon, läuft unsichtbar im Hintergrund |

---

## 🖥️ So sieht es aus

```
Du tippst "Helo " → Popup erscheint direkt am Cursor:

┌─────────────────┐
│ ✗  Helo         │
├─────────────────┤
│ Hello        ↵  │  ← anklicken zum Übernehmen
│ Help            │
│ Hero            │
├─────────────────┤
│ Esc · ignorieren│
└─────────────────┘
```

---

## 🚀 Erster Start

Beim allerersten Start öffnet sich automatisch ein Setup-Wizard der die Wörterbücher herunterlädt:

```
┌──────────────────────────────────────┐
│ 🛡️ TypoShield – Einrichtung          │
├──────────────────────────────────────┤
│ Deutsch (.dic)  [████████████████] ✓ │
│ Deutsch (.aff)  [████████████████] ✓ │
│ Englisch (.dic) [████████████████] ✓ │
│ Englisch (.aff) [████████████████] ✓ │
├──────────────────────────────────────┤
│ ✅ Alle Wörterbücher heruntergeladen │
│ [✅ Fertig – TypoShield starten]     │
└──────────────────────────────────────┘
```

Ab dem zweiten Start läuft TypoShield direkt los — kein Setup mehr nötig.

---

## 🔒 Datenschutz

- **Kein Internet nach dem Setup** – läuft danach vollständig lokal
- **Kein Logging** – Tastatureingaben werden nie gespeichert oder übertragen
- **Passwortfelder** – werden via Win32 API erkannt und automatisch ignoriert
- **Bekannte Passwort-Manager** – KeePass, Bitwarden, 1Password u.a. auf Blockliste

---

## 🛠️ Selbst kompilieren

```bash
# Voraussetzung: .NET 8 SDK
git clone https://github.com/NeosCodes/TypoShield
cd TypoShieldV2

# Starten
dotnet run

# Als .exe publishen
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish/
```

---

## 📁 Projektstruktur

```
TypoShieldV2/
├── .github/workflows/release.yml  # Automatischer Build bei neuem Release-Tag
├── Program.cs                     # Einstiegspunkt
├── TrayApplicationContext.cs      # Tray-Icon, Menü, App-Lifecycle
├── GlobalKeyboardHook.cs          # Win32 Low-Level Keyboard Hook
├── SpellChecker.cs                # Hunspell-Wrapper + Spracherkennung
├── SpellEngine.cs                 # Tastatur-Tracking, Wortprüfung
├── CursorPopup.cs                 # Vorschlag-Popup am Cursor
├── SecurityGuard.cs               # Passwortfeld-Erkennung
├── SetupWizard.cs                 # Erster-Start-Wizard mit Auto-Download
├── DashboardForm.cs               # Status-Dashboard
└── TypoShieldV2.csproj            # .NET 8 WinForms + WeCantSpell.Hunspell
```

---

## 📄 Lizenz

MIT – frei verwendbar und erweiterbar."# TypoShield" 
