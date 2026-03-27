using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Controls;
using WeakestLink.Core;

namespace WeakestLink.Views;

public partial class StudioStatsMirrorView : UserControl
{
    private readonly ObservableCollection<BankStepModel> _bankSteps = [];
    private IReadOnlyList<int> _bankChainAscending = Constants.FallbackBankChain;

    public StudioStatsMirrorView()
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

        UpdateBankChain(snapshot.BankChain, snapshot.CurrentChainIndex);
        TxtTimer.Text = snapshot.TimerText;
        TxtBank.Text = FormatAmount(snapshot.RoundBank);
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
}
