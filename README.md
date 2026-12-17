<div align="center">

🦉 KnightOwl (RitterEule)

Ein 2D-Action-RPG/Abenteuerspiel, entwickelt mit C# und MonoGame

   

Steuere die Ritter-Eule durch eine Tiled-Map, sammle Gold und stelle dich dem bösen Schaf!

✨ Features • 🎮 Steuerung • 🗂️ Projektstruktur • ⚙️ Technische Highlights • 🚀 Starten

</div>

✨ Features

| Bereich | Beschreibung |
| --- | --- |
| **Bewegung** | Flüssige, framerate-unabhängige Steuerung in alle Richtungen (horizontal, vertikal & normalisiert diagonal). |
| **Kampfsystem** | Nahkampfangriff per Leertaste, eigene Angriffs-Hitbox, Einmal-Treffer-Sperre & Gegenangriff der KI (`_istAggressiv`). |
| **Kollision** | Achsengetrennte Bewegung mit kompakten Fuß-Hitboxen (`0.35f × 0.22f`) und Sockel-Collidern für Bäume. |
| **Kamera & Rendering** | 2D-Kamera mit `Matrix.CreateTranslation` im `SpriteBatch` & Trennung von Hintergrund- und Vordergrund-Layern. |
| **Animationen** | Zeitgesteuertes Frame-System (`Animationen`) mit Endlosschleife, Einmal-Abspielen, Reset & horizontaler Spiegelung. |


🎮 Steuerung

| Taste | Funktion | Zuständige Logik |
| --- | --- | --- |
| `W` / `A` / `S` / `D` | Bewegung nach oben, links, unten, rechts (diagonal normalisiert) | `Spieler.cs` (`Aktualisieren`) |
| `↑` / `↓` / `←` / `→` | Alternative Richtungssteuerung (horizontal, vertikal, diagonal) | `Spieler.cs` (`Aktualisieren`) |
| `Leertaste` (`Space`) | Nahkampfangriff starten & Animation zurücksetzen | `Spieler.cs` + `KnightOwl.cs` |
| `ESC` (`Escape`) | Spiel / Anwendung beenden | `KnightOwl.cs` (`Draw`) |


🗂️ Projektstruktur

| Datei / Bereich | Aufgabe im Projekt |
| --- | --- |
| `Program.cs` | Einstiegspunkt der Anwendung und Start von `KnightOwl`. |
| `KnightOwl.cs` | Haupt-GameLoop (`Update` / `Draw`), Welt- & HUD-Rendering, Vordergrund-/Hintergrund-Layer (`VordergrundStartIndex`), Trefferprüfung & `ESC`-Beenden. |
| `Figur.cs` | Abstrakte Basisklasse für Figuren (u. a. abstrakte `Aktualisieren`-Methode als Grundlage für Polymorphie). |
| `Spieler.cs` | Spielersteuerung, Bewegung, horizontale Spiegelung, Angriffslogik & Animationen sowie `Lebenspunkte`, `MaxLebenspunkte` und `Gold`. |
| `BoeseSchaf.cs` | Gegnerverhalten (Patrouille, Aggression `_istAggressiv` nach Treffer, Gegenangriff, Cooldown, Trefferblitz & Reset). |
| `Animationen.cs` | Zeitgesteuertes Frame-System (`vergangeneZeit` / Delta Time) mit Schleife, Einmal-Abspielen und Reset. |
| `Kollision.cs` | Kollisionslogik mit Fuß-Hitboxen und Sockel-Collidern für achsengetrennte Bewegung. |
| `Kamera.cs` | 2D-Kameraposition und Verschiebungsmatrix (`Matrix.CreateTranslation` mit `Vector3` / `0f` Z-Tiefe). |
| `Content/` | Grafiken, Spritesheets, Tileset und Tiled-Map-Daten. |


⚙️ Technische Highlights

<details> <summary><b>⏱️ Framerate-Unabhängigkeit (Delta Time)</b></summary> <br> Alle Bewegungen, Timer und Animationen nutzen <code>vergangeneZeit</code> (aus <code>gameTime.ElapsedGameTime.TotalSeconds</code>). So läuft das Spiel bei 60 FPS genauso schnell wie bei 144 FPS. </details>

<details> <summary><b>📦 Kompakte Fuß- & Sockel-Hitboxen</b></summary> <br> Durch <code>ErstelleKoerperHitbox</code> (<code>0.35f</code> Breite, <code>0.22f</code> Höhe am unteren Rand) und <code>nurUntererSockel: true</code> für <code>Baum_Collider</code> bleiben Figuren weder an transparenten Sprite-Rändern noch an Baumkronen hängen. </details>

<details> <summary><b>🎥 Kamera über TransformationsMatrix</b></summary> <br> <code>Map</code> zeichnet jedes Tile an seinen festen Weltkoordinaten. Die eigentliche Verschiebung übernimmt <code>Matrix.CreateTranslation(-Position.X, -Position.Y, 0f)</code> im <code>SpriteBatch.Begin(...)</code>. Das HUD nutzt einen eigenen <code>Begin()</code>-Aufruf ohne Matrix. </details>

<details> <summary><b>🔒 Saubere Kapselung & Polymorphie</b></summary> <br> <ul> <li><code>Lebenspunkte</code>, <code>MaxLebenspunkte</code> und <code>Gold</code> besitzen <code>public</code> Getter und <code>private set</code> – Änderungen laufen kontrolliert über <code>SchadenNehmen()</code>, <code>Heilen()</code> und <code>GoldHinzufuegen()</code>.</li> <li><code>Figur</code> definiert <code>public abstract void Aktualisieren(float vergangeneZeit)</code>, sodass künftig alle Figuren über eine gemeinsame <code>List<Figur></code> aktualisiert werden können.</li> </ul> </details>

🚀 Voraussetzungen & Start

Voraussetzungen: .NET SDK & MonoGame (gemäß .csproj-Konfiguration).

# Repository klonen
git clone <deine-repository-url>

# In den Projektordner wechseln
cd KnightOwl

# Spiel starten
dotnet run

🗺️ Geplante Erweiterungen

[ ] Einheitliche Verwaltung und Aktualisierung aller Figuren über eine gemeinsame List<Figur>

[ ] Weitere Gegner, Items & Level-Abschnitte

<div align="center">

Entwickelt mit ❤️, C# und MonoGame

</div>
