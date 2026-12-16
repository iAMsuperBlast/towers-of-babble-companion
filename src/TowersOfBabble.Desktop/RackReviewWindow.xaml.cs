using System.Windows;
using System.Windows.Controls;
using TowersOfBabble.Core;

namespace TowersOfBabble.Desktop;

public partial class RackReviewWindow : Window
{
    public string Letters { get; private set; } = "";

    public RackReviewWindow(string letters)
    {
        InitializeComponent();
        ReviewLetters.Text = letters;
        Loaded += (_, _) => ReviewLetters.Focus();
    }

    private void OnLettersChanged(object sender, TextChangedEventArgs e)
    {
        if (IgnoreDots is null || ApplyRack is null) return;
        string text = ReviewLetters.Text;
        bool hasDots = text.Contains(RackRecognition.UnreadableLetter);
        try
        {
            Letters = WordSearch.NormalizeLetters(text.Replace(RackRecognition.UnreadableLetter.ToString(), ""));
            ApplyRack.IsEnabled = Letters.Length > 0 && !hasDots;
            IgnoreDots.IsEnabled = Letters.Length > 0 && hasDots;
            ReviewStatus.Text = hasDots && Letters.Length == 0
                ? "No letters were read. Enter a letter or cancel."
                : "";
        }
        catch (ArgumentException)
        {
            Letters = "";
            ApplyRack.IsEnabled = false;
            IgnoreDots.IsEnabled = false;
            ReviewStatus.Text = "Enter letters A–Z.";
        }
    }

    private void OnApply(object sender, RoutedEventArgs e) => DialogResult = true;
}
