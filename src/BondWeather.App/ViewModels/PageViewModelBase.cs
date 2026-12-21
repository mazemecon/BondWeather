using System.Windows.Input;
using BondWeather.App.Services;

namespace BondWeather.App.ViewModels;

public abstract class PageViewModelBase : ObservableObject
{
    private bool _isBusy;
    private string? _error;
    private string? _notice;

    protected PageViewModelBase()
    {
        RefreshCommand = new AsyncRelayCommand(() => RefreshAsync());
    }

    public string Eyebrow { get; protected set; } = "";
    public string Title { get; protected set; } = "";
    public string Subtitle { get; protected set; } = "";
    public ICommand RefreshCommand { get; protected set; }

    public bool IsBusy
    {
        get => _isBusy;
        protected set
        {
            if (SetProperty(ref _isBusy, value)) Raise(nameof(IsIdle));
        }
    }

    public bool IsIdle => !IsBusy;

    public string? Error
    {
        get => _error;
        protected set
        {
            if (SetProperty(ref _error, value)) Raise(nameof(HasError));
        }
    }

    public bool HasError => !string.IsNullOrWhiteSpace(Error);

    public string? Notice
    {
        get => _notice;
        protected set
        {
            if (SetProperty(ref _notice, value)) Raise(nameof(HasNotice));
        }
    }

    public bool HasNotice => !string.IsNullOrWhiteSpace(Notice);

    /// <summary>Whether the 60-second auto refresh loop should refresh this page.</summary>
    public virtual bool SupportsAutoRefresh => true;

    public abstract Task RefreshAsync();

    protected static string ErrorText(Exception ex) => MarketSession.FriendlyError(ex);
}
