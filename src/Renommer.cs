// Renomme une copie de Kerosene 0.15.5-alpha (licence MIT) en Cat Menu, sans deplacer un seul octet.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

public static class Renommer
{
    static readonly Encoding Latin = Encoding.GetEncoding(28591);
    static readonly Encoding Utf8 = new UTF8Encoding(false);
    public static List<string> Journal = new List<string>();

    // Textes qui servent au programme ou au journal, pas au menu : ils restent.
    static readonly Regex Garder = new Regex(
        @"^\[Kerosene\]|SingleInstance|KEROSENE-VERSION|KEROSENE_|^kerosene$|^kerosene_|^kerosene/|^kerosene-" +
        @"|^kerosene\.(?!gg)|^\.kerosene|^git\.kerosene\.gg$|_kerosene$|^https://|^Kerosene/%s|^Kerosene/themes/$" +
        @"|^Kerosene settings$|^addons?[ :]|^instance:|^workshop: workshop_url|Kerosene Tuesday|^kero[ _]");

    // Le meme texte sans le nom. Jamais plus long que l'original.
    public static string Texte(string t, string site)
    {
        if (t == "kerosene.gg") return "cat menu   ";
        t = t.Replace("install Kerosene 0.11.0's ViceHook.dll (update.bat)", "install a newer ViceHook.dll")
             .Replace("run install.bat from the newest Kerosene zip", "install the newest ViceHook.dll")
             .Replace("requires_kerosene when the theme needs this Kerosene", "the version when the theme needs this one")
             .Replace("a kerosene.gg one", "an official one")
             .Replace("the Kerosene team", "the Workshop team")
             .Replace("git.kerosene.gg", site == null ? "the update site" : site)
             .Replace("kerosene.gg/workshop", site == null ? "the Workshop website" : site)
             .Replace("kerosene.gg/download", site == null ? "the download website" : site)
             .Replace("kerosene.gg", site == null ? "the website" : site)
             .Replace("Kerosene.asi", "CatMenu.asi")
             .Replace("KERO Radio", "Cat Radio");
        return t.Replace("Kerosene", "Cat Menu");
    }

    static string Cle(string s)
    {
        ulong h = 14695981039346656037UL;
        foreach (byte c in Latin.GetBytes(s)) { h ^= c; h = unchecked(h * 1099511628211UL); }
        return "text." + h.ToString("X16");
    }

    static void Octets(byte[] b, int at, string avant, string apres)
    {
        if (Latin.GetString(b, at, avant.Length) != avant || avant.Length != apres.Length)
            throw new Exception("texte inattendu a " + at.ToString("X"));
        Latin.GetBytes(apres).CopyTo(b, at);
    }

    static byte[] Hex(string h)
    {
        string[] p = h.Trim().Split(' ');
        byte[] r = new byte[p.Length];
        for (int i = 0; i < p.Length; i++) r[i] = Convert.ToByte(p[i], 16);
        return r;
    }
    // Remplace des instructions, seulement si l'original est bien celui qu'on attend. ?? = n'importe quoi.
    static void Code(byte[] b, int at, string avant, byte[] apres)
    {
        string[] p = avant.Trim().Split(' ');
        if (p.Length != apres.Length) throw new Exception("longueur a " + at.ToString("X") + " : " + p.Length + " / " + apres.Length);
        for (int i = 0; i < p.Length; i++)
            if (p[i] != "??" && b[at + i] != Convert.ToByte(p[i], 16)) throw new Exception("code inattendu a " + (at + i).ToString("X"));
        apres.CopyTo(b, at);
    }
    // Adresse relative : du code (.text : fichier 400 = 1000) vers un texte (.rdata : fichier 584E00 = 586000)
    static string Rel(int finInstruction, int texte)
    {
        int d = (texte - 0x584E00 + 0x586000) - (finInstruction - 0x400 + 0x1000);
        return BitConverter.ToString(BitConverter.GetBytes(d)).Replace('-', ' ');
    }

    // ---- "Made by Zyeq", en bas du menu principal : deux lignes qui ouvrent une page dans le navigateur ----
    const string LienMods = "https://gta6-mods.fr/profil/Zyeq/", LienDiscord = "https://discord.gg/aKVEtGgCYY";
    static readonly string[][] MadeByTextes = {   // anglais, francais
        new[] { "Made by Zyeq", "Made by Zyeq" },
        new[] { "GTA6 Mods and Discord: come and leave a comment!", "GTA6 Mods et Discord : viens laisser un commentaire !" },
        new[] { "GTA6 Mods", "GTA6 Mods" },
        new[] { "Press Cross, A or Enter to open gta6-mods.fr/profil/Zyeq in your browser.", "Appuie sur Croix, A ou Entr\u00E9e pour ouvrir gta6-mods.fr/profil/Zyeq dans ton navigateur." },
        new[] { "Discord", "Discord" },
        new[] { "Press Cross, A or Enter to open discord.gg/aKVEtGgCYY in your browser.", "Appuie sur Croix, A ou Entr\u00E9e pour ouvrir discord.gg/aKVEtGgCYY dans ton navigateur." },
        new[] { "The page is opening in your browser", "La page s'ouvre dans ton navigateur" },
        new[] { "Couldn't open the page. In your browser: gta6-mods.fr/profil/Zyeq or discord.gg/aKVEtGgCYY", "La page ne s'ouvre pas. Dans ton navigateur : gta6-mods.fr/profil/Zyeq ou discord.gg/aKVEtGgCYY" },
    };
    // Petit assembleur : du code en hexadecimal, plus les adresses relatives.
    class Asm
    {
        public int At; public List<byte> O = new List<byte>();
        public Asm(int at) { At = at; }
        int Fin(int n) { return At + O.Count + n; }
        public Asm X(string h) { O.AddRange(Hex(h)); return this; }
        public Asm Lea(string op, int texte) { X(op); return X(Rel(Fin(4), texte)); }            // vers .rdata
        public Asm Code(string op, int vers) { X(op); return X(Saut(Fin(4), vers)); }            // vers .text ou .data
        public Asm Slot(string op, int d) { X(op); O.AddRange(BitConverter.GetBytes(d)); return this; }   // [rbp+d]
        public void Pose(byte[] b, string avant, int place)
        {
            string[] p = avant.Split(' ');
            for (int i = 0; i < p.Length; i++) if (b[At + i] != Convert.ToByte(p[i], 16)) throw new Exception("code inattendu a " + (At + i).ToString("X"));
            if (O.Count > place) throw new Exception("pas la place a " + At.ToString("X"));
            while (O.Count < p.Length) O.Add(0x90);
            O.CopyTo(b, At);
        }
    }
    static void MadeBy(byte[] b)
    {
        // Les textes prennent la place de ceux de l'ancienne page About, qui n'existe plus.
        int t = 0x629530; const int finTextes = 0x6298D0;
        Array.Clear(b, t, finTextes - t);
        Func<string, bool, int> texte = (s, large) => {
            byte[] o = large ? Encoding.Unicode.GetBytes(s + "\0") : Encoding.ASCII.GetBytes(s + "\0");
            if (t + o.Length > finTextes) throw new Exception("trop de texte");
            int ou = t; o.CopyTo(b, t); t = (t + o.Length + 7) & ~7; return ou;
        };
        int[] x = new int[MadeByTextes.Length];
        for (int i = 0; i < x.Length; i++) x[i] = texte(MadeByTextes[i][0], false);
        const int Chaine = 0x11250, Action = 0x2ECF80, Lien = 0x30E800, Toast = 0x354850, Notify = 0x352BA0;
        const int Table = 0x5AE3B8;         // std::function sur une fonction simple : slot 2 = jmp [rcx+8]
        const int Numero = 0x9E7300;        // le numero de la page, dans la fin libre de .data

        // 1. La page (cree au demarrage sous le nom About) : son titre, son numero, ses deux lignes
        new Asm(0x2520A3).Lea("48 8D 0D", x[0]).Pose(b, "48 8D 0D EA 10 37 00", 7);
        Asm a = new Asm(0x2544AB).Code("44 89 2D", Numero);
        int[,] l = { { 2, 3, 0x2B03F0, 0x90, 0x250, 0x190 }, { 4, 5, 0x2B06B0, 0x40, 0x270, 0x1D0 } };   // nom, aide, fonction, places
        for (int i = 0; i < 2; i++)
        {
            int A = l[i, 3], B = l[i, 4], C = l[i, 5];
            a.Slot("48 8D 8D", A).Lea("48 8D 15", x[l[i, 0]]).Code("E8", Chaine);
            a.Slot("48 8D 8D", B).Lea("48 8D 15", x[l[i, 1]]).Code("E8", Chaine);
            a.Lea("48 8D 05", Table).Slot("48 89 85", C).Code("48 8D 05", l[i, 2]).Slot("48 89 85", C + 8);
            a.Slot("48 8D 85", C).Slot("48 89 85", C + 0x38);
            a.X("48 8B CB").Slot("48 8D 95", A).Slot("4C 8D 85", B).Slot("4C 8D 8D", C).Code("E8", Action).X("48 8B D8");
        }
        a.Code("E9", 0x254EB8).Pose(b, "48 8D 85 90 01 00 00", 0x254EB8 - 0x2544AB);

        // 2. La ligne du menu principal, apres Settings (le code va dans la place des pages retirees)
        new Asm(0x1A7C4B).Code("E9", 0x1A7240).Pose(b, "48 8B 9C 24 70 07 00 00", 8);
        new Asm(0x1A7240).X("48 8D 4D F0").Lea("48 8D 15", x[0]).Code("E8", Chaine)
            .X("48 8D 4C 24 30").Lea("48 8D 15", x[1]).Code("E8", Chaine)
            .Slot("48 8D 85", 0x2B0).Slot("4C 89 BD", 0x2E8).X("48 89 44 24 20 4C 8D 4C 24 30").Code("44 8B 05", Numero)
            .X("48 8D 55 F0 49 8B CE").Code("E8", Lien).X("48 8B 9C 24 70 07 00 00").Code("E9", 0x1A7C53)
            .Pose(b, "00 00 48 89 85 80 06 00 00", 0x1A7A55 - 0x1A7240);

        // 3. GTA6 Mods : l'ancienne fonction "ouvrir le dossier des exports" ouvre le lien, rien d'autre
        new Asm(0x2B0412).Code("E9", 0x2B053A).Pose(b, "48 8D 4D 2F E8", 5);
        new Asm(0x2B0561).Lea("4C 8D 05", texte(LienMods, true)).Pose(b, "4C 8D 45 EF 48 83 7D 07 07 4C 0F 47 45 EF", 14);
        new Asm(0x2B0590).Lea("48 8D 0D", x[7]).Code("E8", Notify).Code("E9", 0x2B0630).Pose(b, "48 8D 55 EF", 0x2B05F4 - 0x2B0590);
        new Asm(0x2B05F4).Lea("48 8D 0D", x[6]).Code("E8", Toast).Code("E9", 0x2B0630).Pose(b, "48 8B 55 07", 0x2B0630 - 0x2B05F4);
        // 4. Discord : l'ancienne fonction "ouvrir le dossier du theme"
        new Asm(0x2B06CC).X("EB 0B").Pose(b, "80 3D 0D 4A 5F 00 00 0F 84 88 01 00 00", 13);
        new Asm(0x2B0705).X("EB 10").Pose(b, "48 8D 15 FC 49 5F 00 48 8D 4C 24 30 E8", 18);
        new Asm(0x2B0720).Lea("4C 8D 05", texte(LienDiscord, true)).Pose(b, "4C 8D 44 24 30 48 83 7C 24 48 07 4C 0F 47 44 24 30", 17);
        new Asm(0x2B0752).Lea("48 8D 0D", x[6]).Code("E8", Toast).Code("E9", 0x2B0861).Pose(b, "48 8D 0D F7 05 38 00", 0x2B07A9 - 0x2B0752);
        new Asm(0x2B07A9).Lea("48 8D 0D", x[7]).Code("E8", Notify).Code("E9", 0x2B0861).Pose(b, "48 8D 54 24 30", 0x2B0861 - 0x2B07A9);
    }

    // ---- Les lignes en trop : "page/ligne", avec les noms anglais du programme ----
    public static readonly string[] EnTrop = {
        "player/Clean Up", "player_abilities/Armour", "player_abilities/Refill Focus", "player_movement/Freeze Player",
        "wanted/Wanted Level", "heat/Clothing Icon", "heat/Appearance Icon", "heat/Vehicle Icon",
        "weapons/Drop Current Weapon", "weapons/Current Weapon", "ammo/Remove All Ammo",
        "vehicle_options/Mod Shop Anywhere", "vehicle_options/Make It My Personal Vehicle",
        "vehicle_performance/Stop", "vehicle_performance/Surface Grip",
        "teleport/Current Position", "teleport/Go to Coordinates...", "teleport/Waypoint Hotkey", "teleport/Undo Teleport Hotkey",
        "time_weather/Slow Motion Preset", "time_weather/Minute", "time_weather/Morning 07:00", "time_weather/Noon 12:00",
        "time_weather/Sunset 19:00", "time_weather/Midnight 00:00", "time_weather/Match PC Clock", "time_weather/Faster Clock",
        "time_weather/Random Weather", "time_weather/New Weather Every", "restricted_areas/Status",
        "menu_settings/HUD Widgets", "menu_appearance/Accent Color", "menu_appearance/Theme Animations", "menu_appearance/ScooterBros Preview", "menu_appearance/NEW Tags", "menu_appearance/Mark All as Seen",
        "menu_appearance/Text Vertical Nudge", "menu_appearance/Menu Sounds", "menu_appearance/Menu Sounds Volume",
        "menu_advanced/Check for Updates", "menu_advanced/Latest Release", "menu_advanced/Diagnostics", "menu_advanced/Reload Data Files",
    };
    static uint Empreinte(string s)   // FNV-1a sur "page/ligne/"
    {
        uint h = 0x811C9DC5;
        foreach (byte c in Encoding.ASCII.GetBytes(s + "/")) h = unchecked((h ^ c) * 0x01000193);
        return h;
    }
    // Assembleur avec etiquettes, pour les boucles
    class Boucles : Asm
    {
        Dictionary<string, int> noms = new Dictionary<string, int>(); List<object[]> sauts = new List<object[]>();
        public Boucles(int at) : base(at) { }
        public void Ici(string n) { noms[n] = O.Count; }
        public void Si(string op, string n) { X(op); sauts.Add(new object[] { O.Count, n }); O.AddRange(new byte[4]); }   // sauts sur 32 bits
        public void Finir() { foreach (object[] s in sauts) { int p = (int)s[0]; byte[] d = BitConverter.GetBytes(noms[(string)s[1]] - (p + 4)); for (int i = 0; i < 4; i++) O[p + i] = d[i]; } }
    }
    static void Trier(byte[] b)
    {
        // Tous les noms doivent exister dans le programme : une faute de frappe ne retirerait rien, sans le dire.
        string s = Latin.GetString(b, 0x584E00, 0x89AB00 - 0x584E00), code = Latin.GetString(b);   // un nom de 8 lettres est ecrit dans le code
        foreach (string e in EnTrop) foreach (string n in e.Split('/'))
            if ((n.Length == 8 ? code.IndexOf(n, StringComparison.Ordinal) : s.IndexOf(n + "\0", StringComparison.Ordinal)) < 0) throw new Exception("nom inconnu : " + n);
        int table = 0x89AB40;                                         // la fin libre de .rdata
        if (table + EnTrop.Length * 4 > 0x89AC00) throw new Exception("trop de lignes");
        for (int i = table; i < 0x89AC00; i++) if (b[i] != 0) throw new Exception("la place n'est pas libre");
        for (int i = 0; i < EnTrop.Length; i++) BitConverter.GetBytes(Empreinte(EnTrop[i])).CopyTo(b, table + 4 * i);

        // Deux pages refaites a chaque ouverture : sans Save Camera Location (il faut le freecam) ni Weapons Found
        Attendu(b, 0xA6988, "BB 16 00 00 00"); Attendu(b, 0x484F99, "48 8B 8D F0 00 00 00");
        Code(b, 0xA6877, "48 8D 45 00 48", Hex("E9 " + Saut(0xA687C, 0xA6988)));
        Code(b, 0x484EC3, "0F 57 C0 0F 11", Hex("E9 " + Saut(0x484EC8, 0x484F99)));
        // L'appel qui cree les pages au demarrage passe maintenant par notre fonction, logee dans une fonction du Theme Studio
        // (plus utilisee) dont on garde le debut et la fin.
        const int CreerPages = 0x1A7E80, Page = 0x30B520, Nombre = 0x9BA400, Ici = 0x2B1EA0;
        new Asm(0x1A8FB6).Code("E8", Ici).Pose(b, "E8 C5 EE FF FF", 5);
        // Une page : nom +20h (ou titre +0), lignes de +48h a +50h. Une ligne : 288h octets, son nom a +1C8h.
        Boucles a = new Boucles(0x2B1ED5);
        a.Code("E8", CreerPages); a.X("45 33 E4");                                    // r12 = 0
        a.Ici("page"); a.Code("4C 3B 25", Nombre); a.Si("0F 83", "fin");
        a.X("44 89 E1"); a.Code("E8", Page); a.X("48 89 C6 48 8B 7E 48 4C 8B 6E 50 48 89 FB");   // rsi page, rdi lue, r13 fin, rbx ecrite
        a.Ici("ligne"); a.X("4C 39 EF"); a.Si("0F 84", "finpage");
        a.X("B8 C5 9D 1C 81 48 8D 4E 20 48 83 79 10 00"); a.Si("0F 85", "nom"); a.X("48 89 F1"); a.Ici("nom");
        a.X("41 B8 02 00 00 00");
        a.Ici("texte"); a.X("48 8B 51 10 48 83 79 18 0F"); a.Si("0F 86", "court"); a.X("48 8B 09"); a.Ici("court");
        a.X("48 85 D2"); a.Si("0F 84", "fintexte");
        a.Ici("lettre"); a.X("44 0F B6 09 44 31 C8 69 C0 93 01 00 01 48 FF C1 48 FF CA"); a.Si("0F 85", "lettre");
        a.Ici("fintexte"); a.X("83 F0 2F 69 C0 93 01 00 01 48 8D 8F C8 01 00 00 41 FF C8"); a.Si("0F 85", "texte");
        a.Lea("48 8D 15", table); a.X("B9 " + BitConverter.ToString(BitConverter.GetBytes(EnTrop.Length)).Replace('-', ' '));
        a.Ici("table"); a.X("39 02"); a.Si("0F 84", "suivante"); a.X("48 83 C2 04 FF C9"); a.Si("0F 85", "table");
        a.X("48 39 FB"); a.Si("0F 84", "gardee"); a.X("31 C9");                      // rien a deplacer tant qu'on n'a rien retire
        // On deplace la ligne. Une fonction rangee dans la ligne pointe sur la ligne elle-meme : on corrige ces adresses.
        a.Ici("mot"); a.X("48 8B 04 0F 48 89 C2 48 29 FA 48 81 FA 88 02 00 00"); a.Si("0F 83", "tel"); a.X("48 8D 04 13"); a.Ici("tel");
        a.X("48 89 04 0B 48 83 C1 08 48 81 F9 88 02 00 00"); a.Si("0F 82", "mot");
        a.Ici("gardee"); a.X("48 81 C3 88 02 00 00");
        a.Ici("suivante"); a.X("48 81 C7 88 02 00 00"); a.Si("E9", "ligne");
        a.Ici("finpage"); a.X("48 89 5E 50 49 FF C4"); a.Si("E9", "page");
        a.Ici("fin"); a.Code("E9", 0x2B25F4); a.Finir();
        a.Pose(b, "48 8B D9 45 33 FF 44 38 3D", 0x2B25F4 - 0x2B1ED5);
    }

    // ---- La langue change tout de suite, sans redemarrer ----
    // Le menu ne traduit les noms des lignes qu'a leur creation. Quand la langue change : on note les lignes dont le nom est
    // la traduction de leur nom anglais, on charge la nouvelle langue, puis on les traduit de nouveau. Le reste (titres,
    // valeurs, aides des touches) est deja traduit a chaque affichage.
    static void Langue(byte[] b)
    {
        const int Enregistrer = 0x259C30, Charger = 0x16BBB0, Code_ = 0x8A5640, Tr = 0x16C800, Deplacer = 0x13A60, Detruire = 0x19080;
        const int Page = 0x30B520, Nombre = 0x9BA400, Theme = 0x8A562C, Ici = 0x2A4A80, Fin = 0x2A660F;
        int i = new List<string[]>(Refaits).FindIndex(r => r[1] == "Language: %s");
        Octets(b, 0x627120, Refaits[i][0], Refaits[i][1].PadRight(Refaits[i][0].Length, '\0'));
        int motTheme = 0x584E00 + Latin.GetString(b, 0x584E00, 0x89AB00 - 0x584E00).IndexOf("\0Theme\0", StringComparison.Ordinal) + 1;
        if (Latin.GetString(b, motTheme, 6) != "Theme\0") throw new Exception("mot Theme introuvable");
        // Dans la reaction au choix d'une langue, "enregistrer" devient "enregistrer et tout retraduire". Le code va dans
        // l'ancienne fonction d'export du Theme Studio, dont on garde le debut et la fin.
        new Asm(0x250EB1).Code("E8", Ici).Pose(b, "E8 7A 8D 00 00", 5);
        Attendu(b, 0x2A4AD5, "0F 84 34 1B 00 00");                    // le saut vers la fin : 2A660F
        Boucles a = new Boucles(0x2A4AC4);
        a.Code("E8", Enregistrer);
        for (int tour = 1; tour <= 2; tour++)
        {
            string n = tour.ToString();
            if (tour == 2) a.Code("48 8D 0D", Code_).Code("E8", Charger);
            a.X("45 33 E4");
            a.Ici("page" + n); a.Code("4C 3B 25", Nombre); a.Si("0F 83", "fini" + n);
            a.X("44 89 E1"); a.Code("E8", Page); a.X("48 8B 70 48 4C 8B 68 50");                             // rsi ligne, r13 fin
            a.Ici("ligne" + n); a.X("4C 39 EE"); a.Si("0F 84", "suite" + n);
            if (tour == 2) { a.X("80 7E 01 00"); a.Si("0F 84", "apres" + n); }                              // pas notee : on la laisse
            // le nom anglais, dans [rsp+30h] ; la ligne Theme garde un ancien nom pour ses reglages
            a.X("48 8D 86 C8 01 00 00 48 8B 48 10 48 83 78 18 0F"); a.Si("0F 86", "court" + n); a.X("48 8B 00"); a.Ici("court" + n);
            a.X("48 89 44 24 30 48 89 4C 24 38"); a.Code("48 8D 15", Theme); a.X("48 39 96 90 00 00 00"); a.Si("0F 85", "nom" + n);
            a.Lea("48 8D 05", motTheme); a.X("48 89 44 24 30 48 C7 44 24 38 05 00 00 00"); a.Ici("nom" + n);
            a.X("48 8D 4C 24 40 48 8D 54 24 30"); a.Code("E8", Tr);                                        // [rsp+40h] = sa traduction
            if (tour == 1)
            {
                a.X("31 FF 48 8B 4C 24 50 48 3B 4E 18"); a.Si("0F 85", "note");
                a.X("4C 8D 44 24 40 48 83 7C 24 58 0F"); a.Si("0F 86", "a"); a.X("4D 8B 00"); a.Ici("a");
                a.X("4C 8D 4E 08 48 83 7E 20 0F"); a.Si("0F 86", "b"); a.X("4D 8B 09"); a.Ici("b");
                a.Ici("lettre"); a.X("48 85 C9"); a.Si("0F 84", "pareil"); a.X("41 8A 44 08 FF 41 3A 44 09 FF"); a.Si("0F 85", "note");
                a.X("48 FF C9"); a.Si("E9", "lettre"); a.Ici("pareil"); a.X("BF 01 00 00 00");
                a.Ici("note"); a.X("40 88 7E 01");                                                          // note dans un octet inutilise de la ligne
            }
            else { a.X("C6 46 01 00 48 8D 4E 08 48 8D 54 24 40"); a.Code("E8", Deplacer); }
            a.X("48 8D 4C 24 40"); a.Code("E8", Detruire);
            a.Ici("apres" + n); a.X("48 81 C6 88 02 00 00"); a.Si("E9", "ligne" + n);
            a.Ici("suite" + n); a.X("49 FF C4"); a.Si("E9", "page" + n); a.Ici("fini" + n);
        }
        a.Code("E9", Fin); a.Finir();
        a.Pose(b, "45 33 ED 44 89 AD D0 01 00 00", 0x2A6600 - 0x2A4AC4);
    }

    // ---- Design : les traits colores que Kerosene dessine toujours (barres du titre et de la description, lignes) ----
    // Chaque trait est un appel a rect (317F20) ou hgrad (30C270), qui ne rendent rien : on retire l'appel.
    static void Traits(byte[] b)
    {
        int[,] appels = {
            { 0x2FDC89, 0x30C270 },   // banniere, en haut
            { 0x2FE662, 0x30C270 },   // banniere, en bas
            { 0x2FE7D2, 0x317F20 },   // barre a gauche du titre
            { 0x30115A, 0x30C270 },   // liste : il y a des lignes au-dessus
            { 0x3011AA, 0x30C270 },   // liste : il y a des lignes en dessous
            { 0x3012B3, 0x30C270 },   // ligne sur la description
            { 0x301303, 0x317F20 },   // barre a gauche de la description
            { 0x3017F3, 0x30C270 },   // ligne sous l'aide
        };
        for (int i = 0; i < appels.GetLength(0); i++)
        {
            int at = appels[i, 0];
            if (b[at] != 0xE8 || at + 5 + BitConverter.ToInt32(b, at + 1) != appels[i, 1])
                throw new Exception("trait introuvable a " + at.ToString("X"));
            new byte[] { 0x0F, 0x1F, 0x44, 0x00, 0x00 }.CopyTo(b, at);   // instruction vide de 5 octets
        }
    }

    // ---- Pages retirees du menu ----
    // Le menu ajoute ses lignes l'une apres l'autre : on saute par-dessus celles qu'on ne veut pas.
    static string Saut(int finInstruction, int vers)
    {
        return BitConverter.ToString(BitConverter.GetBytes(vers - finInstruction)).Replace('-', ' ');
    }
    static void Attendu(byte[] b, int at, string code) { Code(b, at, code, Hex(code)); }
    static void Pages(byte[] b)
    {
        Attendu(b, 0x1A6B90, "48 8D 85 38 03 00 00");      // Player
        Attendu(b, 0x1A7A55, "E8");                         // Addons, puis Settings
        Attendu(b, 0x25395A, "41 8B CC E8");                // la suite de Settings
        Attendu(b, 0x252FDA, "48 8B D8 48 8D 85 08 04");    // Diagnostics
        // Search All, Favorites (r15 = 0 sert a toute la suite)
        Code(b, 0x1A68E1, "48 8D 45 F0 48 89 85 80", Hex("45 33 FF E9 " + Saut(0x1A68E9, 0x1A6B90)));
        // NPC Inspector, Visuals, Creator & Freecam, Spooner, Sandbox, Mission, Workshop
        Code(b, 0x1A7238, "48 8B D8 48 8D", Hex("E9 " + Saut(0x1A723D, 0x1A7A55)));
        // Settings > About
        Code(b, 0x2538F0, "48 8B F8 48 8D", Hex("E9 " + Saut(0x2538F5, 0x25395A)));
        // Settings > Advanced > Workshop : la page est toujours creee (call 4F1A60), mais plus affichee
        Code(b, 0x252EEC, "48 8B D8 48 8D 85 88 03 00 00 48 89 44 24 58 48",
            Hex("48 8B D8 E8 " + Saut(0x252EF4, 0x4F1A60) + " 48 8B C3 E9 " + Saut(0x252EFC, 0x252FDA)));
    }

    // ---- Les designs de Cat Menu : 6 = Chat des neiges, puis les autres dossiers de themes dans l'ordre alphabetique ----
    // Textes refaits : l'ancien (deja renomme), le nouveau, puis le francais. Les autres langues montrent l'anglais.
    static readonly string[][] Refaits = {
        new[] { "Theme and Theme Studio, menu position and width, picture previews, banner, heading font, snow, key hints, NEW tags and menu sounds.",
                "Theme, menu position and width, picture previews, key hints, NEW tags and menu sounds.",
                "Th\u00E8me, position et largeur du menu, aper\u00E7us des images, aides des touches, \u00E9tiquettes NOUVEAU et sons du menu." },
        new[] { "How the menu looks: Cat Menu's own themes (Christmas adds a holiday banner), then yours, the Workshop's and your addons'. Your own: Theme Studio, just below, or a .ini file in Cat Menu\\themes (see its README).",
                "The look of your menu: Cat or Christmas. Left and Right change it.",
                "Le look de ton menu : Chat ou No\u00EBl. Gauche et droite pour changer." },
        new[] { "Theme", "Theme", "Th\u00E8me" },
        new[] { "Language saved: %s. Reload Cat Menu to apply it.", "Language: %s", "Langue : %s" },
    };
    static void Themes(byte[] b)
    {
        Attendu(b, 0x2522CA, "48 8B F8");    // Position X
        Attendu(b, 0x252740, "48 8D 85");    // Theme Animations
        Attendu(b, 0x2EDE53, "48 8B 0D");    // les themes en fichier
        // Appearance : Theme reste ; sans Theme Studio ni Reload Themes (la page du studio est toujours creee, call 29F880)
        Code(b, 0x2521DA, "48 8B F0 48 8D 85 C8 03 00 00 48 89 44 24 58 48",
            Hex("48 8B F0 E8 " + Saut(0x2521E2, 0x29F880) + " 48 8B C6 E9 " + Saut(0x2521EA, 0x2522CA)));
        // Appearance : sans Show Logo Banner, Pricedown Headings, Snow (sans effet sur ces designs)
        Code(b, 0x2525D5, "48 8D 85 A8 08", Hex("E9 " + Saut(0x2525DA, 0x252740)));
        // Un theme d'origine (0 a 5) est demande : la liste fait le tour (le dernier puis 0, 6 puis 5), ou Reset UI (5).
        // 5 donne le dernier design (Noel), les autres le premier (Chat des neiges).
        // Adresses deja utilisees par le programme : theme applique 8A57B4, choisi 8A562C, liste des themes 9B8B98 a 9B8BA0.
        Code(b, 0x2EDE19, "85 DB 0F 4F FB 48 63 CF 48 03 C9 48 8D 15 F5 87 35 00 8B 44 CA 08 89 05 1B C6 6C 00 8B 44 CA 0C 89 05 15 C6 6C 00 " +
                          "41 0F 28 D0 41 0F 28 C8 33 C9 E8 02 40 00 00 E9 75 1F 00 00",
            Hex("83 FB 05 BB 06 00 00 00 75 19 48 8B 0D " + Saut(0x2EDE2A, 0x9B8BA0) + " 48 2B 0D " + Saut(0x2EDE31, 0x9B8B98) +
                " 48 C1 F9 06 85 C9 7E 03 8D 59 05 89 1D " + Saut(0x2EDE42, 0x8A57B4) + " 89 1D " + Saut(0x2EDE48, 0x8A562C) +
                " 90 90 90 90 90 90 90 90 90 90 90"));
        Octets(b, 0x628A40, Refaits[0][0], Refaits[0][1].PadRight(Refaits[0][0].Length, '\0'));
        Octets(b, 0x627DA0, Refaits[1][0], Refaits[1][1].PadRight(Refaits[1][0].Length, '\0'));
        // Les deux seuls noms d'origine que la liste peut toucher en faisant le tour
        Octets(b, 0x647540, "Vice Violet", "Snow Cat\0\0\0");
        Octets(b, 0x647590, "Christmas (Limited)", "Christmas".PadRight(19, '\0'));
    }

    static void Large(byte[] b, int at, string avant, string apres)
    {
        if (avant.Length != apres.Length || Encoding.Unicode.GetString(b, at, avant.Length * 2) != avant)
            throw new Exception("propriete inattendue a " + at.ToString("X"));
        Encoding.Unicode.GetBytes(apres).CopyTo(b, at);
    }
    // Clic droit > Proprietes > Details. La societe, le copyright et le lien vers le code d'origine restent : la licence le demande.
    static void Proprietes(byte[] b)
    {
        Large(b, 0x91FC20, "Kerosene, a story-mode mod menu", "Cat Menu, a story-mode mod menu");
        Large(b, 0x91FCD8, "Kerosene", "Cat Menu");
        Large(b, 0x91FDC8, "Kerosene.asi", "CatMenu.asi\0");
        Large(b, 0x91FE04, "Kerosene", "Cat Menu");
    }

    // L'icone de Cat Radio : 256 x 256 puis 128 x 128, en BC1. Faite par test\icone.html.
    static void Icone(byte[] b, string fichier)
    {
        byte[] neuve = File.ReadAllBytes(fichier), debut = Hex("44 18 44 10 AA AA AA AA 44 18 44 10 AA AA AA AA 44 18 44 10 AA AA AA AA");
        if (neuve.Length != 5120 * 8) throw new Exception("taille de l'icone");
        for (int i = 0x584E00 + 1024; i < 0x89AB00 - neuve.Length; i += 8)
        {
            int k = 0;
            while (k < debut.Length && b[i + k] == debut[k]) k++;
            if (k < debut.Length) continue;
            int at = i - 128 * 8;
            string h = BitConverter.ToString(System.Security.Cryptography.SHA256.Create().ComputeHash(b, at, neuve.Length)).Replace("-", "").ToLower();
            if (h != "107231aeffe23145e1cf228a440e4b2c0d70908fd4fecb6129e700226b75fd7a") continue;
            neuve.CopyTo(b, at);
            Journal.Add(at.ToString("X") + " icone de la radio");
            return;
        }
        throw new Exception("icone introuvable");
    }

    public static void Programme(string source, string sortie, string locales, string icone)
    {
        byte[] b = File.ReadAllBytes(source);
        if (b.Length != 10122504) throw new Exception("ce n'est pas la version prevue de Kerosene");
        int pe = BitConverter.ToInt32(b, 60), n = BitConverter.ToUInt16(b, pe + 6);
        int tab = pe + 24 + BitConverter.ToUInt16(b, pe + 20), lo = 0, hi = 0;
        for (int i = 0; i < n; i++)
            if (Latin.GetString(b, tab + 40 * i, 8).TrimEnd('\0') == ".rdata")
            {
                lo = BitConverter.ToInt32(b, tab + 40 * i + 20);
                hi = lo + BitConverter.ToInt32(b, tab + 40 * i + 16);
            }
        if (lo == 0) throw new Exception(".rdata introuvable");
        string s = Latin.GetString(b);

        // 1. Les dossiers (UTF-16)
        int dossiers = 0;
        foreach (Match m in Regex.Matches(s, @"K\x00e\x00r\x00o\x00s\x00e\x00n\x00e\x00\\\x00"))
        {
            if (m.Index < lo || m.Index >= hi || (m.Index >= 2 && s[m.Index - 2] != '\0')) continue;
            string neuf = "Cat Menu";
            for (int k = 0; k < 8; k++) b[m.Index + 2 * k] = (byte)neuf[k];
            dossiers++;
        }
        if (dossiers != 3) throw new Exception("3 dossiers attendus, " + dossiers + " trouves");

        // 2. Les textes affiches (chacun fini par un octet nul)
        var cles = new Dictionary<string, string>();
        int textes = 0, debut = lo;
        for (int i = lo; i < hi; i++)
        {
            if (b[i] != 0) continue;
            if (i - debut >= 8)
            {
                int d = debut;
                string t = s.Substring(d, i - d);
                // Des donnees peuvent coller juste avant un texte : on repart apres le dernier octet de controle.
                int c = -1;
                for (int k = 0; k < t.Length; k++) if (t[k] < ' ' && t[k] != '\n' && t[k] != '\t') c = k;
                if (c >= 0) { t = t.Substring(c + 1); d += c + 1; }
                if ((t.Contains("Kerosene") || t.Contains("kerosene.gg") || t.Contains("KERO Radio"))
                    && !Garder.IsMatch(t))
                {
                    string neuf = Texte(t, null);
                    if (neuf.Length > t.Length) throw new Exception("trop long : " + neuf);
                    if (t != "kerosene.gg") cles[Cle(t)] = Cle(neuf.PadRight(t.Length));
                    Latin.GetBytes(neuf.PadRight(t.Length)).CopyTo(b, d);
                    Journal.Add(d.ToString("X") + " " + neuf);
                    textes++;
                }
            }
            debut = i + 1;
        }

        // 3. Quatre noms ecrits directement dans le code : deux lignes "version", le grand titre, la banniere.
        Octets(b, 0x24BC55, "\x48\xB8" + "Kerosene", "\x48\xB8" + "Cat Menu");
        Octets(b, 0x25455D + 0, s.Substring(0x25455D, 2) + "Kerosene", s.Substring(0x25455D, 2) + "Cat Menu");
        Octets(b, 0x2FDE60, "KEROSENE", "CAT MENU");
        Octets(b, 0x2FE3EF, "kerosene", "cat menu");
        MadeBy(b);
        Trier(b);
        Langue(b);
        Traits(b);
        Pages(b);
        Themes(b);
        Proprietes(b);
        Icone(b, icone);
        File.WriteAllBytes(sortie, b);

        // Controle : dans le code, seuls ces 4 noms ont change.
        byte[] a = File.ReadAllBytes(source);
        int code = 0;
        for (int i = 0; i < a.Length; i++) if (a[i] != b[i] && (i < lo || i >= hi)) code++;
        Journal.Add("octets changes dans le code : " + code);
        Console.WriteLine("dossiers " + dossiers + ", textes " + textes + ", octets du code changes " + code + " (4 noms)");

        // 4. Les traductions : la cle est calculee sur le texte anglais, elle change donc avec lui.
        foreach (string f in Directory.GetFiles(locales, "*.ini"))
        {
            string[] l = File.ReadAllLines(f, Utf8);
            string nom = Path.GetFileNameWithoutExtension(f);
            string site = nom == "en-US" ? null : nom == "fr-FR" ? "le site web" : "web";
            int k = 0, v = 0;
            for (int i = 0; i < l.Length; i++)
            {
                if (l[i].StartsWith("#"))   // commentaires : le nom du menu, sans toucher aux noms des traducteurs
                {
                    l[i] = l[i].Replace("(Kerosene 0.14.1)", "(0.14.1)").Replace("Kerosene-zh-CN-translation.zip", "a zh-CN translation zip")
                               .Replace("KERO Radio", "Cat Radio").Replace("Kerosene", "Cat Menu");
                    continue;
                }
                if (l[i].Contains("requires_kerosene")) { l[i] = ""; continue; }   // page Theme Studio, retiree
                int e = l[i].IndexOf('=');
                if (e < 0) continue;
                string cle = l[i].Substring(0, e), val = l[i].Substring(e + 1), neuve;
                if (cles.TryGetValue(cle, out neuve)) { cle = neuve; k++; }
                foreach (string[] r in Refaits)
                    if (cle == Cle(r[0])) { cle = Cle(r[1]); val = nom == "fr-FR" ? r[2] : r[1]; }
                if (!val.Contains("Kerosene Tuesday") && Texte(val, site) != val) { val = Texte(val, site); v++; }
                l[i] = cle + "=" + val;
            }
            string ajout = "";
            if (nom == "fr-FR")
                foreach (string[] r in Refaits)
                    if (!Array.Exists(l, x => x.StartsWith(Cle(r[1]) + "="))) ajout += Cle(r[1]) + "=" + r[2] + "\n";
            if (nom == "fr-FR")
                foreach (string[] r in MadeByTextes)
                    if (r[0] != r[1]) ajout += Cle(r[0]) + "=" + r[1] + "\n";
            File.WriteAllText(f, string.Join("\n", l) + "\n" + ajout, Utf8);
            Console.WriteLine(nom + " : " + k + " cles, " + v + " textes");
        }
    }
}
