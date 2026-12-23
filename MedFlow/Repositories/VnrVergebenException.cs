namespace MedFlow.Repositories;

/// <summary>
/// Die Versichertennummer gehört bereits zu einem anderen Patienten.
/// </summary>
/// <remarks>
/// Erbt von InvalidOperationException: Der Wert selbst ist in Ordnung,
/// der aktuelle Bestand lässt ihn nur nicht zu.
/// </remarks>
public class VnrVergebenException : InvalidOperationException
{
    public string Vnr { get; }

    public VnrVergebenException(string vnr, Exception? ursache = null)
        : base($"Ein Patient mit der Versichertennummer „{vnr}“ existiert bereits.", ursache)
    {
        Vnr = vnr;
    }
}
