using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Controls;
using System.Windows;
using System.Windows.Media.Imaging;
using WeakestLink.Core;

namespace WeakestLink.Views;

public partial class BroadcastMirrorView : UserControl
{
    private readonly ObservableCollection<BankStepModel> _bankSteps = [];
    private IReadOnlyList<int> _bankChainAscending = Constants.FallbackBankChain;

    public BroadcastMirrorView()
    {
        InitializeComponent();
        ChainItemsControl.ItemsSource = _bankSteps;
        UpdateBankChain(Constants.FallbackBankChain, 0);
    }

    public void UpdateSnapshot(SidePanelSnapshot snapshot)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => UpdateSnapshot(snapshot));
            return;
        }

        UpdateFrame(snapshot.BroadcastCapture);

        UpdateBankChain(snapshot.BankChain, snapshot.CurrentChainIndex);

        var currentPlayer = string.IsNullOrWhiteSpace(snapshot.CurrentPlayer) ? "—" : snapshot.CurrentPlayer;
        var playingFor = BankChainProgress.GetNextTargetAmount(_bankChainAscending, snapshot.CurrentChainIndex);

        TxtRound.Text = $"R{Math.Max(snapshot.RoundNumber, 0)}";
        TxtPhase.Text = snapshot.Phase;
        TxtPlayer.Text = currentPlayer;
        TxtPlayFor.Text = FormatAmount(playingFor);
        TxtStatus.Text = FormatStateLabel(snapshot.CurrentState).ToUpperInvariant();
        TxtBroadcastBank.Text = FormatAmount(snapshot.RoundBank);
        TxtRoundBank.Text = FormatAmount(snapshot.RoundBank);
        TxtTimer.Text = snapshot.TimerText;
    }

    public void UpdateFrame(BitmapSource? frame)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => UpdateFrame(frame));
            return;
        }

        CapturedFrameImage.Source = frame;
        CapturedFrameImage.Visibility = frame is null ? Visibility.Collapsed : Visibility.Visible;
        FallbackViewbox.Visibility = frame is null ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdateBankChain(IReadOnlyList<int> ascendingChain, int currentChainIndex)
    {
        var nextChain = ascendingChain.Count == 0 ? Constants.FallbackBankChain : ascendingChain;
        if (!_bankChainAscending.SequenceEqual(nextChain))
        {
            _bankChainAscending = nextChain.ToArray();
            _bankSteps.Clear();

            foreach (var amount in _bankChainAscending.Reverse())
            {
                _bankSteps.Add(new BankStepModel { Amount = amount });
            }
        }

        var activeIndex = BankChainProgress.GetActiveStepIndex(_bankSteps.Count, currentChainIndex);
        for (var index = 0; index < _bankSteps.Count; index++)
        {
            _bankSteps[index].IsActive = index == activeIndex;
            _bankSteps[index].IsPassed = false;
        }
    }

    private static string FormatAmount(int amount) => $"{Math.Max(amount, 0):N0}".Replace(",", " ");

    private static string FormatStateLabel(GameState state) => state switch
    {
        GameState.RoundReady => "Подготовка раунда",
        GameState.Playing => "Игра",
        GameState.RoundSummary => "Итоги раунда",
        GameState.Voting => "Голосование",
        GameState.Discussion => "Обсуждение",
        GameState.Reveal => "Вскрытие",
        GameState.Elimination => "Выбывание",
        GameState.FinalDuel => "Финальная дуэль",
        GameState.IntroOpening => "Открытие",
        GameState.IntroNarrative => "Вступление",
        GameState.PlayerIntro => "Представление игроков",
        GameState.RulesExplanation => "Правила",
        _ => "Ожидание"
    };
}
