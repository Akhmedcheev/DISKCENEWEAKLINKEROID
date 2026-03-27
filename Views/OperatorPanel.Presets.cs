using System.Windows;
using WeakestLink.Core;
using WeakestLink.Core.Models;
using WeakestLink.Core.Services;
using WeakestLink.Network;

namespace WeakestLink.Views;

public partial class OperatorPanel
{
    private void LoadGamePresets()
    {
        _gamePresets.Clear();
        _gamePresets.AddRange(_presetService.GetAll());
        _activePreset = _gamePresets.FirstOrDefault(preset => preset.IsDefault) ?? _gamePresets.FirstOrDefault();
        if (_activePreset is not null)
        {
            _engine.ApplyPreset(_activePreset);
        }

        EnsureBankStepsMatchEngineChain();
        PushPresetsToSidePanels();
    }

    private void ApplyGamePreset(int presetId, bool force = false, bool logChange = true)
    {
        if (_sessionStarted && !force)
        {
            ObsidianMessageBox.Show(this, "Смену пресета лучше делать до запуска новой сессии.", "Пресет игры");
            AppendLog("Смена пресета отклонена: сессия уже запущена.");
            return;
        }

        var preset = _presetService.GetById(presetId);
        if (preset is null)
        {
            AppendLog($"Пресет #{presetId} не найден.");
            return;
        }

        _presetService.SetDefault(presetId);
        _gamePresets.Clear();
        _gamePresets.AddRange(_presetService.GetAll());
        _activePreset = _gamePresets.FirstOrDefault(item => item.Id == presetId) ?? preset;
        _engine.ApplyPreset(_activePreset);

        EnsureBankStepsMatchEngineChain();
        RefreshBankChainVisuals();
        RefreshPlayState();
        RefreshChrome();
        PushPresetsToSidePanels();
        BroadcastBankChain();
        SyncHostScreen();
        SyncAudienceScreen();
        SyncBroadcastWindow();

        if (logChange)
        {
            AppendLog($"Применён пресет: {_activePreset.Name}.");
        }
    }

    private void PushPresetsToSidePanels()
    {
        var presets = _gamePresets.ToArray();
        var selectedPresetId = _activePreset?.Id;
        ForEachPanel(panel => panel.RefreshPresets(presets, selectedPresetId));
    }

    private string BuildActivePresetSummary()
    {
        if (_activePreset is null)
        {
            return $"Раундов: 7   Игроков: 8   Таймер: 2:30{Environment.NewLine}1k – 2k – 5k – 10k – 20k – 30k – 40k – 50k";
        }

        return _activePreset.BuildSummary();
    }

    private void EnsureBankStepsMatchEngineChain()
    {
        var displayValues = _engine.BankChain
            .Reverse()
            .ToArray();

        if (_bankSteps.Select(step => step.Amount).SequenceEqual(displayValues))
        {
            return;
        }

        _bankSteps.Clear();
        foreach (var amount in displayValues)
        {
            _bankSteps.Add(new BankStepModel { Amount = amount });
        }
    }

    private void BroadcastBankChain()
    {
        var payload = string.Join(",", _engine.BankChain);
        Broadcast($"{GameCommands.BankChain}|{payload}");
    }
}
