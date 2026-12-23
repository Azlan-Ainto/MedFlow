# MedFlow

[![CI](https://github.com/Azlan-Ainto/MedFlow/actions/workflows/dotnet.yml/badge.svg)](https://github.com/Azlan-Ainto/MedFlow/actions/workflows/dotnet.yml)

Praxisverwaltung als Desktop-Anwendung für Windows – Lern- und Portfolioprojekt für C#, .NET und WPF.

![Patientenliste mit Register und Karteikarte](docs/medflow-hell.png)

MedFlow entsteht schrittweise entlang echter Anforderungen: jede Funktion beginnt als Ticket,
wird testgetrieben umgesetzt und über einen Feature-Branch nach `main` gebracht.

## Features

- **Patienten anlegen, bearbeiten und löschen**, dauerhaft gespeichert in einer SQLite-Datenbank
- **Karteikasten**: Patientenliste mit A–Z-Register, das zum gewählten Buchstaben springt
- **Suche** nach Name, Versichertennummer oder Geburtsdatum, tolerant gegenüber Umlauten und
  Akzenten: `mueller` findet Müller, `jose` findet José
- **Namensregeln**, die auch echte Namen zulassen: Buchstaben inklusive Umlauten und Akzenten,
  dazu Leerzeichen, Bindestrich und Apostroph (`Anna-Lena`, `O'Brien`, `van der Berg`, `José`).
  Ein Name muss mindestens einen Buchstaben enthalten.
- **Geburtsdatum** darf nicht in der Zukunft liegen. Auch `14.3.1985` und `14031985`
  werden verstanden. Zweistellige Jahre nicht, weil `30` sowohl 1930 als auch 2030 heißen könnte.
- **Dublettenprüfung** der Versichertennummer, unabhängig von Groß- und Kleinschreibung,
  zusätzlich abgesichert durch einen eindeutigen Index in der Datenbank
- **Eingaben werden getrimmt**, damit `A123` und `A123 ` nicht als zwei verschiedene Nummern gelten
- **Helles und dunkles Farbthema**, wahlweise passend zu Windows; der Windows-Kontrastmodus wird unterstützt
- **Komplett per Tastatur bedienbar**

| Taste | Wirkung |
|---|---|
| `Strg+N` | Neuer Patient |
| `Strg+F` | Suchen |
| `↓` oder `Eingabe` im Suchfeld | In die Liste wechseln |
| `F2` | Ausgewählten Patienten bearbeiten |
| `Eingabe` oder `Strg+S` | Speichern |
| `Esc` | Abbrechen bzw. Suche leeren |
| `Entf` in der Liste | Patienten löschen (mit Rückfrage) |

![Bearbeiten im dunklen Farbthema](docs/medflow-dunkel.png)

## Technologien

| Bereich | Einsatz |
|---|---|
| Sprache & Laufzeit | C# 14, .NET 10 (LTS) |
| Entwicklungsumgebung | Visual Studio 2026 |
| Oberfläche | WPF mit MVVM (CommunityToolkit.Mvvm) |
| Datenbank | SQLite über Entity Framework Core, Schema per Migrationen |
| Tests | xUnit (`[Fact]`, `[Theory]`/`[InlineData]`) |
| Versionsverwaltung | Git, GitHub, Feature-Branches |
| CI | GitHub Actions – Build und Tests bei jedem Push auf `main` und bei jedem Pull Request |

## Warum WPF?

MedFlow läuft an einem Windows-Arbeitsplatz, speichert Patientendaten lokal und lebt von schneller
Tastatureingabe. Daran wurden die Möglichkeiten gemessen:

| Framework | Bewertung für MedFlow |
|---|---|
| **WPF** | Gewählt. Teil von .NET, startet ohne Server und ohne Zusatzlaufzeit, volle Kontrolle über Tastatur, Fokus und Darstellung. Datenbindung passt direkt zu den ViewModels. |
| .NET MAUI | Lohnt sich, wenn dieselbe App auch auf Android, iOS oder macOS laufen soll. Das ist hier nicht gefordert, und die Bedienelemente sind stärker auf Mobilgeräte ausgelegt. |
| ASP.NET Core Blazor | Die richtige Wahl für mehrere Arbeitsplätze im Browser. Dann braucht es aber Server, Anmeldung und Rechteverwaltung, bevor echte Patientendaten sicher sind. |
| WinUI 3 | Microsofts Empfehlung für neue Windows-Apps. Bringt mit dem Windows App SDK eine zusätzliche Abhängigkeit mit, ohne dass MedFlow deren Funktionen braucht. |

Die Entscheidung ist umkehrbar: `MedFlow` enthält Domäne, Datenbank, Service und ViewModels ohne
eine einzige WPF-Referenz. Eine spätere REST-API oder Blazor-Oberfläche kann darauf aufsetzen.

## Projektstruktur

```
MedFlow/
├── MedFlow.slnx                     Projektmappe
├── MedFlow/                         Kern, unabhängig von der Oberfläche
│   ├── Models/                      Domäne: Patient samt Validierungsregeln
│   ├── Daten/                       DbContext, Speicherort, Migrationen
│   ├── Repositories/                Datenbankzugriff
│   ├── Services/                    Anwendungsfälle, Dublettenprüfung
│   ├── ViewModels/                  Zustand und Befehle der Oberfläche
│   └── Patientenverwaltung.cs       Einfacher Zugang für die Konsole
├── MedFlow.Desktop/                 WPF-Anwendung
│   ├── Themen/                      Farben (hell, dunkel, Kontrast) und Stile
│   └── Views/                       Fenster, Karteikarte, Formular
├── MedFlow.Konsole/                 Ursprüngliche Konsolenoberfläche
├── MedFlow.Tests/                   xUnit-Testprojekt
├── .github/workflows/dotnet.yml     CI-Pipeline
├── LEARNING_PROGRESS.md             Entwicklertagebuch
└── README.md
```

Abhängigkeiten zeigen nur in eine Richtung: Oberfläche → ViewModel → Service → Repository → Datenbank.
Die Domäne meldet Fehler über Exceptions, die Oberfläche entscheidet, wie sie angezeigt werden.

## Ausführen

```bash
git clone https://github.com/Azlan-Ainto/MedFlow.git
cd MedFlow
dotnet run --project MedFlow.Desktop
```

Voraussetzung: Windows 10 oder 11 und das .NET 10 SDK.

Die Daten liegen in `%LOCALAPPDATA%\MedFlow\medflow.db`. Mit der Umgebungsvariable `MEDFLOW_DB`
lässt sich eine andere Datei wählen, zum Beispiel zum Ausprobieren. Die Konsolenoberfläche
(`dotnet run --project MedFlow.Konsole`) arbeitet mit derselben Datenbank.

Nach einer Änderung am Modell wird eine Migration erzeugt; angewendet wird sie beim nächsten Start:

```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add <Name> --project MedFlow --output-dir Daten/Migrationen
```

## Tests

```bash
dotnet test
```

Derzeit 78 Tests über Validierung, Dublettenprüfung, Anlegen, Ändern und Löschen gegen eine echte
SQLite-Datenbank im Arbeitsspeicher sowie Suche, Sortierung und Formularverhalten der ViewModels.

## Projektstatus

In aktiver Entwicklung.

Patienten werden dauerhaft in SQLite gespeichert und über die Desktop-Anwendung verwaltet.

MedFlow ist ein Lernprojekt und **nicht für echte Patientendaten gedacht**: Es gibt keine Anmeldung,
und die Datenbankdatei ist nicht verschlüsselt.

## Commit-Konventionen

```
feat:     neue Funktion
fix:      Fehlerbehebung
test:     Tests hinzugefügt oder geändert
refactor: Umbau ohne Verhaltensänderung
docs:     Dokumentation
chore:    Projektpflege, Konfiguration
ci:       Build- und Pipeline-Änderungen
```

Beispiel: `feat: Pruefung auf doppelte Versichertennummern`

## Lernziele

Das Projekt dient dem Aufbau eines vollständigen Entwicklungsprozesses, nicht nur dem Schreiben
von C#-Code:

- objektorientierte Modellierung einer Fachdomäne, Kapselung, Trennung von Domäne und Oberfläche
- Validierung und Ausnahmebehandlung: Guard Clauses, Wahl des Exception-Typs, `Try`-Muster
- testgetriebene Entwicklung mit xUnit, inklusive der Gegenprobe, dass ein Test fehlschlagen kann
- Git und GitHub im Alltag: Branches, Commits, Pull Requests, Releases
- Continuous Integration mit GitHub Actions
- schrittweise Erweiterung zu Datenbank, REST-API und Web-Oberfläche
