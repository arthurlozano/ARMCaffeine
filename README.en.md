# ARMCaffeine

ARMCaffeine is a lightweight Windows utility that keeps your computer awake, preventing automatic sleep.  
It runs quietly in the system tray and lets you configure when the PC should stay active — on battery, on charger, or both.

📖 [Leia em Português](README.md)

---

## ✨ Motivation

This project was born out of the need to stop Windows from automatically suspending on a **Galaxy Book Go** with an ARM processor.  
Even after configuring power options, Windows did not respect the settings and entered unwanted sleep mode.  
ARMCaffeine solves this by using the modern **Power Requests API**, ensuring the system stays awake in an official and reliable way.

---

## ⚙️ Features

- System tray icon with menu options.  
- Choose to keep the PC awake:
  - **On battery**  
  - **On charger**  
  - **Or both**  
- Preferences saved in Windows Registry.  
- Option to auto‑start with Windows.  
- Tray icon adapts to light/dark theme.  
- Tooltip shows current status and active options.  
- Multi‑language support.  
- Splash screen with logo when launched manually (not shown on auto‑start).

---

## 🚀 How to use

1. Run **ARMCaffeine.exe**.  
2. The icon will appear in the system tray.  
3. Right‑click to open the menu and configure.  
4. Hover over the icon to see current status and active options.  

---

## 🛠️ Technologies

- **C# / .NET Windows Forms**  
- Official Windows Power API (`PowerSetRequest`)  
- Preferences stored in Registry (`HKCU\Software\ARMCaffeine`)  

---

## 📄 License

This project is for personal use and may be freely adapted.
