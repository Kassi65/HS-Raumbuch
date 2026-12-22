using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HubeSoft.Raumbuch.Daten.Migrationen
{
    /// <inheritdoc />
    public partial class Anfang : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUsers",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    Anzeigename = table.Column<string>(type: "TEXT", nullable: false),
                    IstAdmin = table.Column<bool>(type: "INTEGER", nullable: false),
                    Aktiv = table.Column<bool>(type: "INTEGER", nullable: false),
                    UserName = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "INTEGER", nullable: false),
                    PasswordHash = table.Column<string>(type: "TEXT", nullable: true),
                    SecurityStamp = table.Column<string>(type: "TEXT", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "TEXT", nullable: true),
                    PhoneNumber = table.Column<string>(type: "TEXT", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "INTEGER", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Katalog",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Art = table.Column<string>(type: "TEXT", nullable: false),
                    Schluessel = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false),
                    TextDe = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    TextEn = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    TextEs = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    TextFr = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    Sortierung = table.Column<int>(type: "INTEGER", nullable: false),
                    Aktiv = table.Column<bool>(type: "INTEGER", nullable: false),
                    Version = table.Column<int>(type: "INTEGER", nullable: false),
                    GeaendertUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GeaendertVon = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Katalog", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Projekte",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Nummer = table.Column<string>(type: "TEXT", maxLength: 40, nullable: true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Bauherr = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Strasse = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Plz = table.Column<string>(type: "TEXT", maxLength: 12, nullable: true),
                    Ort = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    AbzugFlaeche = table.Column<long>(type: "INTEGER", nullable: false),
                    AbzugLaenge = table.Column<long>(type: "INTEGER", nullable: false),
                    Bemerkung = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Version = table.Column<int>(type: "INTEGER", nullable: false),
                    GeaendertUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GeaendertVon = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Projekte", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Protokoll",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ZeitUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Benutzer = table.Column<string>(type: "TEXT", nullable: false),
                    ProjektId = table.Column<int>(type: "INTEGER", nullable: true),
                    RaumId = table.Column<int>(type: "INTEGER", nullable: true),
                    Art = table.Column<string>(type: "TEXT", nullable: false),
                    DatensatzId = table.Column<int>(type: "INTEGER", nullable: false),
                    Titel = table.Column<string>(type: "TEXT", nullable: false),
                    Aktion = table.Column<int>(type: "INTEGER", nullable: false),
                    Feld = table.Column<string>(type: "TEXT", nullable: true),
                    Alt = table.Column<string>(type: "TEXT", nullable: true),
                    Neu = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Protokoll", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "VdiHeizkoerper",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Firma = table.Column<string>(type: "TEXT", nullable: false),
                    Stand = table.Column<string>(type: "TEXT", nullable: true),
                    Art = table.Column<string>(type: "TEXT", nullable: true),
                    Serie = table.Column<string>(type: "TEXT", nullable: true),
                    Typ = table.Column<string>(type: "TEXT", nullable: true),
                    Kennung = table.Column<string>(type: "TEXT", nullable: true),
                    BauhoeheMm = table.Column<int>(type: "INTEGER", nullable: true),
                    BautiefeMm = table.Column<int>(type: "INTEGER", nullable: true),
                    BaulaengeMm = table.Column<int>(type: "INTEGER", nullable: true),
                    Normwaerme = table.Column<long>(type: "INTEGER", nullable: true),
                    Exponent = table.Column<long>(type: "INTEGER", nullable: true),
                    Anstrichflaeche = table.Column<long>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VdiHeizkoerper", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    RoleId = table.Column<string>(type: "TEXT", nullable: false),
                    ClaimType = table.Column<string>(type: "TEXT", nullable: true),
                    ClaimValue = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    UserId = table.Column<string>(type: "TEXT", nullable: false),
                    ClaimType = table.Column<string>(type: "TEXT", nullable: true),
                    ClaimValue = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "TEXT", nullable: false),
                    ProviderKey = table.Column<string>(type: "TEXT", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "TEXT", nullable: true),
                    UserId = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "TEXT", nullable: false),
                    RoleId = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "TEXT", nullable: false),
                    LoginProvider = table.Column<string>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Value = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Berichtsvorlagen",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ProjektId = table.Column<int>(type: "INTEGER", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Liste = table.Column<string>(type: "TEXT", nullable: false),
                    Spalten = table.Column<string>(type: "TEXT", nullable: false),
                    Filter = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Berichtsvorlagen", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Berichtsvorlagen_Projekte_ProjektId",
                        column: x => x.ProjektId,
                        principalTable: "Projekte",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Gebaeude",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ProjektId = table.Column<int>(type: "INTEGER", nullable: false),
                    Kurz = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Strasse = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Plz = table.Column<string>(type: "TEXT", maxLength: 12, nullable: true),
                    Ort = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Bemerkung = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Version = table.Column<int>(type: "INTEGER", nullable: false),
                    GeaendertUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GeaendertVon = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Gebaeude", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Gebaeude_Projekte_ProjektId",
                        column: x => x.ProjektId,
                        principalTable: "Projekte",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Projektrollen",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    BenutzerId = table.Column<string>(type: "TEXT", nullable: false),
                    ProjektId = table.Column<int>(type: "INTEGER", nullable: false),
                    Rolle = table.Column<int>(type: "INTEGER", nullable: false),
                    Fachbereiche = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Projektrollen", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Projektrollen_AspNetUsers_BenutzerId",
                        column: x => x.BenutzerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Projektrollen_Projekte_ProjektId",
                        column: x => x.ProjektId,
                        principalTable: "Projekte",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Raumtypen",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ProjektId = table.Column<int>(type: "INTEGER", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Nutzungsart = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    MinFlaeche = table.Column<long>(type: "INTEGER", nullable: true),
                    MinHoeheMm = table.Column<int>(type: "INTEGER", nullable: true),
                    MinTempWinter = table.Column<long>(type: "INTEGER", nullable: true),
                    MaxTempSommer = table.Column<long>(type: "INTEGER", nullable: true),
                    MinLuftwechsel = table.Column<long>(type: "INTEGER", nullable: true),
                    MinSchalldaemmung = table.Column<int>(type: "INTEGER", nullable: true),
                    MinBeleuchtung = table.Column<int>(type: "INTEGER", nullable: true),
                    MinSteckdosen = table.Column<int>(type: "INTEGER", nullable: true),
                    MinDatenanschluesse = table.Column<int>(type: "INTEGER", nullable: true),
                    MussBarrierefrei = table.Column<bool>(type: "INTEGER", nullable: false),
                    Bemerkung = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Version = table.Column<int>(type: "INTEGER", nullable: false),
                    GeaendertUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GeaendertVon = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Raumtypen", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Raumtypen_Projekte_ProjektId",
                        column: x => x.ProjektId,
                        principalTable: "Projekte",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Bereiche",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    GebaeudeId = table.Column<int>(type: "INTEGER", nullable: false),
                    Kurz = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Bemerkung = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Version = table.Column<int>(type: "INTEGER", nullable: false),
                    GeaendertUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GeaendertVon = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Bereiche", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Bereiche_Gebaeude_GebaeudeId",
                        column: x => x.GebaeudeId,
                        principalTable: "Gebaeude",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Geschosse",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    GebaeudeId = table.Column<int>(type: "INTEGER", nullable: false),
                    Kurz = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    HoehenlageMm = table.Column<int>(type: "INTEGER", nullable: false),
                    Bemerkung = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Version = table.Column<int>(type: "INTEGER", nullable: false),
                    GeaendertUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GeaendertVon = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Geschosse", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Geschosse_Gebaeude_GebaeudeId",
                        column: x => x.GebaeudeId,
                        principalTable: "Gebaeude",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Tueren",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    GebaeudeId = table.Column<int>(type: "INTEGER", nullable: false),
                    Nummer = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    BreiteMm = table.Column<int>(type: "INTEGER", nullable: true),
                    HoeheMm = table.Column<int>(type: "INTEGER", nullable: true),
                    Oeffnungsart = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Schlagrichtung = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Tuertyp = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Schalldaemmung = table.Column<int>(type: "INTEGER", nullable: true),
                    Rahmentuer = table.Column<bool>(type: "INTEGER", nullable: false),
                    Tuerstopper = table.Column<bool>(type: "INTEGER", nullable: false),
                    Anforderungen = table.Column<string>(type: "TEXT", maxLength: 255, nullable: true),
                    Bemerkung = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Material = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    DickeMm = table.Column<int>(type: "INTEGER", nullable: true),
                    Innenleben = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Farbe = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Falz = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Dichtung = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Glasausschnitt = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Gewicht = table.Column<int>(type: "INTEGER", nullable: true),
                    Zargentyp = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Zargenmaterial = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Zargenfarbe = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Zargenfalz = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Zargendichtung = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Oberlicht = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Bandqualitaet = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Bandtyp = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Bandanzahl = table.Column<int>(type: "INTEGER", nullable: true),
                    Bandmaterial = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Bandlagerung = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Bandverstellung = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Bandbelastbarkeit = table.Column<int>(type: "INTEGER", nullable: true),
                    Beschlagsart = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Beschlagsqualitaet = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Beschlagsmaterial = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Druecker = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Knopf = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Rosette = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Stossgriff = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Obentuerschliesser = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Schlosstyp = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Schliesswerk = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Zylinderlaenge = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Schluesselnummer = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Panikfunktion = table.Column<bool>(type: "INTEGER", nullable: false),
                    StandfluegelMm = table.Column<int>(type: "INTEGER", nullable: true),
                    StandfluegelBeschlag = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    StandfluegelSchliesser = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Bodenhuelse = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    StandfluegelGlas = table.Column<bool>(type: "INTEGER", nullable: false),
                    Schliessfolge = table.Column<bool>(type: "INTEGER", nullable: false),
                    Falztreibriegel = table.Column<bool>(type: "INTEGER", nullable: false),
                    StandfluegelPanik = table.Column<bool>(type: "INTEGER", nullable: false),
                    Brandschutz = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Einbruchschutz = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Magnetkontakte = table.Column<int>(type: "INTEGER", nullable: true),
                    Riegelkontakte = table.Column<int>(type: "INTEGER", nullable: true),
                    Sperrelemente = table.Column<int>(type: "INTEGER", nullable: true),
                    Version = table.Column<int>(type: "INTEGER", nullable: false),
                    GeaendertUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GeaendertVon = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tueren", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Tueren_Gebaeude_GebaeudeId",
                        column: x => x.GebaeudeId,
                        principalTable: "Gebaeude",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Raeume",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    GebaeudeId = table.Column<int>(type: "INTEGER", nullable: false),
                    GeschossId = table.Column<int>(type: "INTEGER", nullable: false),
                    BereichId = table.Column<int>(type: "INTEGER", nullable: true),
                    RaumtypId = table.Column<int>(type: "INTEGER", nullable: true),
                    Nummer = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    Bezeichnung = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Nutzungsart = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Flaechenart = table.Column<int>(type: "INTEGER", nullable: true),
                    Flaeche = table.Column<long>(type: "INTEGER", nullable: true),
                    HoeheMm = table.Column<int>(type: "INTEGER", nullable: true),
                    Arbeitsplaetze = table.Column<int>(type: "INTEGER", nullable: true),
                    Bemerkung = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Bodenaufbau = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Bodenfarbe = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    BodendickeMm = table.Column<int>(type: "INTEGER", nullable: true),
                    Rutschfestigkeit = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Deckenaufbau = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Deckenfarbe = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Deckenbelastung = table.Column<long>(type: "INTEGER", nullable: true),
                    TempWinter = table.Column<long>(type: "INTEGER", nullable: true),
                    TempSommer = table.Column<long>(type: "INTEGER", nullable: true),
                    Feuchte = table.Column<int>(type: "INTEGER", nullable: true),
                    AbgesenkterBetrieb = table.Column<bool>(type: "INTEGER", nullable: false),
                    Waermebedarf = table.Column<int>(type: "INTEGER", nullable: true),
                    Kuehllast = table.Column<int>(type: "INTEGER", nullable: true),
                    Kuehlung = table.Column<bool>(type: "INTEGER", nullable: false),
                    InnereLastenArt = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    InnereLasten = table.Column<int>(type: "INTEGER", nullable: true),
                    KlimaBemerkung = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Luftvorgabe = table.Column<int>(type: "INTEGER", nullable: false),
                    Luftwechsel = table.Column<long>(type: "INTEGER", nullable: true),
                    Zuluft = table.Column<long>(type: "INTEGER", nullable: true),
                    Abluft = table.Column<long>(type: "INTEGER", nullable: true),
                    Zulufttemperatur = table.Column<long>(type: "INTEGER", nullable: true),
                    Raumdruck = table.Column<int>(type: "INTEGER", nullable: true),
                    ZuluftAuslass = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    ZuluftAuslassAnzahl = table.Column<int>(type: "INTEGER", nullable: true),
                    ZuluftAuslassLaengeMm = table.Column<int>(type: "INTEGER", nullable: true),
                    ZuluftAuslassBreiteMm = table.Column<int>(type: "INTEGER", nullable: true),
                    ZuluftAuslassDurchmesserMm = table.Column<int>(type: "INTEGER", nullable: true),
                    ZuluftAuslassFarbe = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    AbluftAuslass = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    AbluftAuslassAnzahl = table.Column<int>(type: "INTEGER", nullable: true),
                    AbluftAuslassLaengeMm = table.Column<int>(type: "INTEGER", nullable: true),
                    AbluftAuslassBreiteMm = table.Column<int>(type: "INTEGER", nullable: true),
                    AbluftAuslassDurchmesserMm = table.Column<int>(type: "INTEGER", nullable: true),
                    AbluftAuslassFarbe = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Absaugung = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    AbsaugungVolumen = table.Column<long>(type: "INTEGER", nullable: true),
                    LueftungBemerkung = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Mindestschutzart = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Bewegungsmelder = table.Column<int>(type: "INTEGER", nullable: true),
                    Scharfschaltung = table.Column<bool>(type: "INTEGER", nullable: false),
                    Wlan = table.Column<bool>(type: "INTEGER", nullable: false),
                    ElektroBemerkung = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Brandschutz = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Schalldaemmung = table.Column<int>(type: "INTEGER", nullable: true),
                    Schallpegel = table.Column<int>(type: "INTEGER", nullable: true),
                    Nachhallzeit = table.Column<long>(type: "INTEGER", nullable: true),
                    UWertAussen = table.Column<long>(type: "INTEGER", nullable: true),
                    SchutzBemerkung = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Barrierefrei = table.Column<bool>(type: "INTEGER", nullable: false),
                    Rollstuhlgerecht = table.Column<bool>(type: "INTEGER", nullable: false),
                    BewegungsflaecheMm = table.Column<int>(type: "INTEGER", nullable: true),
                    BarriereBemerkung = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Reinigungsart = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Laborsicherheitsstufe = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Tierhaltung = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    HygieneBemerkung = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Version = table.Column<int>(type: "INTEGER", nullable: false),
                    GeaendertUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GeaendertVon = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Raeume", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Raeume_Bereiche_BereichId",
                        column: x => x.BereichId,
                        principalTable: "Bereiche",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Raeume_Gebaeude_GebaeudeId",
                        column: x => x.GebaeudeId,
                        principalTable: "Gebaeude",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Raeume_Geschosse_GeschossId",
                        column: x => x.GeschossId,
                        principalTable: "Geschosse",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Raeume_Raumtypen_RaumtypId",
                        column: x => x.RaumtypId,
                        principalTable: "Raumtypen",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "Anhaenge",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    RaumId = table.Column<int>(type: "INTEGER", nullable: false),
                    Dateiname = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Beschreibung = table.Column<string>(type: "TEXT", maxLength: 255, nullable: true),
                    Inhaltstyp = table.Column<string>(type: "TEXT", nullable: false),
                    Groesse = table.Column<long>(type: "INTEGER", nullable: false),
                    Version = table.Column<int>(type: "INTEGER", nullable: false),
                    GeaendertUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GeaendertVon = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Anhaenge", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Anhaenge_Raeume_RaumId",
                        column: x => x.RaumId,
                        principalTable: "Raeume",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Ausstattungen",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    RaumId = table.Column<int>(type: "INTEGER", nullable: false),
                    Bezeichnung = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Anzahl = table.Column<int>(type: "INTEGER", nullable: false),
                    Hersteller = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Typ = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Inventarnummer = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Seriennummer = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    InBetriebAb = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    Stilllegung = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    Leistung = table.Column<int>(type: "INTEGER", nullable: true),
                    WartungsintervallTage = table.Column<int>(type: "INTEGER", nullable: true),
                    Bemerkung = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Version = table.Column<int>(type: "INTEGER", nullable: false),
                    GeaendertUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GeaendertVon = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ausstattungen", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Ausstattungen_Raeume_RaumId",
                        column: x => x.RaumId,
                        principalTable: "Raeume",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Brandmelder",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    RaumId = table.Column<int>(type: "INTEGER", nullable: false),
                    Art = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Anzahl = table.Column<int>(type: "INTEGER", nullable: false),
                    Bemerkung = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Version = table.Column<int>(type: "INTEGER", nullable: false),
                    GeaendertUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GeaendertVon = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Brandmelder", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Brandmelder_Raeume_RaumId",
                        column: x => x.RaumId,
                        principalTable: "Raeume",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Datenanschluss",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    RaumId = table.Column<int>(type: "INTEGER", nullable: false),
                    Art = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Anzahl = table.Column<int>(type: "INTEGER", nullable: false),
                    Montage = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Netz = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Bemerkung = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Version = table.Column<int>(type: "INTEGER", nullable: false),
                    GeaendertUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GeaendertVon = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Datenanschluss", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Datenanschluss_Raeume_RaumId",
                        column: x => x.RaumId,
                        principalTable: "Raeume",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Elektroanschluss",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    RaumId = table.Column<int>(type: "INTEGER", nullable: false),
                    Art = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Anzahl = table.Column<int>(type: "INTEGER", nullable: false),
                    Montage = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Schutzart = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Spannung = table.Column<int>(type: "INTEGER", nullable: true),
                    Stromversorgung = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Bemerkung = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Version = table.Column<int>(type: "INTEGER", nullable: false),
                    GeaendertUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GeaendertVon = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Elektroanschluss", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Elektroanschluss_Raeume_RaumId",
                        column: x => x.RaumId,
                        principalTable: "Raeume",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Entnahmestelle",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    RaumId = table.Column<int>(type: "INTEGER", nullable: false),
                    Art = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Anzahl = table.Column<int>(type: "INTEGER", nullable: false),
                    Warmwasser = table.Column<bool>(type: "INTEGER", nullable: false),
                    SpuelintervallTage = table.Column<int>(type: "INTEGER", nullable: true),
                    LetzteSpuelung = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    Bemerkung = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Version = table.Column<int>(type: "INTEGER", nullable: false),
                    GeaendertUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GeaendertVon = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Entnahmestelle", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Entnahmestelle_Raeume_RaumId",
                        column: x => x.RaumId,
                        principalTable: "Raeume",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Entwaesserung",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    RaumId = table.Column<int>(type: "INTEGER", nullable: false),
                    Art = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Anzahl = table.Column<int>(type: "INTEGER", nullable: false),
                    Nennweite = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    LaengeMm = table.Column<int>(type: "INTEGER", nullable: true),
                    BreiteMm = table.Column<int>(type: "INTEGER", nullable: true),
                    DurchmesserMm = table.Column<int>(type: "INTEGER", nullable: true),
                    Hersteller = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Material = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Bemerkung = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Version = table.Column<int>(type: "INTEGER", nullable: false),
                    GeaendertUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GeaendertVon = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Entwaesserung", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Entwaesserung_Raeume_RaumId",
                        column: x => x.RaumId,
                        principalTable: "Raeume",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Leuchte",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    RaumId = table.Column<int>(type: "INTEGER", nullable: false),
                    Art = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Anzahl = table.Column<int>(type: "INTEGER", nullable: false),
                    Beleuchtungsstaerke = table.Column<int>(type: "INTEGER", nullable: true),
                    Montage = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Leuchtmittel = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    LeuchtmittelAnzahl = table.Column<int>(type: "INTEGER", nullable: true),
                    LeistungJeLeuchtmittel = table.Column<int>(type: "INTEGER", nullable: true),
                    Schutzart = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Bemerkung = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Version = table.Column<int>(type: "INTEGER", nullable: false),
                    GeaendertUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GeaendertVon = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Leuchte", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Leuchte_Raeume_RaumId",
                        column: x => x.RaumId,
                        principalTable: "Raeume",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Waende",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    RaumId = table.Column<int>(type: "INTEGER", nullable: false),
                    Nummer = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    LaengeMm = table.Column<int>(type: "INTEGER", nullable: true),
                    HoeheMm = table.Column<int>(type: "INTEGER", nullable: true),
                    DickeMm = table.Column<int>(type: "INTEGER", nullable: true),
                    Aufbau = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Farbe = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Bemerkung = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Version = table.Column<int>(type: "INTEGER", nullable: false),
                    GeaendertUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GeaendertVon = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Waende", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Waende_Raeume_RaumId",
                        column: x => x.RaumId,
                        principalTable: "Raeume",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AnhangInhalt",
                columns: table => new
                {
                    AnhangId = table.Column<int>(type: "INTEGER", nullable: false),
                    Daten = table.Column<byte[]>(type: "BLOB", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AnhangInhalt", x => x.AnhangId);
                    table.ForeignKey(
                        name: "FK_AnhangInhalt_Anhaenge_AnhangId",
                        column: x => x.AnhangId,
                        principalTable: "Anhaenge",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Wartung",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    AusstattungId = table.Column<int>(type: "INTEGER", nullable: false),
                    Datum = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Beschreibung = table.Column<string>(type: "TEXT", maxLength: 255, nullable: false),
                    Firma = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Verantwortlich = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Kosten = table.Column<long>(type: "INTEGER", nullable: true),
                    Version = table.Column<int>(type: "INTEGER", nullable: false),
                    GeaendertUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GeaendertVon = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Wartung", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Wartung_Ausstattungen_AusstattungId",
                        column: x => x.AusstattungId,
                        principalTable: "Ausstattungen",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Fenster",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    WandId = table.Column<int>(type: "INTEGER", nullable: false),
                    Nummer = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    BreiteMm = table.Column<int>(type: "INTEGER", nullable: true),
                    HoeheMm = table.Column<int>(type: "INTEGER", nullable: true),
                    BruestungMm = table.Column<int>(type: "INTEGER", nullable: true),
                    Fensterart = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Oeffnungsart = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Oberlicht = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Glastyp = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    GlasdickeMm = table.Column<long>(type: "INTEGER", nullable: true),
                    UWert = table.Column<long>(type: "INTEGER", nullable: true),
                    GWert = table.Column<long>(type: "INTEGER", nullable: true),
                    Rahmenmaterial = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Rahmengruppe = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Waermegedaemmt = table.Column<bool>(type: "INTEGER", nullable: false),
                    ProfiltiefeMm = table.Column<int>(type: "INTEGER", nullable: true),
                    ProfilansichtMm = table.Column<int>(type: "INTEGER", nullable: true),
                    Beschlag = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    BankInnenMaterial = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    BankInnenLaengeMm = table.Column<int>(type: "INTEGER", nullable: true),
                    BankInnenTiefeMm = table.Column<int>(type: "INTEGER", nullable: true),
                    BankInnenDickeMm = table.Column<int>(type: "INTEGER", nullable: true),
                    BankAussenMaterial = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    BankAussenLaengeMm = table.Column<int>(type: "INTEGER", nullable: true),
                    BankAussenTiefeMm = table.Column<int>(type: "INTEGER", nullable: true),
                    BankAussenDickeMm = table.Column<int>(type: "INTEGER", nullable: true),
                    Brandschutz = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Einbruchschutz = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Magnetkontakte = table.Column<int>(type: "INTEGER", nullable: true),
                    Riegelkontakte = table.Column<int>(type: "INTEGER", nullable: true),
                    Glasbruchmelder = table.Column<int>(type: "INTEGER", nullable: true),
                    Bemerkung = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Version = table.Column<int>(type: "INTEGER", nullable: false),
                    GeaendertUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GeaendertVon = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Fenster", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Fenster_Waende_WandId",
                        column: x => x.WandId,
                        principalTable: "Waende",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Heizkoerper",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    WandId = table.Column<int>(type: "INTEGER", nullable: false),
                    Hersteller = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Modell = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    LaengeMm = table.Column<int>(type: "INTEGER", nullable: true),
                    HoeheMm = table.Column<int>(type: "INTEGER", nullable: true),
                    TiefeMm = table.Column<int>(type: "INTEGER", nullable: true),
                    Leistung = table.Column<int>(type: "INTEGER", nullable: true),
                    Farbe = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    VoreinstellungThermostat = table.Column<long>(type: "INTEGER", nullable: true),
                    VoreinstellungRuecklauf = table.Column<long>(type: "INTEGER", nullable: true),
                    Thermostatkopf = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Verschraubung = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Ventilunterteil = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Bemerkung = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Version = table.Column<int>(type: "INTEGER", nullable: false),
                    GeaendertUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GeaendertVon = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Heizkoerper", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Heizkoerper_Waende_WandId",
                        column: x => x.WandId,
                        principalTable: "Waende",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Medienanschluss",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    WandId = table.Column<int>(type: "INTEGER", nullable: false),
                    Art = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Anzahl = table.Column<int>(type: "INTEGER", nullable: false),
                    Nennweite = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    Bemerkung = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Version = table.Column<int>(type: "INTEGER", nullable: false),
                    GeaendertUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GeaendertVon = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Medienanschluss", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Medienanschluss_Waende_WandId",
                        column: x => x.WandId,
                        principalTable: "Waende",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Sanitaerobjekt",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    WandId = table.Column<int>(type: "INTEGER", nullable: false),
                    Art = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Anzahl = table.Column<int>(type: "INTEGER", nullable: false),
                    Hersteller = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Material = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Farbe = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Bemerkung = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Version = table.Column<int>(type: "INTEGER", nullable: false),
                    GeaendertUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GeaendertVon = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sanitaerobjekt", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Sanitaerobjekt_Waende_WandId",
                        column: x => x.WandId,
                        principalTable: "Waende",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Tuerseiten",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    TuerId = table.Column<int>(type: "INTEGER", nullable: false),
                    WandId = table.Column<int>(type: "INTEGER", nullable: false),
                    Zugangskontrolle = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Bandseite = table.Column<bool>(type: "INTEGER", nullable: false),
                    Tueroeffner = table.Column<bool>(type: "INTEGER", nullable: false),
                    Scharfschaltung = table.Column<bool>(type: "INTEGER", nullable: false),
                    Nutzungsrelevant = table.Column<bool>(type: "INTEGER", nullable: false),
                    Bemerkung = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Version = table.Column<int>(type: "INTEGER", nullable: false),
                    GeaendertUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GeaendertVon = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tuerseiten", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Tuerseiten_Tueren_TuerId",
                        column: x => x.TuerId,
                        principalTable: "Tueren",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Tuerseiten_Waende_WandId",
                        column: x => x.WandId,
                        principalTable: "Waende",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Anhaenge_RaumId",
                table: "Anhaenge",
                column: "RaumId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Ausstattungen_RaumId",
                table: "Ausstattungen",
                column: "RaumId");

            migrationBuilder.CreateIndex(
                name: "IX_Bereiche_GebaeudeId_Kurz",
                table: "Bereiche",
                columns: new[] { "GebaeudeId", "Kurz" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Berichtsvorlagen_ProjektId",
                table: "Berichtsvorlagen",
                column: "ProjektId");

            migrationBuilder.CreateIndex(
                name: "IX_Brandmelder_RaumId",
                table: "Brandmelder",
                column: "RaumId");

            migrationBuilder.CreateIndex(
                name: "IX_Datenanschluss_RaumId",
                table: "Datenanschluss",
                column: "RaumId");

            migrationBuilder.CreateIndex(
                name: "IX_Elektroanschluss_RaumId",
                table: "Elektroanschluss",
                column: "RaumId");

            migrationBuilder.CreateIndex(
                name: "IX_Entnahmestelle_RaumId",
                table: "Entnahmestelle",
                column: "RaumId");

            migrationBuilder.CreateIndex(
                name: "IX_Entwaesserung_RaumId",
                table: "Entwaesserung",
                column: "RaumId");

            migrationBuilder.CreateIndex(
                name: "IX_Fenster_WandId_Nummer",
                table: "Fenster",
                columns: new[] { "WandId", "Nummer" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Gebaeude_ProjektId_Kurz",
                table: "Gebaeude",
                columns: new[] { "ProjektId", "Kurz" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Geschosse_GebaeudeId_Kurz",
                table: "Geschosse",
                columns: new[] { "GebaeudeId", "Kurz" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Heizkoerper_WandId",
                table: "Heizkoerper",
                column: "WandId");

            migrationBuilder.CreateIndex(
                name: "IX_Katalog_Art_Schluessel",
                table: "Katalog",
                columns: new[] { "Art", "Schluessel" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Leuchte_RaumId",
                table: "Leuchte",
                column: "RaumId");

            migrationBuilder.CreateIndex(
                name: "IX_Medienanschluss_WandId",
                table: "Medienanschluss",
                column: "WandId");

            migrationBuilder.CreateIndex(
                name: "IX_Projektrollen_BenutzerId_ProjektId",
                table: "Projektrollen",
                columns: new[] { "BenutzerId", "ProjektId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Projektrollen_ProjektId",
                table: "Projektrollen",
                column: "ProjektId");

            migrationBuilder.CreateIndex(
                name: "IX_Protokoll_ProjektId_ZeitUtc",
                table: "Protokoll",
                columns: new[] { "ProjektId", "ZeitUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Protokoll_RaumId",
                table: "Protokoll",
                column: "RaumId");

            migrationBuilder.CreateIndex(
                name: "IX_Raeume_BereichId",
                table: "Raeume",
                column: "BereichId");

            migrationBuilder.CreateIndex(
                name: "IX_Raeume_GebaeudeId_Nummer",
                table: "Raeume",
                columns: new[] { "GebaeudeId", "Nummer" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Raeume_GeschossId",
                table: "Raeume",
                column: "GeschossId");

            migrationBuilder.CreateIndex(
                name: "IX_Raeume_RaumtypId",
                table: "Raeume",
                column: "RaumtypId");

            migrationBuilder.CreateIndex(
                name: "IX_Raumtypen_ProjektId_Name",
                table: "Raumtypen",
                columns: new[] { "ProjektId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Sanitaerobjekt_WandId",
                table: "Sanitaerobjekt",
                column: "WandId");

            migrationBuilder.CreateIndex(
                name: "IX_Tueren_GebaeudeId_Nummer",
                table: "Tueren",
                columns: new[] { "GebaeudeId", "Nummer" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tuerseiten_TuerId_WandId",
                table: "Tuerseiten",
                columns: new[] { "TuerId", "WandId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tuerseiten_WandId",
                table: "Tuerseiten",
                column: "WandId");

            migrationBuilder.CreateIndex(
                name: "IX_VdiHeizkoerper_Firma",
                table: "VdiHeizkoerper",
                column: "Firma");

            migrationBuilder.CreateIndex(
                name: "IX_Waende_RaumId_Nummer",
                table: "Waende",
                columns: new[] { "RaumId", "Nummer" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Wartung_AusstattungId",
                table: "Wartung",
                column: "AusstattungId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AnhangInhalt");

            migrationBuilder.DropTable(
                name: "AspNetRoleClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens");

            migrationBuilder.DropTable(
                name: "Berichtsvorlagen");

            migrationBuilder.DropTable(
                name: "Brandmelder");

            migrationBuilder.DropTable(
                name: "Datenanschluss");

            migrationBuilder.DropTable(
                name: "Elektroanschluss");

            migrationBuilder.DropTable(
                name: "Entnahmestelle");

            migrationBuilder.DropTable(
                name: "Entwaesserung");

            migrationBuilder.DropTable(
                name: "Fenster");

            migrationBuilder.DropTable(
                name: "Heizkoerper");

            migrationBuilder.DropTable(
                name: "Katalog");

            migrationBuilder.DropTable(
                name: "Leuchte");

            migrationBuilder.DropTable(
                name: "Medienanschluss");

            migrationBuilder.DropTable(
                name: "Projektrollen");

            migrationBuilder.DropTable(
                name: "Protokoll");

            migrationBuilder.DropTable(
                name: "Sanitaerobjekt");

            migrationBuilder.DropTable(
                name: "Tuerseiten");

            migrationBuilder.DropTable(
                name: "VdiHeizkoerper");

            migrationBuilder.DropTable(
                name: "Wartung");

            migrationBuilder.DropTable(
                name: "Anhaenge");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "Tueren");

            migrationBuilder.DropTable(
                name: "Waende");

            migrationBuilder.DropTable(
                name: "Ausstattungen");

            migrationBuilder.DropTable(
                name: "Raeume");

            migrationBuilder.DropTable(
                name: "Bereiche");

            migrationBuilder.DropTable(
                name: "Geschosse");

            migrationBuilder.DropTable(
                name: "Raumtypen");

            migrationBuilder.DropTable(
                name: "Gebaeude");

            migrationBuilder.DropTable(
                name: "Projekte");
        }
    }
}
