using HubeSoft.Raumbuch.Modell;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace HubeSoft.Raumbuch.Daten;

public class Benutzer : IdentityUser
{
    public string Anzeigename { get; set; } = "";
    public bool IstAdmin { get; set; }
    public bool Aktiv { get; set; } = true;
}

/// <summary>SQLite kennt keinen Dezimaltyp. Gespeichert werden ganze Tausendstel, damit Sortieren und Rechnen exakt bleiben.</summary>
internal sealed class TausendstelWandler() : ValueConverter<decimal, long>(
    d => (long)Math.Round(d * 1000m, MidpointRounding.AwayFromZero), l => l / 1000m);

public class RaumbuchKontext(DbContextOptions<RaumbuchKontext> optionen) : IdentityDbContext<Benutzer>(optionen)
{
    public DbSet<Projekt> Projekte => Set<Projekt>();
    public DbSet<Gebaeude> Gebaeude => Set<Gebaeude>();
    public DbSet<Geschoss> Geschosse => Set<Geschoss>();
    public DbSet<Bereich> Bereiche => Set<Bereich>();
    public DbSet<Raumeinheit> Raumeinheiten => Set<Raumeinheit>();
    public DbSet<Raumtyp> Raumtypen => Set<Raumtyp>();
    public DbSet<Bedarf> Bedarfe => Set<Bedarf>();
    public DbSet<Merkmaldefinition> Merkmale => Set<Merkmaldefinition>();
    public DbSet<Preisposition> Preise => Set<Preisposition>();
    public DbSet<Raum> Raeume => Set<Raum>();
    public DbSet<Wand> Waende => Set<Wand>();
    public DbSet<Fenster> Fenster => Set<Fenster>();
    public DbSet<Tuer> Tueren => Set<Tuer>();
    public DbSet<Tuerseite> Tuerseiten => Set<Tuerseite>();
    public DbSet<Anhang> Anhaenge => Set<Anhang>();
    public DbSet<Ausstattung> Ausstattungen => Set<Ausstattung>();
    public DbSet<Raumstand> Raumstaende => Set<Raumstand>();
    public DbSet<Mangel> Maengel => Set<Mangel>();
    public DbSet<Pruefergebnis> Pruefergebnisse => Set<Pruefergebnis>();
    public DbSet<Nummernkreis> Nummernkreise => Set<Nummernkreis>();
    public DbSet<Projektstand> Projektstaende => Set<Projektstand>();
    public DbSet<Ausschreibung> Ausschreibungen => Set<Ausschreibung>();
    public DbSet<Gebaeudemodell> Gebaeudemodelle => Set<Gebaeudemodell>();
    public DbSet<Katalogeintrag> Katalog => Set<Katalogeintrag>();
    public DbSet<VdiHeizkoerper> VdiHeizkoerper => Set<VdiHeizkoerper>();
    public DbSet<Projektrolle> Projektrollen => Set<Projektrolle>();
    public DbSet<Protokolleintrag> Protokoll => Set<Protokolleintrag>();
    public DbSet<Berichtsvorlage> Berichtsvorlagen => Set<Berichtsvorlage>();

    protected override void ConfigureConventions(ModelConfigurationBuilder k) =>
        k.Properties<decimal>().HaveConversion<TausendstelWandler>();

    protected override void OnModelCreating(ModelBuilder m)
    {
        base.OnModelCreating(m);
        foreach (var t in new[] { typeof(Leuchte), typeof(Elektroanschluss), typeof(Datenanschluss), typeof(Brandmelder), typeof(Entwaesserung),
                                  typeof(Entnahmestelle), typeof(Heizkoerper), typeof(Sanitaerobjekt), typeof(Medienanschluss), typeof(Wartung) })
            m.Entity(t);

        foreach (var t in m.Model.GetEntityTypes().Where(t => typeof(Datensatz).IsAssignableFrom(t.ClrType)).ToList())
        {
            var e = m.Entity(t.ClrType);
            e.Property(nameof(Datensatz.Version)).IsConcurrencyToken();
            foreach (var f in Feld.Von(t.ClrType).Where(f => f.Typ == typeof(string)))
                e.Property(f.Name).HasMaxLength(f.Angaben.Laenge);
            if (typeof(IGekennzeichnet).IsAssignableFrom(t.ClrType)) e.HasIndex(nameof(IGekennzeichnet.Kennzeichen));
        }

        m.Entity<Gebaeude>().HasIndex(x => new { x.ProjektId, x.Kurz }).IsUnique();
        m.Entity<Geschoss>().HasIndex(x => new { x.GebaeudeId, x.Kurz }).IsUnique();
        m.Entity<Bereich>().HasIndex(x => new { x.GebaeudeId, x.Kurz }).IsUnique();
        m.Entity<Raumeinheit>().HasIndex(x => new { x.GebaeudeId, x.Kurz }).IsUnique();
        m.Entity<Raumtyp>().HasIndex(x => new { x.ProjektId, x.Name }).IsUnique();
        m.Entity<Raum>(e =>
        {
            e.HasIndex(x => new { x.GebaeudeId, x.Nummer }).IsUnique();
            e.HasOne(x => x.Geschoss).WithMany().HasForeignKey(x => x.GeschossId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Bereich).WithMany().HasForeignKey(x => x.BereichId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Raumeinheit).WithMany().HasForeignKey(x => x.RaumeinheitId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Raumtyp).WithMany().HasForeignKey(x => x.RaumtypId).OnDelete(DeleteBehavior.SetNull);
        });
        m.Entity<Ausstattung>(e =>
        {
            // Beide Verweise sind einzeln optional, genau einer ist gesetzt
            e.HasOne(x => x.Raum).WithMany(x => x.Ausstattungen).HasForeignKey(x => x.RaumId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Raumeinheit).WithMany(x => x.Ausstattungen).HasForeignKey(x => x.RaumeinheitId).OnDelete(DeleteBehavior.Cascade);
        });
        m.Entity<Merkmaldefinition>(e =>
        {
            e.HasIndex(x => new { x.ProjektId, x.Kennung }).IsUnique(); e.Ignore(x => x.Auswahl);
            e.HasOne(x => x.Projekt).WithMany(x => x.Merkmale).HasForeignKey(x => x.ProjektId).OnDelete(DeleteBehavior.Cascade);
        });
        m.Entity<Preisposition>().HasOne(x => x.Projekt).WithMany(x => x.Preise).HasForeignKey(x => x.ProjektId).OnDelete(DeleteBehavior.Cascade);
        m.Entity<Bedarf>(e =>
        {
            e.HasOne(x => x.Raumtyp).WithMany().HasForeignKey(x => x.RaumtypId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Gebaeude).WithMany().HasForeignKey(x => x.GebaeudeId).OnDelete(DeleteBehavior.Cascade);
        });
        m.Entity<Wand>().HasIndex(x => new { x.RaumId, x.Nummer }).IsUnique();
        m.Entity<Fenster>().HasIndex(x => new { x.WandId, x.Nummer }).IsUnique();
        m.Entity<Wartung>(e =>
        {
            // Verweise sind einzeln optional (genau einer ist gesetzt), das Löschen des Bauteils nimmt seine Wartungen trotzdem mit
            e.HasOne(x => x.Ausstattung).WithMany(x => x.Wartungen).HasForeignKey(x => x.AusstattungId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Heizkoerper).WithMany(x => x.Wartungen).HasForeignKey(x => x.HeizkoerperId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Tuer).WithMany(x => x.Wartungen).HasForeignKey(x => x.TuerId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Brandmelder).WithMany(x => x.Wartungen).HasForeignKey(x => x.BrandmelderId).OnDelete(DeleteBehavior.Cascade);
            e.Ignore(x => x.Bauteil);
        });
        m.Entity<Raumstand>().HasIndex(x => new { x.RaumId, x.Gewerk }).IsUnique();
        m.Entity<Pruefergebnis>().HasIndex(x => new { x.RaumId, x.Gewerk, x.Pruefpunkt }).IsUnique();
        m.Entity<Mangel>().HasIndex(x => new { x.ProjektId, x.Nummer }).IsUnique();
        m.Entity<Nummernkreis>(e => { e.HasKey(x => x.ProjektId); e.Property(x => x.ProjektId).ValueGeneratedNever(); e.HasOne<Projekt>().WithOne().HasForeignKey<Nummernkreis>(x => x.ProjektId).OnDelete(DeleteBehavior.Cascade); });
        m.Entity<Anhang>().HasOne(x => x.Mangel).WithMany(x => x.Fotos).HasForeignKey(x => x.MangelId).OnDelete(DeleteBehavior.Cascade);
        m.Entity<Tuer>().HasIndex(x => new { x.GebaeudeId, x.Nummer }).IsUnique();
        m.Entity<Tuerseite>().HasIndex(x => new { x.TuerId, x.WandId }).IsUnique();
        m.Entity<AnhangInhalt>(e =>
        {
            e.HasKey(x => x.AnhangId);
            e.HasOne<Anhang>().WithOne(a => a.Inhalt).HasForeignKey<AnhangInhalt>(x => x.AnhangId).OnDelete(DeleteBehavior.Cascade);
        });
        m.Entity<Projektstand>(e =>
        {
            e.HasIndex(x => new { x.ProjektId, x.ZeitUtc }); e.Property(x => x.Name).HasMaxLength(120);
            e.HasOne<Projekt>().WithMany().HasForeignKey(x => x.ProjektId).OnDelete(DeleteBehavior.Cascade);
        });
        m.Entity<ProjektstandInhalt>(e =>
        {
            e.HasKey(x => x.ProjektstandId);
            e.HasOne<Projektstand>().WithOne(x => x.Inhalt).HasForeignKey<ProjektstandInhalt>(x => x.ProjektstandId).OnDelete(DeleteBehavior.Cascade);
        });
        m.Entity<Ausschreibung>(e =>
        {
            e.HasIndex(x => new { x.ProjektId, x.ZeitUtc }); e.Property(x => x.Name).HasMaxLength(60); e.Property(x => x.Kennung).HasMaxLength(32);
            e.HasOne<Projekt>().WithMany().HasForeignKey(x => x.ProjektId).OnDelete(DeleteBehavior.Cascade);
        });
        m.Entity<Gebaeudemodell>(e =>
        {
            e.HasIndex(x => x.ProjektId); e.Property(x => x.Dateiname).HasMaxLength(200); e.Property(x => x.Kennung).HasMaxLength(32);
            e.HasOne<Projekt>().WithMany().HasForeignKey(x => x.ProjektId).OnDelete(DeleteBehavior.Cascade);
        });
        m.Entity<AusschreibungInhalt>(e =>
        {
            e.HasKey(x => x.AusschreibungId);
            e.HasOne<Ausschreibung>().WithOne(x => x.Inhalt).HasForeignKey<AusschreibungInhalt>(x => x.AusschreibungId).OnDelete(DeleteBehavior.Cascade);
        });
        m.Entity<Katalogeintrag>().HasIndex(x => new { x.Art, x.Schluessel }).IsUnique();
        m.Entity<VdiHeizkoerper>().HasIndex(x => x.Firma);
        m.Entity<Projektrolle>(e =>
        {
            e.HasIndex(x => new { x.BenutzerId, x.ProjektId }).IsUnique();
            e.HasOne<Benutzer>().WithMany().HasForeignKey(x => x.BenutzerId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Projekt>().WithMany().HasForeignKey(x => x.ProjektId).OnDelete(DeleteBehavior.Cascade);
        });
        m.Entity<Berichtsvorlage>().HasOne<Projekt>().WithMany().HasForeignKey(x => x.ProjektId).OnDelete(DeleteBehavior.Cascade);
        // Protokoll bewusst ohne Fremdschlüssel: Es bleibt erhalten, wenn der Datensatz gelöscht wird
        m.Entity<Protokolleintrag>(e => { e.HasIndex(x => x.RaumId); e.HasIndex(x => new { x.ProjektId, x.ZeitUtc }); });
    }

    public static string Verbindung(string datei) => $"Data Source={datei};Default Timeout=15";
}

/// <summary>Nur für „dotnet ef“.</summary>
internal sealed class KontextFuerEntwurf : IDesignTimeDbContextFactory<RaumbuchKontext>
{
    public RaumbuchKontext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<RaumbuchKontext>().UseSqlite("Data Source=entwurf.db").Options);
}
