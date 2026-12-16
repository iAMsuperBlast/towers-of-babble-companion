using TowersOfBabble.Core;
using TowersOfBabble.Steam;

WordEntry[] sample =
[
    new("AXE", WordKind.Harvester, 10),
    new("FORT", WordKind.Tower, 7),
    new("HAPPY", WordKind.Mod, 15),
    new("SASS", WordKind.Mod, 4),
    new("SAS", WordKind.Tower, 3),
    new("QUART", WordKind.Tower, 14)
];
var engine = new WordSearch(sample);
Check("duplicates and whitespace", Words(engine.Find("s a S", new())), "SAS");
Check("all tiles are optional", Words(engine.Find("AXEFORANDOMT", new())), "AXE FORT");
Check("one flexible letter cannot fill two deficits", Words(engine.Find("AS?", new())), "SAS");
Check("flexible allocation stays deterministic", engine.Find("A??SS", new(Prefix: "SASS")).Single().FlexibleLetters, "S");
Check("filters combine", Words(engine.Find("FORTAXE", new(Prefix: "F", Suffix: "T", Contains: "OR",
    MinimumLength: 4, MaximumLength: 4, MinimumPoints: 7, Kind: WordKind.Tower))), "FORT");
Check("score filter", Words(engine.Find("FORTAXE", new(MinimumPoints: 10))), "AXE");
Check("a bracket group of distinct letters matches any choice", Words(engine.Find("FORTAXE", new(Contains: "[FX]"))), "AXE FORT");
Check("upgrades preserve existing Contains sequence", Words(engine.Find("FORTAXE", new(Contains: "OR [FX]"))), "FORT");
Check("upgrade buttons preserve required letters and add to one deduplicated group",
    ContainsRule.Parse("US [P] [SSU]").AddAnyLetters("TP").ToString(), "US [SSU] [PT]");
Check("malformed choice filter", Throws<ArgumentException>(() => engine.Find("FORTAXE", new(Contains: "OR [F"))), true);
Check("malformed required-letter filter", Throws<ArgumentException>(() => ContainsRule.Parse("[SSU")), true);
var requiredSearch = new WordSearch(new[] { "SUSPECT", "SUIT", "SASS", "SUSS", "ISSUE" }
    .Select(word => new WordEntry(word, WordKind.Tower, word.Length)));
const string requiredRack = "SUSPECTSASSUIT";
Check("required brackets count every occurrence regardless of order",
    Words(requiredSearch.Find(requiredRack, new(Contains: "[uss]"))), "SUSPECT ISSUE SUSS");
Check("required letters combine with a sequence and any upgraded letter",
    Words(requiredSearch.Find(requiredRack, new(Contains: "US [SSU] [TP]"))), "SUSPECT");
var upgrades = new RackUpgrades("AA", "EZ", "T");
Check("silver shortcut", upgrades.LettersFor("TAAE", UpgradeTier.Silver), "A");
Check("gold shortcut excludes upgrades absent from the rack", upgrades.LettersFor("TAAE", UpgradeTier.Gold), "E");
Check("diamond shortcut", upgrades.LettersFor("TAAE", UpgradeTier.Diamond), "T");
Check("all upgrades shortcut", upgrades.LettersFor("TAAE", null), "AET");
Check("a letter cannot have two tiers", Throws<ArgumentException>(
    () => new RackUpgrades("A", "A", "").LettersFor("TAAE", null)), true);
Check("Mod filter", Words(engine.Find("SASSHAPPY", new(Kind: WordKind.Mod))), "HAPPY SASS");
Check("invalid rack", Throws<ArgumentException>(() => engine.Find("AX3", new())), true);
Check("invalid length bounds", Throws<ArgumentException>(() => engine.Find("AXE", new(MinimumLength: 5, MaximumLength: 4))), true);

var questCases = new (string Word, QuestPattern Pattern, bool Matches)[]
{
    ("BANANA", QuestPattern.TripleLetter, true),
    ("LEVEL", QuestPattern.TripleLetter, false),
    ("AABAA", QuestPattern.QuadrupleLetter, true),
    ("BANANA", QuestPattern.QuadrupleLetter, false),
    ("BANANA", QuestPattern.DoublePair, true),
    ("AABAA", QuestPattern.DoublePair, false),
    ("RHYTHM", QuestPattern.YOnlyVowel, true),
    ("YEA", QuestPattern.YOnlyVowel, false),
    ("BBC", QuestPattern.YOnlyVowel, false),
    ("AEEYBS", QuestPattern.VowelHeavy, true),
    ("AEYBCD", QuestPattern.VowelHeavy, false),
    ("AEIEY", QuestPattern.VowelHeavy, false),
    ("SASS", QuestPattern.Bookended, true),
    ("BANANA", QuestPattern.Bookended, false),
    ("LEVEL", QuestPattern.Palindrome, true),
    ("SASS", QuestPattern.Palindrome, false),
    ("AA", QuestPattern.Palindrome, false)
};
var questSearch = new WordSearch(questCases.Select(test => test.Word).Distinct().Select(word =>
    new WordEntry(word, WordKind.Tower, word.Length)));
foreach ((string word, QuestPattern pattern, bool matches) in questCases)
{
    Check($"quest {pattern} with {word}",
        questSearch.Find(word, new(MinimumLength: 1, QuestPatterns: pattern)).Any(match => match.Word == word),
        matches);
}
var combinedQuests = new WordFilters(Contains: "[EL]", MinimumPoints: 5, Kind: WordKind.Tower,
    QuestPatterns: QuestPattern.Palindrome | QuestPattern.DoublePair);
Check("quest checkboxes intersect with each other and other filters",
    Words(questSearch.Find("AABAALEVELSASS", combinedQuests)), "LEVEL");
Check("ordinary score filter still narrows quest matches",
    Words(questSearch.Find("AABAALEVELSASS", combinedQuests with { MinimumPoints = 6 })), "");

string[] levelWords = ["AXE", "FORT", "LEVEL", "OBOE", "RHYTHM", "SKY", "YAK", "YEY"];
var levelSearch = new WordSearch(levelWords.Select(word => new WordEntry(word, WordKind.Tower, 10)));
const string levelRack = "AXEFORTLEVELOBOERHYTHMSKYYAKYEY";
Check("level consonant start includes Y",
    Words(levelSearch.Find(levelRack, new(LevelRules: new(Start: WordEdge.Consonant)))),
    "RHYTHM LEVEL FORT SKY YAK YEY");
Check("level vowel start and end include Y",
    Words(levelSearch.Find(levelRack, new(LevelRules: new(Start: WordEdge.Vowel, End: WordEdge.Vowel)))),
    "OBOE AXE YEY");
Check("level consonant end includes Y",
    Words(levelSearch.Find(levelRack, new(LevelRules: new(End: WordEdge.Consonant)))),
    "RHYTHM LEVEL FORT SKY YAK YEY");
Check("level repetition includes separated letters",
    Words(levelSearch.Find(levelRack, new(LevelRules: new(Repeat: RepeatedLetters.Required)))),
    "RHYTHM LEVEL OBOE YEY");
Check("level unique letters exclude all repeated letters",
    Words(levelSearch.Find(levelRack, new(LevelRules: new(Repeat: RepeatedLetters.Forbidden)))),
    "FORT AXE SKY YAK");
Check("level letter rules apply alongside quests and search filters",
    Words(levelSearch.Find(levelRack, new(Prefix: "L", Contains: "[EV]", MinimumLength: 5,
        MinimumPoints: 10, QuestPatterns: QuestPattern.Palindrome,
        LevelRules: new(Start: WordEdge.Consonant, RequiredLetter: "v")))),
    "LEVEL");
var valueSearch = new WordSearch(new[] { "AXE", "DAD", "ERE", "YEY" }
    .Select(word => new WordEntry(word, WordKind.Tower, 10)));
Check("level valuable letter rule uses base tile points",
    Words(valueSearch.Find("AXEDADEREYEY", new(LevelRules: new(Value: ValuableLetters.OneWorthTwo)))),
    "AXE DAD YEY");
Check("level valuable letter threshold distinguishes two from three points",
    Words(valueSearch.Find("AXEDADEREYEY", new(LevelRules: new(Value: ValuableLetters.OneWorthThree)))),
    "AXE YEY");
Check("level valuable letters count repeated tiles and flexible spellings",
    Words(valueSearch.Find("EY?", new(LevelRules: new(Value: ValuableLetters.TwoWorthTwo)))), "YEY");
Check("level valuable letters reject a single high-value tile",
    Words(levelSearch.Find("AXE", new(LevelRules: new(Value: ValuableLetters.TwoWorthTwo)))), "");
Check("level required-letter input accepts only one letter",
    Throws<ArgumentException>(() => levelSearch.Find(levelRack, new(LevelRules: new(RequiredLetter: "AB")))), true);

var (calibration, anchors) = DrawRack("LTUU", 2);
var templates = anchors.Select((box, index) =>
    new RackGlyphTemplate("LTUU"[index], RackRecognition.ReadGlyph(calibration, box)!)).ToArray();
Check("rack recognition after resizing", RackRecognition.Read(DrawRack("ULTU", 1, 18).Frame, templates),
    new RackReading("ULTU", false));
Check("rack recognition recovers an interior highlight",
    RackRecognition.Read(DrawRack("ULUTU", 1, 18, 3).Frame, templates), new RackReading("ULUTU", false));
Check("rack recognition separates unknowns from solver wildcards",
    RackRecognition.Read(DrawRack("UL U", 1).Frame, templates), new RackReading("UL·U", true));
Check("no visible rack leaves input alone",
    RackRecognition.Read(DrawRack("", 1).Frame, templates), new RackReading("", false));
Check("a second rack row is read left to right, including a single trailing tile",
    RackRecognition.Read(DrawRack("ULTULTULTULTULTU", 1).Frame, templates),
    new RackReading("ULTULTULTULTULTU", false));
const string wideRack = "ULTULTULTULTULTZ";
var (zCalibration, zBoxes) = DrawRack("ZZ", 2);
var wideRackTemplates = templates.Append(new RackGlyphTemplate('Z',
    RackRecognition.ReadGlyph(zCalibration, zBoxes[0])!)).ToArray();
Check("read a trailing Z in the sixteenth rack column",
    RackRecognition.Read(DrawRack(wideRack, 1, grayGreen: "U", columns: 16).Frame, wideRackTemplates),
    new RackReading(wideRack, false));
Check("a muted last tile stays in the rack",
    RackRecognition.Read(DrawRack("ULTU", 1, 0, 3).Frame, templates), new RackReading("ULTU", false));
Check("a muted first tile stays in the rack",
    RackRecognition.Read(DrawRack("ULTU", 1, 0, 0).Frame, templates), new RackReading("ULTU", false));
Check("gray-green upgraded tiles can anchor a row with one warm tile",
    RackRecognition.Read(DrawRack("ULTU", 1, grayGreen: "UL").Frame, templates), new RackReading("ULTU", false));
Check("an entirely gray-green rack reads both rows and excludes empty cells",
    RackRecognition.Read(DrawRack("ULTULTULTULTULTU", 1, grayGreen: "ULT").Frame, templates),
    new RackReading("ULTULTULTULTULTU", false));
var (shapeFrame, shapeBoxes) = DrawRack("OQRH", 2);
var shapeTemplates = shapeBoxes.Select((box, index) =>
    new RackGlyphTemplate("OQRH"[index], RackRecognition.ReadGlyph(shapeFrame, box)!)).ToArray();
Check("distinguish O and Q and the closed loop of R from H",
    RackRecognition.Read(DrawRack("RQOH", 1, 12, 0).Frame, shapeTemplates),
    new RackReading("RQOH", false));

string[] twoLetters = ["A", "B", "C"];
var exhaustive = twoLetters.SelectMany(a => twoLetters.SelectMany(b => twoLetters.Select(c =>
    new WordEntry(a + b + c, WordKind.Tower, 3)))).ToArray();
var exhaustiveSearch = new WordSearch(exhaustive);
foreach (string rack in new[] { "AAAA", "AABC", "AAC?", "BC??", "???", "AB" })
{
    var expected = exhaustive.Where(entry => CanFormReference(entry.Word, rack))
        .Select(entry => entry.Word).Order(StringComparer.Ordinal);
    Check($"exhaustive rack {rack}", Words(exhaustiveSearch.Find(rack, new())), string.Join(' ', expected));
}

DirectoryInfo fixture = Directory.CreateTempSubdirectory("tob-tests-");
string units = Path.Combine(fixture.FullName, "units.json");
string blacklist = Path.Combine(fixture.FullName, "blacklist.txt");
try
{
    File.WriteAllText(blacklist, "blocked\n");
    File.WriteAllText(units, """
        {"units":[{"word":"axe","kind":"HARVESTER","scrabble":10},
                  {"word":"blocked","kind":"TOWER","scrabble":15},
                  {"word":"happy","kind":"MODIFIER_QUALITY","scrabble":15},
                  {"word":"sass","kind":"MODIFIER_ACTION","scrabble":4}],
         "defaults":[]}
        """);
    GameCatalog synthetic = GameCatalog.Load(units);
    Check("load types, points and blacklist", Words(new WordSearch(synthetic.Words).Find("AXEHAPPYBLOCKED", new())), "HAPPY AXE");
    Check("unknown catalog fingerprint", synthetic.VerifiedBuild, null);
    Check("both game modifier kinds become Mod",
        Words(new WordSearch(synthetic.Words).Find("HAPPYSASS", new(Kind: WordKind.Mod))), "HAPPY SASS");

    File.WriteAllText(units, """{"units":[{"word":"axe","kind":"HARVESTER","scrabble":"10"}],"defaults":[]}""");
    Check("invalid dictionary score", Throws<InvalidDataException>(() => GameCatalog.Load(units)), true);
}
finally
{
    File.Delete(units);
    File.Delete(blacklist);
    fixture.Delete();
}

CheckSteamDiscovery();

if (args.Length == 1)
{
    var timer = System.Diagnostics.Stopwatch.StartNew();
    GameCatalog game = GameCatalog.Load(args[0]);
    var liveEngine = new WordSearch(game.Words);
    Console.WriteLine($"Loaded and indexed {game.Words.Count:N0} entries in {timer.ElapsedMilliseconds:N0} ms.");
    Check("audited current build", game.VerifiedBuild, "27163748");
    Check("ordinary candidate count", game.Words.Count(word => word.Length >= 3), 195232);
    Check("known harvester", liveEngine.Find("AXE", new(Prefix: "AXE", Kind: WordKind.Harvester)).Single().BasePoints, 10);
    Check("known tower", liveEngine.Find("FORT", new(Prefix: "FORT", Kind: WordKind.Tower)).Single().BasePoints, 7);
    Check("overlapping quest filters with the installed game dictionary",
        liveEngine.Find("LEVEL", new(MinimumLength: 5, QuestPatterns: QuestPattern.Palindrome | QuestPattern.DoublePair))
            .Any(match => match.Word == "LEVEL"), true);
    var actual = liveEngine.Find("UCSTDAAASE", new());
    Check("matches for the observed rack", actual.Any(match => match.Word == "SAUCE"), true);
    Check("every returned word has enough tiles", actual.All(match => CanFormReference(match.Word, "UCSTDAAASE")), true);
}

Console.WriteLine("All checks passed.");

static string Words(IEnumerable<WordMatch> matches) => string.Join(' ', matches.Select(match => match.Word));

static void Check<T>(string name, T actual, T expected)
{
    if (!EqualityComparer<T>.Default.Equals(actual, expected))
        throw new InvalidOperationException($"{name}: expected [{expected}], got [{actual}].");
    Console.WriteLine($"PASS {name}");
}

static bool Throws<T>(Action action) where T : Exception
{
    try { action(); }
    catch (T) { return true; }
    return false;
}

static bool CanFormReference(string word, string rack)
{
    var remaining = rack.ToList();
    foreach (char letter in word)
    {
        if (remaining.Remove(letter)) continue;
        if (!remaining.Remove('?')) return false;
    }
    return true;
}

static void CheckSteamDiscovery()
{
    DirectoryInfo fixture = Directory.CreateTempSubdirectory("tob-steam-");
    DirectoryInfo primaryApps = fixture.CreateSubdirectory(Path.Combine("Steam", "steamapps"));
    DirectoryInfo secondApps = fixture.CreateSubdirectory(Path.Combine("Other Steam Library", "steamapps"));
    DirectoryInfo common = secondApps.CreateSubdirectory("common");
    DirectoryInfo install = common.CreateSubdirectory("Custom Install Name");
    DirectoryInfo data = install.CreateSubdirectory("Data");
    string config = Path.Combine(primaryApps.FullName, "libraryfolders.vdf");
    string manifest = Path.Combine(secondApps.FullName, "appmanifest_4984400.acf");
    string unitsPath = Path.Combine(data.FullName, "units.json");
    string blacklistPath = Path.Combine(data.FullName, "blacklist.txt");
    string relativeCatalog = Path.Combine("Data", "units.json");
    string[] roots = [primaryApps.Parent!.FullName];
    try
    {
        string libraryPath = secondApps.Parent!.FullName.Replace(@"\", @"\\");
        File.WriteAllText(config, $"\"path\" \"{libraryPath}\"\n");
        File.WriteAllText(manifest, "\"installdir\" \"Custom Install Name\"\n");
        File.WriteAllText(unitsPath, "{}");
        Check("Steam discovery requires the adjacent blacklist", SteamGameInstall.FindCatalog(roots, relativeCatalog), null);
        File.WriteAllText(blacklistPath, "");
        Check("Steam discovery honors a secondary library and custom install path",
            SteamGameInstall.FindCatalog(roots, relativeCatalog), unitsPath);
    }
    finally
    {
        foreach (string path in new[] { config, manifest, unitsPath, blacklistPath }) File.Delete(path);
        foreach (DirectoryInfo path in new[] { data, install, common, secondApps, secondApps.Parent!,
                     primaryApps, primaryApps.Parent!, fixture })
            path.Delete();
    }
}

static (RackFrame Frame, TileBox[] Boxes) DrawRack(
    string letters, int scale, int offset = 0, int highlight = -1, string grayGreen = "", int columns = 15)
{
    var glyphs = new Dictionary<char, string[]>
    {
        ['L'] = ["10000", "10000", "10000", "10000", "11111"],
        ['T'] = ["11111", "00100", "00100", "00100", "00100"],
        ['U'] = ["10001", "10001", "10001", "10001", "11111"],
        ['O'] = ["11111", "10001", "10001", "10001", "11111"],
        ['Q'] = ["11110", "10010", "10110", "11110", "00011"],
        ['R'] = ["11111", "10001", "11111", "10100", "10111"],
        ['H'] = ["10001", "10001", "11111", "10001", "10001"],
        ['Z'] = ["11111", "00110", "01100", "11000", "11111"]
    };
    bool wraps = letters.Length > columns;
    int width = (columns > 15 ? 960 : wraps ? 896 : 640) * scale;
    int height = (wraps ? 352 : 300) * scale + offset;
    var pixels = new byte[width * height * 4];
    Array.Fill(pixels, (byte)225);
    var boxes = new TileBox[letters.Length];
    for (int i = 0; i < (wraps ? 2 : 1) * columns; i++)
    {
        int x = (int)(width * 0.284) + i % columns * 34 * scale;
        int y = ((wraps ? 280 : 256) + i / columns * 34) * scale + offset;
        int size = 30 * scale;
        if (x + size > width) break;
        if (i >= letters.Length)
        {
            Fill(x, y, size, size, 205, 205, 205);
            continue;
        }
        boxes[i] = new TileBox(x, y, size, size);
        if (i == highlight) Fill(x, y, size, size, 185, 195, 195);
        else if (grayGreen.Contains(letters[i])) Fill(x, y, size, size, 191, 193, 178);
        else Fill(x, y, size, size, 240, 219, 152);
        if (!glyphs.TryGetValue(letters[i], out string[]? text)) continue;
        for (int row = 0; row < 5; row++)
        {
            for (int col = 0; col < 5; col++)
            {
                if (text[row][col] == '1')
                    Fill(x + (7 + col * 3) * scale, y + (7 + row * 3) * scale, 3 * scale, 3 * scale, 20, 20, 20);
            }
        }
    }
    int top = height * 3 / 4;
    return (new RackFrame(width, height, top, pixels[(top * width * 4)..]), boxes);

    void Fill(int x, int y, int w, int h, byte red, byte green, byte blue)
    {
        for (int row = y; row < y + h; row++)
        {
            for (int col = x; col < x + w; col++)
            {
                int index = (row * width + col) * 4;
                pixels[index] = blue;
                pixels[index + 1] = green;
                pixels[index + 2] = red;
            }
        }
    }
}
