# IMS - Inventory Management System (QR-Scanner Projekt)

![Blazor](https://img.shields.io/badge/Framework-Blazor%20Server-purple?style=for-the-badge&logo=dotnet)
![MongoDB](https://img.shields.io/badge/Database-MongoDB-green?style=for-the-badge&logo=mongodb)
![Status](https://img.shields.io/badge/Status-Development-orange?style=for-the-badge)

## 📋 Überblick
Dieses Projekt ist ein modernes Lagerverwaltungssystem (IMS), das speziell für die effiziente Erfassung von Produkten mittels QR-Codes entwickelt wurde. Es ermöglicht die präzise Verwaltung von Stammdaten, Bestandsbuchungen und Lagerpositionen in einer intuitiven Web-Oberfläche.

Das System nutzt eine **1:n Beziehung** zwischen Produkten und Lagerpositionen, was bedeutet, dass ein spezifisches Produkt an mehreren Orten (z. B. Hochlager, Zelt, Garage) gleichzeitig gelagert werden kann.

---

## ✨ Kernfunktionen

### 📦 Stammdatenverwaltung
- **Intelligente Neuanlage:** Automatisierte Vergabe von Produkt-IDs (P-001, P-002...).
- **Duplikatsprüfung:** Verhindert Doppelanlagen durch Abgleich von Bezeichnung, Art und technischen Spezifikationen (Grammatur, Format, Laufrichtung etc.).
- **Dynamische Formulare:** Je nach Produktkategorie (Bogen, Hülle, Verpackung) werden spezifische Eingabefelder ein- oder ausgeblendet.

### 🔍 QR-Code Integration
- **Scannen & Auflösen:** Automatische Erkennung von Produkten und Lagerplätzen über integrierte Kamera-Logik.
- **Schnellzugriff:** Sofortige Navigation zu Produktdetails nach einem Scan.

### 🏗 Lagerlogistik
- **Lagerort-Struktur:** Vordefinierte Bereiche wie Hochlager (404 Positionen), Zelt (50 Positionen) und Garage (20 Positionen).
- **Umlagerung:** Einfaches Verschieben von Beständen zwischen verschiedenen Regalplätzen.
- **Bestandssynchronisierung:** Echtzeit-Berechnung der Gesamtmenge eines Produkts über alle Lagerorte hinweg.

---

## 🛠 Tech Stack
- **Frontend/Backend:** [.NET 10 (Blazor Server)](https://dotnet.microsoft.com/en-us/apps/aspnet/web-apps/blazor)
- **Komponenten:** [Radzen Blazor](https://balzor.radzen.com/) (DataGrid, Formulare, UI-Elemente)
- **Datenbank:** [MongoDB](https://www.mongodb.com/) (NoSQL für flexible Dokumentenstrukturen)
- **UI-Design:** Modernes Dark-Mode-Design mit Tailwind CSS Integration

---

## 🚀 Installation & Setup

### Voraussetzungen
1. **.NET 10 SDK** installiert.
2. **MongoDB** Instanz läuft lokal auf `mongodb://localhost:27017` (oder entsprechend in `ScannerService.cs` angepasst).
3. Ein moderner Webbrowser.

### Schritte
1. Repository klonen:
   ```powershell
   git clone https://github.com/DEIN-KONTO/DEIN-PROJEKT.git
   ```
2. In das Projektverzeichnis wechseln:
   ```powershell
   cd QRTest
   ```
3. Anwendung starten:
   ```powershell
   dotnet run
   ```
   *Beim ersten Start werden die Datenbank und die Testdaten (Produkte P-001 bis P-014) automatisch initialisiert.*

---

## 📂 Projektstruktur
- `QRTest/Components/Pages`: Enthält die Blazor-Seiten (Stammdaten, Listen, Scanner).
- `QRTest/Services`: Kernlogik (ScannerService für DB-Zugriffe, QrService).
- `OmniFlow.Ui`: Eigene UI-Komponentenbibliothek für ein konsistentes Design.
- `QRTest/wwwroot`: Statische Dateien (JS für Scanner, CSS, Bilder).

---

## 🛡 Sicherheits- & Validierungslogik
Das System stellt sicher, dass:
- Bestände nicht unter 0 sinken können.
- Lagerplätze nicht durch verschiedene Produkte gleichzeitig belegt werden.
- Identische Produkte (gleicher Typ, gleicher Name, gleiche Maße) automatisch zusammengefasst werden, anstatt Duplikate zu erzeugen.

---

## 🔮 Roadmap
- [ ] Integration von Azure Repos für CI/CD.
- [ ] Erweiterte Reporting-Funktionen für Inventuren.
- [ ] Multi-User Authentifizierung.

---

## 👥 Mitwirken
Dieses Projekt wird aktuell aktiv entwickelt. Beiträge und Feedback sind jederzeit willkommen!
