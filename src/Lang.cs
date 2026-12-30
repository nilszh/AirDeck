using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

// Sprache von Programm und Setup. Im Code stehen die deutschen Texte, T("…") liefert die englischen, wenn Englisch gewählt ist.
// Die Texte der beiden Webseiten stehen in web/lang.js.
static class Lang
{
    public static bool En;
    public static string Code { get { return En ? "en" : "de"; } }

    // Reihenfolge: --lang=, gespeicherte Wahl, sonst Englisch, also bei neuen Installationen.
    // Einstellungen von vor 1.19.0 kennen keine Sprache und bleiben deutsch.
    public static void Init(string[] args, params string[] configs)
    {
        En = true;
        foreach (var f in configs) if (File.Exists(f))
        {
            try { En = Regex.IsMatch(File.ReadAllText(f), "\"lang\"\\s*:\\s*\"en\""); } catch (IOException) { }
            break;
        }
        foreach (var a in args) if (a.StartsWith("--lang=")) En = a == "--lang=en";
    }

    // Geht in beide Richtungen, damit auch schon gemerkte Meldungen nach dem Umschalten passen.
    public static string T(string s)
    {
        string v;
        if (s == null) return null;
        if (En) return Words.TryGetValue(s, out v) ? v : s;
        if (back == null) { var b = new Dictionary<string, string>(); foreach (var w in Words) b[w.Value] = w.Key; back = b; }
        return !Words.ContainsKey(s) && back.TryGetValue(s, out v) ? v : s;
    }

    static Dictionary<string, string> back;
    static readonly Dictionary<string, string> Words = new Dictionary<string, string>
    {
        // Einstellungen
        { "Das Deck lässt sich nur am PC ändern.", "The deck can only be changed on the PC." },
        { "Diese Größe gibt es nicht.", "This size doesn't exist." },
        { "Das Gerät braucht einen Namen.", "The device needs a name." },
        { "Dieses Layout gibt es nicht mehr.", "This layout no longer exists." },
        { "Dieses Gerät ist nicht mehr gekoppelt.", "This device is no longer paired." },
        { "Dieses Profil gibt es nicht mehr.", "This profile no longer exists." },
        { "Mehr als ", "You can't have more than " },
        { " Profile pro Layout sind nicht möglich.", " profiles per layout." },
        { "Profil ", "Profile " },
        { "Ein Profil braucht einen Namen.", "A profile needs a name." },
        { "Das letzte Profil kann man nicht löschen.", "You can't delete the last profile." },
        { "Unbekannter Befehl.", "Unknown command." },
        { "Die Adresse muss mit http:// oder https:// beginnen.", "The address must start with http:// or https://." },
        { "Ein Ablauf braucht 1 bis 10 Schritte.", "A sequence needs 1 to 10 steps." },
        { "Diese Aktion ist am PC nicht bekannt.", "The PC doesn't know this action." },
        { "Die Taste braucht einen Namen.", "The button needs a name." },
        { "Das Deck wurde inzwischen woanders geändert. Bitte nochmal versuchen.", "The deck was changed somewhere else in the meantime. Please try again." },
        { "Jedes Layout braucht einen Namen.", "Every layout needs a name." },
        { "Zwei Tasten liegen auf demselben Platz.", "Two buttons are in the same spot." },
        { "Unbekanntes Widget.", "Unknown widget." },
        { "Zwei Tasten liegen im Querformat auf demselben Platz.", "Two buttons are in the same spot in landscape." },
        { "Es sind 1 bis 8 Layouts möglich.", "You can have 1 to 8 layouts." },
        { " läuft", " is running" },
        { " ist vorne", " is in front" },
        { "keine Regel trifft zu", "no rule applies" },
        { "Ungültige Regel.", "Invalid rule." },
        { "Ungültiges Standard-Layout.", "Invalid default layout." },
        { "Unter diesem Pfad liegt keine EXE-Datei.", "There is no EXE file at this path." },
        { "am PC für dieses Gerät eingestellt", "set for this device on the PC" },
        // Startbelegung
        { "E-Mail", "Email" },
        { "Mikro", "Mic" },
        { "Letztes Spiel", "Last game" },
        { "PC sperren", "Lock PC" },
        { "Spiel beenden", "Close game" },
        { "Stream-Setup", "Stream setup" },
        { "Es läuft schon ein anderes AirDeck. Beende es zuerst mit einem Rechtsklick auf das Symbol neben der Uhr.", "Another AirDeck is already running. Quit it first by right-clicking its icon next to the clock." },
        { "Alltag", "Everyday" },
        { "Standard", "Default" },
        { "https://www.google.de/", "https://www.google.com/" },
        // Discord
        { "Die Client-ID ist eine lange Zahl. Kopier sie nochmal aus Discord.", "The client ID is a long number. Copy it from Discord again." },
        { "Das Client Secret sieht nicht richtig aus. Kopier es nochmal aus Discord.", "The client secret doesn't look right. Copy it from Discord again." },
        { "Trag zuerst Client-ID und Client Secret ein.", "Enter the client ID and client secret first." },
        { "Discord-Mikro ist an", "Discord mic is on" },
        { "Discord-Mikro ist aus", "Discord mic is off" },
        { "Discord-Sound ist an", "Discord sound is on" },
        { "Discord-Sound ist aus", "Discord sound is off" },
        { "Discord ist am PC nicht geöffnet.", "Discord isn't open on the PC." },
        { "Discord ist noch nicht verbunden. Das geht am PC in AirDeck unter „Einstellungen“.", "Discord isn't connected yet. Set it up on the PC in AirDeck under “Settings”." },
        { "Discord erlaubt das Streamen über AirDeck gerade nicht.", "Discord doesn't allow streaming through AirDeck right now." },
        { "Geh in Discord zuerst in einen Sprachkanal.", "Join a voice channel in Discord first." },
        { "Du streamst schon. Beende zuerst den laufenden Stream.", "You're already streaming. Stop the current stream first." },
        { "Stream beendet", "Stream stopped" },
        { "Discord hat den laufenden Stream nicht beendet. Versuch es nochmal.", "Discord didn't stop the current stream. Try again." },
        { "Der alte Stream ist beendet. ", "The old stream has stopped. " },
        { "Es läuft kein Stream", "No stream is running" },
        { "Stream läuft", "Stream is live" },
        { "Wähl am PC in Discord aus, was du zeigen willst", "Choose what to share in Discord on the PC" },
        { "Hier musst du etwas auswählen. Das geht nur mit einer eigenen Taste, nicht in einem Ablauf.", "This needs a choice from you. It only works as its own button, not in a sequence." },
        { "Dieses Gerät ist gerade nicht angeschlossen.", "This device isn't connected right now." },
        { "Windows hat das Gerät nicht umgestellt.", "Windows didn't switch the device." },
        { "Kommunikation: ", "Communication: " },
        { "Lautsprecher: ", "Speakers: " },
        { "Mikrofon: ", "Microphone: " },
        { "Du bist schon in ", "You're already in " },
        { "Du streamst gerade. Beim Wechseln endet der Stream.", "You're streaming. Switching stops the stream." },
        { "Discord lässt dich nicht in diesen Kanal: ", "Discord won't let you into this channel: " },
        { "Verbunden mit ", "Connected to " },
        { "Du bist in keinem Sprachkanal", "You're not in a voice channel" },
        { "Verbindung getrennt", "Disconnected" },
        { "Diese Auswahl ist veraltet. Öffne sie nochmal.", "This list is out of date. Open it again." },
        { "Dieses Fenster ist nicht mehr offen.", "This window is no longer open." },
        { " wird gestreamt", " is being streamed" },
        { "Discord nimmt gerade von allein dein Spiel. Ich habe das wieder beendet. Tipp das Spiel selbst an oder wähl es in Discord am PC.", "Discord picked your game on its own, so AirDeck stopped the stream again. Tap the game itself or choose it in Discord on the PC." },
        { "Das hat in Discord nicht geklappt. Klick am PC in Discord auf „", "That didn't work in Discord. In Discord on the PC, click “" },
        { "“.", "”." },
        { "Die Verbindung zu Discord hat nicht geklappt.", "Couldn't connect to Discord." },
        { "Discord ist nicht geöffnet.", "Discord isn't open." },
        { "Discord sagt: ", "Discord says: " },
        { "Discord antwortet nicht.", "Discord isn't responding." },
        { "Klick auf „Verbinden“ und bestätige danach das Fenster in Discord.", "Click “Connect”, then confirm the window in Discord." },
        { "Bestätige jetzt das Fenster, das in Discord aufgegangen ist.", "Now confirm the window that opened in Discord." },
        { "Discord hat nicht zugestimmt: ", "Discord didn't agree: " },
        { "Discord hat die Anmeldung abgelehnt (", "Discord rejected the sign-in (" },
        { "). Prüfe Client Secret und Redirect, dann klick nochmal auf „Verbinden“.", "). Check the client secret and redirect, then click “Connect” again." },
        { "Fehler ", "error " },
        { "Discord ist im Internet gerade nicht erreichbar.", "Discord can't be reached online right now." },
        { "keine Antwort", "no response" },
        { "Discord ist nicht verbunden.", "Discord isn't connected." },
        { "Discord hat die Verbindung beendet.", "Discord closed the connection." },
        // GIFs und Bilder
        { "Das ist kein GIF und kein Bild.", "That isn't a GIF or an image." },
        { "Es sind schon ", "You already have " },
        { " GIFs und Bilder gespeichert. Lösche zuerst eins.", " GIFs and images saved. Delete one first." },
        { "Das wird noch auf einem Deck benutzt.", "This is still used on a deck." },
        { "Das Bild lässt sich nicht lesen. Nimm ein PNG oder JPG.", "The image can't be read. Use a PNG or JPG." },
        { "Bildschirm ", "Screen " },
        // Aktionen
        { " ist am PC nicht mehr installiert.", " is no longer installed on the PC." },
        { " in den Vordergrund geholt", " brought to the front" },
        { " gestartet", " started" },
        { " wird gestartet", " is starting" },
        { " geöffnet", " opened" },
        { " von ", " of " },
        { " Schritten ausgeführt", " steps done" },
        { "Diese Taste hat keine Aktion.", "This button has no action." },
        { "PC gesperrt", "PC locked" },
        { "Kein Mikrofon gefunden.", "No microphone found." },
        { "Mikrofon ist aus", "Microphone is off" },
        { "Mikrofon ist an", "Microphone is on" },
        { "Voriger Titel", "Previous track" },
        { "Wiedergabe umgeschaltet", "Playback toggled" },
        { "Nächster Titel", "Next track" },
        { "Lautstärke ", "Volume " },
        { "Hier gibt es gerade nichts zu regeln. Das Gerät ist aus oder das Programm hat keinen Ton.", "Nothing to control here right now. The device is off or the program has no sound." },
        { "Kein Lautsprecher gefunden.", "No speaker found." },
        { "Sound ist aus", "Sound is off" },
        { "Sound ist an", "Sound is on" },
        { "Es wurde noch kein Spiel erkannt.", "No game has been detected yet." },
        { "Es läuft kein erkanntes Spiel.", "No detected game is running." },
        { "Das Spiel lässt sich von hier nicht schließen. Beende es am PC.", "The game can't be closed from here. Close it on the PC." },
        { "Spiel wird geschlossen", "Closing the game" },
        // Programm
        { "AirDeck konnte nicht starten:\n", "AirDeck couldn't start:\n" },
        { "AirDeck öffnen", "Open AirDeck" },
        { "Mit Windows starten", "Start with Windows" },
        { "Nach Updates suchen", "Check for updates" },
        { "Beenden", "Quit" },
        { "zu groß", "too large" },
        { "Nicht gefunden", "Not found" },
        { "Dieses Handy ist nicht gekoppelt.", "This phone isn't paired." },
        { "Das hat am PC nicht geklappt: ", "That didn't work on the PC: " },
        { "Klick am PC in AirDeck links auf „Handy koppeln“ und versuche es nochmal.", "On the PC, click “Pair phone” on the left in AirDeck and try again." },
        { "Der Code stimmt nicht.", "The code is wrong." },
        { "Diese Taste gibt es nicht mehr.", "This button no longer exists." },
        // Updates
        { "Die Datei ist zu groß.", "The file is too large." },
        { "Die Suche nach Updates hat nicht geklappt. Prüf deine Internetverbindung und versuch es später nochmal.", "Couldn't check for updates. Check your internet connection and try again later." },
        { "Im Testbetrieb ist die Update-Suche aus.", "The update check is off in test mode." },
        { "Die Liste der Versionen ließ sich nicht laden. Prüf deine Internetverbindung und versuch es später nochmal.", "Couldn't load the list of versions. Check your internet connection and try again later." },
        { "Das läuft gerade schon.", "This is already in progress." },
        { "Diese Version gibt es nicht.", "This version doesn't exist." },
        { "Das Update wird gerade erst veröffentlicht oder ist unvollständig. Versuch es in ein paar Minuten nochmal.", "The update is still being published or is incomplete. Try again in a few minutes." },
        { "Das Update ließ sich nicht laden. Versuch es später nochmal.", "The update couldn't be downloaded. Try again later." },
        // PC-Befehle, Sicherung und OBS
        { "PC fährt herunter", "PC is shutting down" },
        { "PC startet neu", "PC is restarting" },
        { "PC geht in den Ruhezustand", "PC is hibernating" },
        { "PC geht in den Energiesparmodus", "PC is going to sleep" },
        { "Der PC ist gesperrt. Dann geht kein Screenshot.", "The PC is locked. Screenshots don't work then." },
        { "Screenshot liegt im Ordner „Bilder“", "Screenshot is in your Pictures folder" },
        { "Das ist keine Sicherung von AirDeck.", "This isn't an AirDeck backup." },
        { "Dafür fehlt die Rückfrage am Gerät. Lade das Deck dort neu.", "The device didn't ask for confirmation. Reload the deck there." },
        { "Hier gibt es gerade nichts stummzuschalten. Das Gerät ist aus oder das Programm hat keinen Ton.", "There is nothing to mute right now. The device is off or the program has no sound." },
        { "Der Port ist eine Zahl, meistens 4455.", "The port is a number, usually 4455." },
        { "Das Passwort ist zu lang.", "The password is too long." },
        { "OBS ist am PC nicht geöffnet.", "OBS isn't open on the PC." },
        { "OBS ist noch nicht verbunden. Das geht am PC in AirDeck unter „Einstellungen“.", "OBS isn't connected yet. Set it up on the PC in AirDeck under “Settings”." },
        { "OBS hat die Aufnahme nicht gestartet. Schau am PC in OBS nach.", "OBS didn't start the recording. Check OBS on the PC." },
        { "OBS beendet die Aufnahme noch.", "OBS is still stopping the recording." },
        { "Aufnahme läuft", "Recording" },
        { "Aufnahme beendet", "Recording stopped" },
        { "Diese Szene gibt es in OBS nicht mehr.", "This scene no longer exists in OBS." },
        { "Szene: ", "Scene: " },
        { "Diese Quelle gibt es in OBS nicht mehr.", "This source no longer exists in OBS." },
        { " ist eingeblendet", " is shown" },
        { " ist ausgeblendet", " is hidden" },
        { "OBS hat den Stream nicht gestartet. Prüf in OBS die Einstellungen unter „Stream“.", "OBS didn't start the stream. Check the settings under “Stream” in OBS." },
        { "OBS beendet den Stream noch.", "OBS is still stopping the stream." },
        { "OBS antwortet nicht. Ist in OBS unter „Werkzeuge“, „WebSocket-Servereinstellungen“ der Server eingeschaltet?", "OBS isn't responding. Is the server enabled in OBS under “Tools”, “WebSocket Server Settings”?" },
        { "Die Einstellungen von OBS sind nicht zu finden. Trag Port und Passwort selbst ein.", "Couldn't find the OBS settings. Enter the port and password yourself." },
        { "Schalte in OBS unter „Werkzeuge“, „WebSocket-Servereinstellungen“ den WebSocket-Server ein.", "Enable the WebSocket server in OBS under “Tools”, “WebSocket Server Settings”." },
        { "OBS nimmt das Passwort nicht an.", "OBS doesn't accept the password." },
        { "OBS ist nicht verbunden.", "OBS isn't connected." },
        { "OBS antwortet nicht.", "OBS isn't responding." },
        { "OBS sagt: ", "OBS says: " },
        // Entfernen und Setup
        { "AirDeck wird entfernt.\n\nSollen auch deine Layouts, GIFs und gekoppelten Handys gelöscht werden?\n\nJa: alles löschen\nNein: Einstellungen behalten", "AirDeck will be removed.\n\nDo you also want to delete your layouts, GIFs and paired phones?\n\nYes: delete everything\nNo: keep settings" },
        { "AirDeck entfernen", "Remove AirDeck" },
        { "AirDeck läuft noch. Beende es über das Symbol neben der Uhr und versuche es nochmal.", "AirDeck is still running. Quit it using the icon next to the clock and try again." },
        { "AirDeck wurde entfernt.", "AirDeck has been removed." },
        { "Das Update hat nicht geklappt, deine bisherige Version bleibt.\n", "The update didn't work. Your current version stays.\n" },
        { "AirDeck: dein Handy als Stream Deck", "AirDeck: your phone as a stream deck" },
        { "AirDeck installieren", "Install AirDeck" },
        { "Dein Handy wird zum Stream Deck für diesen PC. Installiert wird nur für dein Benutzerkonto.", "Turn your phone into a stream deck for this PC. It is installed for your user account only." },
        { "\n\nDeine bisherigen Layouts, GIFs und gekoppelten Handys werden übernommen.", "\n\nYour existing layouts, GIFs and paired phones will be kept." },
        { "Symbol auf dem Desktop", "Desktop icon" },
        { "Installieren", "Install" },
        { "Starten", "Start" },
        { "Fertig installiert.", "Installed." },
        { " Deine Einstellungen sind übernommen.", " Your settings have been carried over." },
        { "\n\nWichtig: Fragt Windows gleich nach der Firewall, klick auf „Zulassen“. Sonst erreicht dein Handy den PC nicht.", "\n\nImportant: if Windows asks about the firewall, click “Allow”. Otherwise your phone can't reach the PC." },
        { "Die Installation hat nicht geklappt:\n", "The installation didn't work:\n" },
    };
}
