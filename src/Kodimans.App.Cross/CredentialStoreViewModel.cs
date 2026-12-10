using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Kodimans.Core.Security;
using Kodimans.Infrastructure.Cross;

namespace Kodimans.App.Cross;

/// <summary>
/// Datenmodell der Ablage für Zugangsdaten: zeigt nur Schlüssel, niemals Werte, speichert erst nach
/// einem ausdrücklichen Klick und verlangt für Klartext eine sichtbare Erlaubnis. Die Ablage selbst
/// kommt aus <see cref="CrossCredentialStoreFactory"/>; hier wird nichts entschlüsselt oder angezeigt.
/// </summary>
public sealed class CredentialStoreViewModel : INotifyPropertyChanged
{
    private readonly Func<bool, ICredentialStore> _createStore;
    private readonly RelayCommand _refreshCommand;
    private readonly RelayCommand _storeCommand;
    private readonly RelayCommand _removeCommand;
    private ICredentialStore? _store;
    private bool _allowPlaintext;
    private bool _isAvailable;
    private bool _isBusy;
    private string _newKey = "";
    private string _newSecret = "";
    private string _statusText;
    private IReadOnlyList<string> _keys = [];
    private string? _selectedKey;

    /// <param name="createStore">Erzeugt die Ablage; der Wert ist die Erlaubnis für Klartext.</param>
    /// <param name="locationText">Anzeige des Ablageorts; ein Pfad oder der Schlüsselbund.</param>
    /// <param name="platformText">Fester Satz zur Ablage dieses Systems.</param>
    public CredentialStoreViewModel(Func<bool, ICredentialStore> createStore, string locationText,
        string platformText)
    {
        ArgumentNullException.ThrowIfNull(createStore);
        _createStore = createStore;
        LocationText = locationText ?? "";
        PlatformText = platformText ?? "";
        _refreshCommand = new RelayCommand(() => _ = RefreshAsync(), () => IsAvailable && !IsBusy);
        _storeCommand = new RelayCommand(() => _ = StoreAsync(), () => IsAvailable && !IsBusy);
        _removeCommand = new RelayCommand(() => _ = RemoveAsync(),
            () => IsAvailable && !IsBusy && SelectedKey is not null);
        _statusText = "Noch nichts gespeichert. Werte werden weder angezeigt noch protokolliert.";
        OpenStore();
    }

    /// <summary>Die Ablage des laufenden Systems mit den festen Sätzen dieser Plattform.</summary>
    public static CredentialStoreViewModel ForCurrentPlatform(IProcessRunner? runner = null)
    {
        var paths = CrossAppPaths.Current;
        return new CredentialStoreViewModel(
            allowPlaintext => CrossCredentialStoreFactory.Create(paths, allowPlaintext, runner: runner),
            paths.Platform == CrossHostPlatform.MacOs
                ? "macOS-Schlüsselbund (Anmeldeschlüsselbund)"
                : paths.CredentialsDirectory,
            DescribePlatform(paths.Platform));
    }

    public ICommand RefreshCommand => _refreshCommand;

    public ICommand StoreCommand => _storeCommand;

    public ICommand RemoveCommand => _removeCommand;

    /// <summary>Fester Satz zur Ablage dieses Systems.</summary>
    public string PlatformText { get; }

    /// <summary>Ort der Ablage: Pfad oder Schlüsselbund.</summary>
    public string LocationText { get; }

    public bool IsAvailable
    {
        get => _isAvailable;
        private set
        {
            if (_isAvailable == value) return;
            _isAvailable = value;
            Changed();
            RaiseCommandStates();
        }
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (_isBusy == value) return;
            _isBusy = value;
            Changed();
            RaiseCommandStates();
        }
    }

    /// <summary>Ausdrückliche Erlaubnis für Klartext; sie wirkt nur ohne Schlüsselbund.</summary>
    public bool AllowPlaintext
    {
        get => _allowPlaintext;
        set
        {
            if (_allowPlaintext == value) return;
            _allowPlaintext = value;
            Changed();
            Changed(nameof(PlaintextWarning));
            OpenStore();
        }
    }

    /// <summary>Deutlicher Hinweis, solange Klartext möglich ist; sonst leer.</summary>
    public string PlaintextWarning => _allowPlaintext
        ? "Achtung: Die Einträge liegen im Klartext auf der Platte. Jeder, der diese Dateien lesen kann, " +
          "liest auch das Geheimnis. Nur auf einem Rechner verwenden, dem du allein vertraust."
        : "";

    /// <summary>Belegte Schlüssel in sortierter Reihenfolge; Werte erscheinen nie.</summary>
    public IReadOnlyList<string> Keys
    {
        get => _keys;
        private set { _keys = value; Changed(); }
    }

    /// <summary>Ausgewählter Schlüssel; nur er lässt sich entfernen.</summary>
    public string? SelectedKey
    {
        get => _selectedKey;
        set
        {
            if (_selectedKey == value) return;
            _selectedKey = value;
            Changed();
            _removeCommand.RaiseCanExecuteChanged();
        }
    }

    /// <summary>Neuer oder vorhandener Schlüssel; er ist ein reiner Verweis, kein Geheimnis.</summary>
    public string NewKey
    {
        get => _newKey;
        set { if (_newKey == value) return; _newKey = value; Changed(); }
    }

    /// <summary>Geheimnis zum Speichern; steht nur im Arbeitsspeicher und wird nicht angezeigt.</summary>
    public string NewSecret
    {
        get => _newSecret;
        set { if (_newSecret == value) return; _newSecret = value; Changed(); }
    }

    public string StatusText
    {
        get => _statusText;
        private set { if (_statusText == value) return; _statusText = value; Changed(); }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Fester Satz je System; die Grenzen bleiben damit sichtbar.</summary>
    private static string DescribePlatform(CrossHostPlatform platform) => platform switch
    {
        CrossHostPlatform.MacOs =>
            "Auf macOS liegt das Geheimnis im Anmeldeschlüsselbund; im Datenordner stehen nur die " +
            "Schlüsselnamen als Index. Der Schlüsselbund ist an dein Konto gebunden, nicht an dieses Programm.",
        CrossHostPlatform.Windows =>
            "Für Windows ist in dieser Fassung keine geschützte Ablage eingerichtet; DPAPI gehört zur " +
            "Windows-Fassung. Ohne ausdrückliche Erlaubnis wird hier nichts gespeichert.",
        _ =>
            "Für Linux ist keine geschützte Ablage eingerichtet. Ohne ausdrückliche Erlaubnis für Klartext " +
            "wird nichts gespeichert.",
    };

    /// <summary>Öffnet die Ablage neu; ohne geschützte Ablage bleibt sie geschlossen.</summary>
    private void OpenStore()
    {
        _store = null;
        IsAvailable = false;
        Keys = [];
        SelectedKey = null;
        try
        {
            _store = _createStore(_allowPlaintext);
            IsAvailable = true;
            StatusText = _allowPlaintext
                ? "Klartextablage geöffnet. Werte werden nie angezeigt; prüfen, ob dieser Rechner vertrauenswürdig ist."
                : "Ablage geöffnet. Werte werden nie angezeigt; gespeichert wird nur auf Klick.";
            _ = RefreshAsync();
        }
        catch (NotSupportedException)
        {
            StatusText = "Für dieses System ist keine geschützte Ablage eingerichtet. Ohne Erlaubnis für " +
                "Klartext wird nichts gespeichert.";
        }
        catch (Exception)
        {
            StatusText = "Die Ablage ließ sich nicht öffnen; es wurde nichts gespeichert.";
        }
    }

    /// <summary>Liest die belegten Schlüssel neu; der Wert selbst wird dabei nicht gelesen.</summary>
    public async Task RefreshAsync()
    {
        if (_store is not { } store || IsBusy) return;
        IsBusy = true;
        try
        {
            Keys = await store.ListKeysAsync();
            SelectedKey = Keys.Count == 0 ? null : Keys[0];
            StatusText = Keys.Count switch
            {
                0 => "Keine Einträge. Werte werden nie angezeigt.",
                1 => "Ein Eintrag belegt. Werte werden nie angezeigt.",
                _ => Keys.Count + " Einträge belegt. Werte werden nie angezeigt.",
            };
        }
        catch (Exception)
        {
            Keys = [];
            SelectedKey = null;
            StatusText = "Die Einträge ließen sich nicht lesen; es wurde nichts verändert.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task StoreAsync()
    {
        if (_store is not { } store || IsBusy) return;
        var key = NewKey.Trim();
        if (!CredentialKey.IsValid(key))
        {
            StatusText = "Der Schlüssel ist ungültig. Erlaubt sind 1 bis " + CredentialKey.MaximumLength +
                " Zeichen aus A–Z, a–z, 0–9, '-' und '_'.";
            return;
        }

        if (NewSecret.Length == 0)
        {
            StatusText = "Bitte einen Wert eintragen; ein leerer Wert wird nicht gespeichert.";
            return;
        }

        IsBusy = true;
        try
        {
            await store.StoreAsync(key, NewSecret);
            NewSecret = "";
            NewKey = key;
            IsBusy = false;
            await RefreshAsync();
            StatusText = "Eintrag " + key + " gespeichert. Der Wert wird nicht angezeigt und nicht protokolliert.";
        }
        catch (Exception)
        {
            NewSecret = "";
            StatusText = "Der Eintrag ließ sich nicht speichern; es wurde nichts verändert.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task RemoveAsync()
    {
        if (_store is not { } store || IsBusy) return;
        if (SelectedKey is not { } key)
        {
            StatusText = "Erst einen Eintrag auswählen; ohne Auswahl wird nichts entfernt.";
            return;
        }

        IsBusy = true;
        try
        {
            var removed = await store.RemoveAsync(key);
            IsBusy = false;
            await RefreshAsync();
            StatusText = removed
                ? "Eintrag " + key + " entfernt."
                : "Der Eintrag " + key + " war nicht vorhanden; entfernt wurde nichts.";
        }
        catch (Exception)
        {
            StatusText = "Der Eintrag ließ sich nicht entfernen; es wurde nichts verändert.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void RaiseCommandStates()
    {
        _refreshCommand.RaiseCanExecuteChanged();
        _storeCommand.RaiseCanExecuteChanged();
        _removeCommand.RaiseCanExecuteChanged();
    }

    private void Changed([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
