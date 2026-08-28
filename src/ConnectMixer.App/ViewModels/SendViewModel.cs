using CommunityToolkit.Mvvm.ComponentModel;

namespace ConnectMixer.App.ViewModels;

/// <summary>ルーティング行列の 1 セル。</summary>
public sealed class SendViewModel : ObservableObject
{
    private readonly MainViewModel _owner;

    public SendViewModel(int input, int bus, MainViewModel owner)
    {
        Input = input;
        Bus = bus;
        _owner = owner;
    }

    public int Input { get; }
    public int Bus { get; }

    public bool IsRouted
    {
        get => _owner.Engine.Routing.IsRouted(Input, Bus);
        set
        {
            if (IsRouted == value) return;
            _owner.Engine.Routing.SetRouted(Input, Bus, value);
            OnPropertyChanged();
        }
    }

    public void Refresh() => OnPropertyChanged(nameof(IsRouted));
}
