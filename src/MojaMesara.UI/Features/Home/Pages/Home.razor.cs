namespace MojaMesara.UI.Features.Home.Pages;

/// <summary>
/// Landing page. Categories and steps are static marketing copy; the featured shops are demo content,
/// labelled as such on the page, until real shops come from the shops API.
/// </summary>
public partial class Home
{
    private const string Images = "_content/MojaMesara.UI/images/";

    private static readonly Category[] Categories =
    [
        new("Junetina", "Biftek, rozbratna, mleveno za ćufte.", Images + "cat-beef.svg"),
        new("Svinjetina", "Vrat, karmenadle, rebarca za roštilj.", Images + "cat-pork.svg"),
        new("Piletina", "Belo meso, bataci, cela pilad.", Images + "cat-chicken.svg"),
        new("Suhomesnato", "Domaća slanina, kobasice, pršuta.", Images + "cat-cured.svg"),
    ];

    private static readonly Step[] Steps =
    [
        new(1, "Izaberi mesaru", "Pogledaj mesare u svom gradu, njihovu ponudu, cene i radno vreme."),
        new(2, "Naruči unapred", "Složi korpu i izaberi termin kada ti odgovara da preuzmeš porudžbinu."),
        new(3, "Preuzmi bez čekanja", "Mesar sprema porudžbinu na vreme, a ti samo svratiš i preuzmeš."),
    ];

    private static readonly FeaturedShop[] FeaturedShops =
    [
        new("Mesara Kod Mileta", "Beograd", "4,9", "Junetina sa domaćih farmi i zrelo meso za roštilj.", "Pon-Sub 7-20h", Images + "shop-1.svg"),
        new("Zlatiborska kuća", "Novi Sad", "4,8", "Pršuta, slanina i kobasice sušene na tradicionalan način.", "Pon-Ned 8-21h", Images + "shop-2.svg"),
        new("Mesnica Šumadija", "Kragujevac", "4,7", "Sveža svinjetina i piletina, priprema po želji kupca.", "Pon-Sub 7-19h", Images + "shop-3.svg"),
    ];

    private sealed record Category(string Name, string Description, string Image);

    private sealed record Step(int Number, string Title, string Text);

    private sealed record FeaturedShop(string Name, string City, string Rating, string Specialty, string Hours, string Image);
}
