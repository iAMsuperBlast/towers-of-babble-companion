using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using TowersOfBabble.Core;

namespace TowersOfBabble.Desktop;

public partial class MainWindow : Window
{
    private WordSearch? search;
    private IReadOnlyList<RackGlyphTemplate>? glyphs;
    private QuestPattern questPatterns;
    private bool ready;
    private bool loading;

    public MainWindow()
    {
        InitializeComponent();
        Kind.ItemsSource = new KindOption[]
        {
            new("All types", null),
            new("Tower", WordKind.Tower),
            new("Harvester", WordKind.Harvester),
            new("Mod", WordKind.Mod)
        };
        Kind.SelectedIndex = 0;
        LevelStart.SelectedIndex = 0;
        LevelEnd.SelectedIndex = 0;
        LevelRepeat.SelectedIndex = 0;
        LevelValue.SelectedIndex = 0;
        ready = true;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Rack.Focus();
        if (GameInstall.FindUnitsFile() is { } path)
            await LoadDictionary(path);
        else
            RefreshResults();
    }

    private async void OnOpenDictionary(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Open the Towers of Babble dictionary",
            Filter = "Game dictionary (units.json)|units.json",
            CheckFileExists = true
        };
        if (dialog.ShowDialog(this) == true) await LoadDictionary(dialog.FileName);
    }

    private void OnShowLicenses(object sender, RoutedEventArgs e)
    {
        var notices = new List<string>();
        foreach (string resource in new[] { "Licenses.Companion", "Licenses.DotNet", "Licenses.DotNetThirdParty" })
        {
            using Stream? stream = typeof(MainWindow).Assembly.GetManifestResourceStream(resource);
            if (stream is null) continue;
            using var reader = new StreamReader(stream);
            notices.Add(reader.ReadToEnd());
        }
        new Window
        {
            Owner = this,
            Title = "Software licenses",
            Width = 690,
            Height = 520,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = new TextBox
            {
                Text = string.Join("\n\n", notices),
                IsReadOnly = true,
                TextWrapping = TextWrapping.Wrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Margin = new Thickness(12)
            }
        }.ShowDialog();
    }

    private async void OnReadRack(object sender, RoutedEventArgs e)
    {
        string previousRack = Rack.Text;
        ReadRack.IsEnabled = false;
        RackReadStatus.Text = "Reading the game rack…";
        try
        {
            IReadOnlyList<RackGlyphTemplate> templates = glyphs ??= RackGlyphs.Create();
            RackReading reading = await Task.Run(() => RackRecognition.Read(GameWindowCapture.Read(), templates));
            if (reading.Letters.Length == 0)
            {
                RackReadStatus.Text = "No rack was detected. Show the game's rack and try again.";
                return;
            }
            if (reading.NeedsReview || Rack.Text != previousRack)
            {
                var review = new RackReviewWindow(reading.Letters) { Owner = this };
                if (review.ShowDialog() != true)
                {
                    RackReadStatus.Text = "Rack reading canceled.";
                    return;
                }
                Rack.Text = review.Letters;
            }
            else
            {
                Rack.Text = reading.Letters;
            }
            RackReadStatus.Text = $"Read {Rack.Text.Length} letters from the unstaged rack.";
        }
        catch (InvalidOperationException exception)
        {
            RackReadStatus.Text = exception.Message;
        }
        catch (UnauthorizedAccessException)
        {
            RackReadStatus.Text = "Windows denied access to the game window. You can still type the rack.";
        }
        catch (ExternalException exception)
        {
            RackReadStatus.Text = $"Windows could not capture the game (0x{exception.ErrorCode:X8}). You can type the rack.";
        }
        finally
        {
            ReadRack.IsEnabled = true;
        }
    }

    private async Task LoadDictionary(string path)
    {
        loading = true;
        OpenDictionary.IsEnabled = false;
        ResultStatus.Text = "Reading the game dictionary…";
        try
        {
            var loaded = await Task.Run(() =>
            {
                GameCatalog catalog = GameCatalog.Load(path);
                return (Catalog: catalog, Search: new WordSearch(catalog.Words));
            });
            search = loaded.Search;
            string source = loaded.Catalog.VerifiedBuild is { } build
                ? $"Game dictionary · Audited catalog {build}"
                : "Game dictionary · Unverified catalog";
            DictionaryStatus.Text = $"{source} · {loaded.Catalog.Words.Count:N0} entries";
            DictionaryStatus.ToolTip = loaded.Catalog.FilePath;
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException or JsonException)
        {
            if (search is null) DictionaryStatus.Text = "The game dictionary could not be loaded.";
            string detail = exception is FileNotFoundException
                ? $"Could not find {Path.GetFileName(((FileNotFoundException)exception).FileName)}. Select units.json in the game's StreamingAssets folder with its adjacent blacklist.txt."
                : exception.Message;
            MessageBox.Show(this, detail, "Could not open dictionary", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally
        {
            loading = false;
            OpenDictionary.IsEnabled = true;
            RefreshResults();
        }
    }

    private void OnInputChanged(object sender, RoutedEventArgs e)
    {
        if (!ready || loading) return;
        UpgradeStatus.Text = "";
        RefreshResults();
    }

    private void OnAddUpgradeLetters(object sender, RoutedEventArgs e)
    {
        var tier = (sender as Button)?.Tag as UpgradeTier?;
        var upgrades = new RackUpgrades(SilverLetters.Text, GoldLetters.Text, DiamondLetters.Text);
        try
        {
            string letters = upgrades.LettersFor(Rack.Text, tier);
            if (letters.Length == 0)
            {
                UpgradeStatus.Text = tier.HasValue
                    ? $"No {tier.Value} letters are entered for this rack."
                    : "No upgraded letters are entered for this rack.";
                return;
            }
            ContainsLetters.Text = ContainsRule.Parse(ContainsLetters.Text).AddAnyLetters(letters).ToString();
            UpgradeStatus.Text = "";
        }
        catch (ArgumentException exception)
        {
            UpgradeStatus.Text = exception.Message;
        }
    }

    private void OnQuestChanged(object sender, RoutedEventArgs e)
    {
        if (!ready) return;
        QuestPattern selected = QuestPattern.None;
        int count = 0;
        foreach (CheckBox option in QuestOptions.Children.OfType<CheckBox>())
        {
            if (option.IsChecked != true || option.Tag is not QuestPattern pattern) continue;
            selected |= pattern;
            count++;
        }
        questPatterns = selected;
        QuestFilters.Header = count == 0 ? "Quest filters" : $"Quest filters ({count})";
        OnInputChanged(sender, e);
    }

    private void OnLevelModsChanged(object sender, RoutedEventArgs e)
    {
        if (!ready) return;
        LevelModifierFilters.Header = ReadLevelRules() is null ? "Level modifiers" : "Level modifiers (active)";
        OnInputChanged(sender, e);
    }

    private LevelWordRules? ReadLevelRules()
    {
        if (LevelStart.SelectedIndex <= 0 && LevelEnd.SelectedIndex <= 0 &&
            LevelRepeat.SelectedIndex <= 0 && LevelValue.SelectedIndex <= 0 &&
            string.IsNullOrWhiteSpace(LevelRequiredLetter.Text))
            return null;

        return new LevelWordRules(
            LevelStart.SelectedValue as WordEdge? ?? WordEdge.Any,
            LevelEnd.SelectedValue as WordEdge? ?? WordEdge.Any,
            LevelRepeat.SelectedValue as RepeatedLetters? ?? RepeatedLetters.Any,
            LevelValue.SelectedValue as ValuableLetters? ?? ValuableLetters.Any,
            LevelRequiredLetter.Text);
    }

    private void RefreshResults()
    {
        Results.ItemsSource = null;
        if (search is null)
        {
            ResultStatus.Text = "Open a game dictionary to search.";
            return;
        }

        try
        {
            string rack = WordSearch.NormalizeRack(Rack.Text);
            if (rack.Length == 0)
            {
                ResultStatus.Text = "Enter your rack letters to see matches.";
                return;
            }
            var filters = new WordFilters(
                Prefix.Text, Suffix.Text, ContainsLetters.Text,
                ReadNumber(MinLength.Text, "Minimum length", 1) ?? 3,
                ReadNumber(MaxLength.Text, "Maximum length", 1),
                ReadNumber(MinPoints.Text, "Minimum points", 0) ?? 0,
                (Kind.SelectedItem as KindOption)?.Kind,
                questPatterns,
                ReadLevelRules());
            IReadOnlyList<WordMatch> results = search.Find(rack, filters);
            Results.ItemsSource = results;
            ResultStatus.Text = results.Count == 0
                ? "No words match this rack and the current filters."
                : $"{results.Count:N0} matches · Base letter points · Level restrictions may apply.";
        }
        catch (ArgumentException exception)
        {
            ResultStatus.Text = exception.Message;
        }
    }

    private static int? ReadNumber(string text, string label, int minimum)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int value) || value < minimum)
            throw new ArgumentException($"{label} must be a whole number of at least {minimum}.");
        return value;
    }

    private sealed record KindOption(string Label, WordKind? Kind);
}
