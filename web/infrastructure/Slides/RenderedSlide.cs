namespace web.Infrastructure.Slides;

public class RenderedSlide
{
    /// <summary>Renset HTML, som er sikker at sætte ind på siden.</summary>
    public string Html { get; set; } = string.Empty;

    /// <summary>Det, der blev fjernet, fx "elementet &lt;script&gt;" eller "klassen ukendt".</summary>
    public List<string> Removed { get; set; } = [];

    /// <summary>Alle data-asset i den rækkefølge, de står. Også dem, der mangler.</summary>
    public List<string> Assets { get; set; } = [];

    /// <summary>data-asset, der mangler eller ikke kan vises.</summary>
    public List<string> MissingAssets { get; set; } = [];

    /// <summary>Slidet har både rammer og indhold ved siden af dem. De bliver tegnet oven i hinanden.</summary>
    public bool HasContentBesideFrames { get; set; }

    /// <summary>En ramme mangler sin plads eller størrelse, eller den er ugyldig.</summary>
    public bool HasFrameWithoutPlace { get; set; }

    /// <summary>En ramme går ud over kanten af lærredet.</summary>
    public bool HasFrameOutside { get; set; }

    /// <summary>Slidets synlige tekst.</summary>
    public string Text { get; set; } = string.Empty;
}
