using System.Globalization;

namespace TimeTestNDI;

/// <summary>
/// Traduccions (català / anglès / castellà). Ús: Loc.T("Clau") o Loc.F("Clau", arguments).
/// En canviar d'idioma, la finestra torna a escriure els seus textos (MainForm.ApplyTexts).
/// </summary>
public static class Loc
{
    public static readonly (string Code, string Label)[] Languages =
    {
        ("ca", "Català"),
        ("es", "Español"),
        ("en", "English"),
    };

    public static string Lang { get; private set; } = "ca";

    public static void SetLanguage(string? lang) => Lang = lang is "en" or "es" ? lang : "ca";

    /// <summary>Idioma inicial si l'usuari encara no n'ha triat cap: el de Windows si és català o castellà, si no anglès.</summary>
    public static string DefaultFromSystem()
    {
        var c = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        return c is "ca" or "es" ? c : "en";
    }

    public static string T(string key)
    {
        if (!D.TryGetValue(key, out var v)) return key;
        return Lang switch { "en" => v.en, "es" => v.es, _ => v.ca };
    }

    public static string F(string key, params object[] args) =>
        string.Format(CultureInfo.CurrentCulture, T(key), args);

    private static readonly Dictionary<string, (string ca, string en, string es)> D = new()
    {
        // ---- Finestra ----
        ["AppName"] = ("EMET NDI TIMER", "EMET NDI TIMER", "EMET NDI TIMER"),
        ["WindowTitle"] = ("EMET NDI TIMER — patró de proves de timing", "EMET NDI TIMER — timing test pattern", "EMET NDI TIMER — patrón de pruebas de timing"),
        ["Language"] = ("Idioma", "Language", "Idioma"),
        ["SourceName"] = ("Nom de la font NDI", "NDI source name", "Nombre de la fuente NDI"),
        ["Groups"] = ("Grups NDI (opcional, separats per comes)", "NDI groups (optional, comma-separated)", "Grupos NDI (opcional, separados por comas)"),
        ["Resolution"] = ("Resolució", "Resolution", "Resolución"),
        ["ResCustom"] = ("Personalitzada…", "Custom…", "Personalizada…"),
        ["ResVertical"] = ("vertical", "vertical", "vertical"),
        ["Fps"] = ("Quadres per segon (FPS)", "Frames per second (FPS)", "Fotogramas por segundo (FPS)"),
        ["DropFrame"] = ("Timecode drop-frame (29.97 / 59.94)", "Drop-frame timecode (29.97 / 59.94)", "Timecode drop-frame (29.97 / 59.94)"),
        ["Audio"] = ("Enviar àudio (beep sincronitzat amb el flaix)", "Send audio (beep synced with the flash)", "Enviar audio (beep sincronizado con el flash)"),
        ["BeepHz"] = ("Freqüència del beep (Hz)", "Beep frequency (Hz)", "Frecuencia del beep (Hz)"),
        ["FlashFrames"] = ("Durada del flaix / beep (quadres)", "Flash / beep length (frames)", "Duración del flash / beep (fotogramas)"),
        ["Start"] = ("▶  INICIAR EMISSIÓ", "▶  START SENDING", "▶  INICIAR EMISIÓN"),
        ["Stop"] = ("■  ATURAR EMISSIÓ", "■  STOP SENDING", "■  DETENER EMISIÓN"),
        ["Stopped"] = ("Aturat", "Stopped", "Detenido"),
        ["Error"] = ("Error", "Error", "Error"),
        ["Live"] = ("● EN DIRECTE — {0}x{1} @ {2}", "● LIVE — {0}x{1} @ {2}", "● EN DIRECTO — {0}x{1} @ {2}"),
        ["NdiVersion"] = ("NDI: {0}", "NDI: {0}", "NDI: {0}"),
        ["NdiMissing"] = ("⚠ No s'ha trobat l'NDI Runtime. Instal·la NDI Tools o l'NDI Runtime (ndi.video).",
                          "⚠ NDI Runtime not found. Install NDI Tools or the NDI Runtime (ndi.video).",
                          "⚠ No se ha encontrado el NDI Runtime. Instala NDI Tools o el NDI Runtime (ndi.video)."),
        ["NeedName"] = ("Cal un nom per a la font NDI.", "The NDI source needs a name.", "La fuente NDI necesita un nombre."),
        ["Stats"] = ("Quadres enviats : {0}\nFPS real        : {1:0.00} / {2:0.###}\nRender          : {3:0.0} ms (màx {4:0.0})\nConnexions NDI  : {5}\nRetards (>2,5q) : {6}",
                     "Frames sent     : {0}\nReal FPS        : {1:0.00} / {2:0.###}\nRender          : {3:0.0} ms (max {4:0.0})\nNDI connections : {5}\nLate (>2.5 fr.) : {6}",
                     "Fotogramas env. : {0}\nFPS real        : {1:0.00} / {2:0.###}\nRender          : {3:0.0} ms (máx {4:0.0})\nConexiones NDI  : {5}\nRetrasos (>2,5f): {6}"),

        // ---- Errors de l'emissor ----
        ["ErrNdiInit"] = ("NDI no s'ha pogut inicialitzar (CPU no compatible?).", "NDI could not be initialized (unsupported CPU?).", "NDI no se ha podido inicializar (¿CPU no compatible?)."),
        ["ErrNdiCreate"] = ("No s'ha pogut crear l'emissor NDI.", "Could not create the NDI sender.", "No se ha podido crear el emisor NDI."),
        ["ErrNdiDll"] = ("No s'ha trobat Processing.NDI.Lib.x64.dll. Instal·la l'NDI Runtime o NDI Tools (ndi.video).",
                         "Processing.NDI.Lib.x64.dll not found. Install the NDI Runtime or NDI Tools (ndi.video).",
                         "No se ha encontrado Processing.NDI.Lib.x64.dll. Instala el NDI Runtime o NDI Tools (ndi.video)."),

        // ---- Textos del patró (imatge NDI) ----
        ["PatCircle"] = ("1 volta = 1 segon", "1 turn = 1 second", "1 vuelta = 1 segundo"),
        ["PatFlash"] = ("FLAIX + BEEP", "FLASH + BEEP", "FLASH + BEEP"),
        ["PatLadder"] = ("ESCALA DE QUADRES  0–{0}", "FRAME LADDER  0–{0}", "ESCALA DE FOTOGRAMAS  0–{0}"),
        ["PatScan"] = ("BARRA D'ESCOMBRAT  ·  un pas per quadre", "SWEEP BAR  ·  one step per frame", "BARRA DE BARRIDO  ·  un paso por fotograma"),
        ["PatCode"] = ("CODI BINARI DEL QUADRE  ·  {0} bits, MSB a l'esquerra", "BINARY FRAME CODE  ·  {0} bits, MSB on the left", "CÓDIGO BINARIO DEL FOTOGRAMA  ·  {0} bits, MSB a la izquierda"),
    };
}
