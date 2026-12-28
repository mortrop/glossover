using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Glossover.Core.Translation;
using Glossover.Linux.App.Controls;
using Glossover.Services;

namespace Glossover.Linux.App.Preferences;

/// <summary>
/// Turns on the translation by an online service in the user's own account. Changes work
/// at once, and a short text is translated to show whether they are right.
/// </summary>
public sealed partial class OnlineWindow : GlassWindow
{
    private const string Sample = "Good morning!";

    // Nobody types so many letters at once, so the key was pasted
    private const int PastedLength = 8;

    private static readonly long?[] Limits = [100_000, 500_000, 1_000_000, 5_000_000, null];

    private readonly OnlineEngine _engine;
    private CancellationTokenSource _work = new();
    private int _keyLength;
    private bool _isFilling;

    public OnlineWindow(OnlineEngine engine)
    {
        InitializeComponent();
        _engine = engine;

        OnlineSwitch.IsChecked = engine.Settings.IsEnabled;
        OnlineSwitch.IsCheckedChanged += async (_, _) =>
        {
            Commit();
            Save(_engine.Settings with { IsEnabled = OnlineSwitch.IsChecked == true });
            await CheckAsync();
        };

        ServiceList.ItemsSource = OnlineService.All.Select(
            service => service.Name == "Other" ? Strings.OtherService : service.Name).ToList();
        ServiceList.SelectedIndex = OnlineService.All.ToList().IndexOf(Service);
        ServiceList.SelectionChanged += async (_, _) =>
        {
            // What was typed belongs to the previous service
            Commit();
            Save(_engine.Settings with { Service = OnlineService.All[ServiceList.SelectedIndex].Name });
            ShowAccount();
            await CheckAsync();
        };

        foreach (var box in new[] { AddressBox, ModelBox, KeyBox })
        {
            box.LostFocus += async (_, _) => await CommitAndCheckAsync();
            box.KeyDown += async (_, e) =>
            {
                if (e.Key == Key.Enter) await CommitAndCheckAsync();
            };
        }

        KeyBox.TextChanged += async (_, _) =>
        {
            var length = KeyBox.Text?.Length ?? 0;
            var added = length - _keyLength;
            _keyLength = length;
            if (added >= PastedLength) await CommitAndCheckAsync();
        };

        LimitList.ItemsSource = Limits.Select(limit => limit is { } tokens ? Strings.Tokens(tokens) : Strings.NoLimit).ToList();
        LimitList.SelectedIndex = Array.IndexOf(Limits, engine.Settings.MonthlyLimit);
        LimitList.SelectionChanged += (_, _) =>
            Save(_engine.Settings with { MonthlyLimit = Limits[LimitList.SelectedIndex] });

        ShowAccount();
        ShowState();
    }

    private OnlineService Service => OnlineService.Find(_engine.Settings.Service);

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);
        Commit();
        _work.Cancel();
    }

    private void ShowAccount()
    {
        _isFilling = true;
        var account = _engine.Settings.Account;
        AddressBox.Text = account.Address;
        ModelBox.Text = account.Model;
        KeyBox.Clear();
        _isFilling = false;

        AddressBox.IsEnabled = !Service.HasFixedAddress;
        KeyPageButton.IsVisible = Service.KeyPage is not null;
        ServiceHelp.Text = Service switch
        {
            { KeyPage: null } => Strings.LocalHelp,
            { Name: OnlineService.Google } => $"{Strings.KeyHelp} {Strings.GoogleHelp}",
            _ => Strings.KeyHelp,
        };
        ShowKey();
    }

    private void ShowKey()
    {
        var isSaved = _engine.Settings.Account.ReadKey() is not null;
        SavedKey.IsVisible = isSaved;
        KeyBox.IsVisible = !isSaved;
    }

    private void Save(OnlineSettings settings)
    {
        _engine.Save(settings);
        ShowState();
    }

    // Returns true when something has changed
    private bool Commit()
    {
        if (_isFilling) return false;
        var previous = _engine.Settings.Account;
        var account = previous with { Address = AddressBox.Text?.Trim() ?? "", Model = ModelBox.Text?.Trim() ?? "" };
        if (KeyBox.Text is { Length: > 0 } key) account = account.WithKey(key);
        if (account == previous) return false;

        Save(_engine.Settings.With(account));
        if (_engine.Settings.Account.ReadKey() is not null) KeyBox.Clear();
        ShowKey();
        return true;
    }

    private async Task CommitAndCheckAsync()
    {
        if (Commit()) await CheckAsync();
    }

    private void ShowState()
    {
        UsedText.Text = Strings.Tokens(_engine.UsedThisMonth);
        var missing = _engine.Gap switch
        {
            OnlineGap.Address => Strings.EnterAddress,
            OnlineGap.Model => Strings.EnterModel,
            OnlineGap.Key => Strings.EnterKey,
            _ => "",
        };
        ShowMessage(_engine.Settings.IsEnabled ? missing : "", isProblem: true);
    }

    private async Task CheckAsync()
    {
        _work.Cancel();
        _work = new CancellationTokenSource();
        var token = _work.Token;
        if (_engine.Create("en", "pl") is not { } translator) return;

        ShowMessage(Strings.Checking, isProblem: false);
        try
        {
            var result = await Task.Run(() => translator.Translate([Sample], token), token);
            if (token.IsCancellationRequested) return;
            ShowState();
            ShowMessage(Strings.OnlineWorks(Sample, result[0]), isProblem: false);
        }
        catch (OperationCanceledException)
        {
        }
        catch (TranslationUnavailableException e)
        {
            if (!token.IsCancellationRequested) ShowMessage(Strings.OnlineFails(e.Problem), isProblem: true);
        }
    }

    private void ShowMessage(string text, bool isProblem)
    {
        Message.Text = text;
        Message.Classes.Set("warning", isProblem);
    }

    private async void OnRemoveKeyClick(object? sender, RoutedEventArgs e)
    {
        Save(_engine.Settings.With(_engine.Settings.Account.WithKey("")));
        ShowKey();
        KeyBox.Focus();
        await CheckAsync();
    }

    private void OnKeyPageClick(object? sender, RoutedEventArgs e) =>
        Process.Start(new ProcessStartInfo("xdg-open", [Service.KeyPage!.AbsoluteUri]))?.Dispose();
}
