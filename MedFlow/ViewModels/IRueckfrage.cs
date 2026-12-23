namespace MedFlow.ViewModels;

/// <summary>
/// Stellt dem Benutzer eine Ja/Nein-Frage. Das ViewModel kennt nur diesen
/// Vertrag, damit es ohne echtes Fenster testbar bleibt.
/// </summary>
public interface IRueckfrage
{
    Task<bool> BestaetigenAsync(string titel, string text, string jaText, string neinText);
}
