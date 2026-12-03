using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RandomizerX3D.Algorithms;
using RandomizerX3D.Controls;
using RandomizerX3D.Models;
using RandomizerX3D.Services;
namespace RandomizerX3D.ViewModels;
public partial class MainWindowViewModel : ObservableObject
{
    private readonly JsonStorageService _storage = new();
    private readonly Random _rng = new();
    [ObservableProperty] private bool _isSpinning;
    [ObservableProperty] private bool _isFastMode;
    [ObservableProperty] private bool _preventRepeats;
    [ObservableProperty] private bool _useAdaptiveMode;
    [ObservableProperty] private string _winnerAnnouncement = "Нажмите «Крутить» для выбора";
    [ObservableProperty] private ObservableCollection<WheelSegment> _wheelSegments = new();
    [ObservableProperty] private ObservableCollection<HistoryRecord> _history = new();
    private List<Student> _activeStudents = new();
    private HashSet<Guid> _lastSelectedIds = new();
    private static readonly Color[] Palette =
    {
        Color.Parse("#3B82F6"), Color.Parse("#10B981"),
        Color.Parse("#F59E0B"), Color.Parse("#8B5CF6"), Color.Parse("#EC4899")
    };
    public MainWindowViewModel()
    {
        LoadDemoData();
        RebuildWheel();
    }
    private void LoadDemoData()
    {
        _activeStudents = new List<Student>
        {
            new() { LastName = "Иванов", FirstName = "Иван" },
            new() { LastName = "Петрова", FirstName = "Анна" },
            new() { LastName = "Сидоров", FirstName = "Максим" },
            new() { LastName = "Смирнова", FirstName = "Елена" },
            new() { LastName = "Кузнецов", FirstName = "Дмитрий" }
        };
    }
    partial void OnUseAdaptiveModeChanged(bool value) => RebuildWheel();
    private void RebuildWheel()
    {
        var segments = new ObservableCollection<WheelSegment>();
        for (int i = 0; i < _activeStudents.Count; i++)
        {
            var s = _activeStudents[i];
            double weight = UseAdaptiveMode ? s.Weight : 1.0;
            segments.Add(new WheelSegment(s.Id, s.ShortName, weight, Palette[i % Palette.Length]));
        }
        WheelSegments = segments;
    }
    [RelayCommand(CanExecute = nameof(CanSpin))]
    private async Task SpinAsync(RouletteWheelControl wheel)
    {
        var candidates = PreventRepeats
            ? _activeStudents.Where(s => !_lastSelectedIds.Contains(s.Id)).ToList()
            : _activeStudents;
        if (candidates.Count == 0)
        {
            WinnerAnnouncement = "Ошибка: нет доступных студентов с учётом ограничений.";
            return;
        }
        IsSpinning = true;
        SpinCommand.NotifyCanExecuteChanged();
        try
        {
            ISelectionStrategy strategy = UseAdaptiveMode
                ? new AdaptiveSelectionStrategy()
                : new UniformSelectionStrategy();

            var winner = strategy.SelectOne(candidates, _rng);

            if (!IsFastMode && wheel != null)
            {
                await wheel.SpinToSegmentAsync(winner.Id, TimeSpan.FromSeconds(3.5));
            }
            _lastSelectedIds = new HashSet<Guid> { winner.Id };
            strategy.UpdateWeightsAfterSelection(_activeStudents, new[] { winner });

            WinnerAnnouncement = $"Выбран: {winner.FullName}";
            History.Insert(0, new HistoryRecord
            {
                GroupName = "ИС-23",
                OperationType = "Одиночный выбор",
                SelectionMode = strategy.Name,
                ResultSummary = winner.FullName
            });

            await _storage.SaveAsync("history.json", History);
            RebuildWheel();
        }
        finally
        {
            IsSpinning = false;
            SpinCommand.NotifyCanExecuteChanged();
        }
    }
    private bool CanSpin() => !IsSpinning && _activeStudents.Count > 0;
}
