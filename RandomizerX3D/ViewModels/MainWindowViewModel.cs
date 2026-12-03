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
    public AppStateService AppState { get; }
    public GroupsViewModel GroupsVM { get; }
    public AssignmentsAndTeamsViewModel TasksAndTeamsVM { get; }

    private readonly Random _rng = new();
    private List<Student> _activeStudents = new();
    private HashSet<Guid> _lastSelectedIds = new();

    [ObservableProperty] private ObservableCollection<GroupSourceOption> _groupSources = new();
    [ObservableProperty] private GroupSourceOption? _selectedWheelSource;

    // 0 = Одиночный, 1 = Множественный, 2 = Случайная очерёдность
    [ObservableProperty] private int _selectedModeIndex;
    [ObservableProperty] private int _multipleCount = 2;

    [ObservableProperty] private bool _isSpinning;
    [ObservableProperty] private bool _isFastMode;
    [ObservableProperty] private bool _preventRepeats;
    [ObservableProperty] private bool _useAdaptiveMode;

    [ObservableProperty] private string _winnerAnnouncement = "Выберите группу и нажмите «Запустить»";
    [ObservableProperty] private ObservableCollection<WheelSegment> _wheelSegments = new();
    [ObservableProperty] private ObservableCollection<string> _batchResultList = new();
    [ObservableProperty] private string _historyFilter = string.Empty;
    [ObservableProperty] private ObservableCollection<HistoryRecord> _filteredHistory = new();

    private static readonly Color[] Palette =
    {
        Color.Parse("#3B82F6"), Color.Parse("#10B981"), Color.Parse("#F59E0B"),
        Color.Parse("#8B5CF6"), Color.Parse("#EC4899"), Color.Parse("#14B8A6")
    };

    public MainWindowViewModel(AppStateService appState, string? startupError = null)
    {
        AppState = appState;
        GroupsVM = new GroupsViewModel(appState);
        TasksAndTeamsVM = new AssignmentsAndTeamsViewModel(appState);

        if (!string.IsNullOrEmpty(startupError))
            WinnerAnnouncement = $"Внимание: {startupError}";

        AppState.StateChanged += RefreshAll;
        AppState.History.CollectionChanged += (_, _) => RefreshHistory();

        RefreshAll();
        RefreshHistory();
    }

    partial void OnSelectedWheelSourceChanged(GroupSourceOption? value)
    {
        _lastSelectedIds.Clear();
        RefreshWheelCandidates();
    }

    partial void OnUseAdaptiveModeChanged(bool value) => RebuildWheel();
    partial void OnHistoryFilterChanged(string value) => RefreshHistory();

    public void RefreshAll()
    {
        var prevId = SelectedWheelSource?.Id;
        GroupSources = new ObservableCollection<GroupSourceOption>(AppState.GetAllGroupSources());
        SelectedWheelSource = GroupSources.FirstOrDefault(x => x.Id == prevId) ?? GroupSources.FirstOrDefault();

        RefreshWheelCandidates();
        TasksAndTeamsVM.RefreshSources();
    }

    public void RefreshWheelCandidates()
    {
        _activeStudents = AppState.GetAvailableStudents(SelectedWheelSource);
        RebuildWheel();
        SpinCommand.NotifyCanExecuteChanged();
    }

    private void RebuildWheel()
    {
        var segments = new ObservableCollection<WheelSegment>();
        for (int i = 0; i < _activeStudents.Count; i++)
        {
            var s = _activeStudents[i];
            segments.Add(new WheelSegment(s.Id, s.ShortName, UseAdaptiveMode ? s.Weight : 1.0, Palette[i % Palette.Length]));
        }
        WheelSegments = segments;
    }

    public void RefreshHistory()
    {
        FilteredHistory.Clear();
        var q = HistoryFilter.Trim().ToLowerInvariant();
        foreach (var h in AppState.History.Where(x =>
                     string.IsNullOrEmpty(q) ||
                     x.GroupName.ToLowerInvariant().Contains(q) ||
                     x.ResultSummary.ToLowerInvariant().Contains(q) ||
                     x.OperationType.ToLowerInvariant().Contains(q)))
        {
            FilteredHistory.Add(h);
        }
    }

    [RelayCommand]
    private async Task ClearHistoryAsync()
    {
        AppState.History.Clear();
        await AppState.SaveAllAsync();
    }

    [RelayCommand(CanExecute = nameof(CanSpin))]
    private async Task SpinAsync(RouletteWheelControl? wheel)
    {
        RefreshWheelCandidates();
        if (_activeStudents.Count == 0 || SelectedWheelSource == null)
        {
            WinnerAnnouncement = "В выбранной группе нет присутствующих студентов.";
            return;
        }

        IsSpinning = true;
        SpinCommand.NotifyCanExecuteChanged();
        BatchResultList.Clear();

        try
        {
            ISelectionStrategy strategy = UseAdaptiveMode
                ? new AdaptiveSelectionStrategy()
                : new UniformSelectionStrategy();

            if (SelectedModeIndex == 0) // Одиночный
            {
                var candidates = PreventRepeats
                    ? _activeStudents.Where(s => !_lastSelectedIds.Contains(s.Id)).ToList()
                    : _activeStudents;

                if (candidates.Count == 0) { WinnerAnnouncement = "Нет доступных кандидатов (запрет повторов)."; return; }

                var winner = strategy.SelectOne(candidates, _rng);
                if (!IsFastMode && wheel != null) await wheel.SpinToSegmentAsync(winner.Id, TimeSpan.FromSeconds(3.2));

                _lastSelectedIds = new HashSet<Guid> { winner.Id };
                strategy.UpdateWeights(_activeStudents, new[] { winner });

                WinnerAnnouncement = $"Выбран: {winner.FullName}";
                AddHistory("Одиночный выбор", strategy.Name, winner.FullName);
            }
            else if (SelectedModeIndex == 1) // Множественный
            {
                var pool = PreventRepeats
                    ? _activeStudents.Where(s => !_lastSelectedIds.Contains(s.Id)).ToList()
                    : _activeStudents.ToList();

                if (MultipleCount <= 0 || MultipleCount > pool.Count)
                {
                    WinnerAnnouncement = $"Ошибка: доступно только {pool.Count} чел.";
                    return;
                }

                var chosen = new List<Student>();
                for (int i = 0; i < MultipleCount; i++)
                {
                    var next = strategy.SelectOne(pool, _rng);
                    chosen.Add(next);
                    pool.Remove(next);
                }

                if (!IsFastMode && wheel != null) await wheel.SpinToSegmentAsync(chosen[^1].Id, TimeSpan.FromSeconds(2.5));

                _lastSelectedIds = chosen.Select(s => s.Id).ToHashSet();
                strategy.UpdateWeights(_activeStudents, chosen);

                for (int i = 0; i < chosen.Count; i++) BatchResultList.Add($"{i + 1}. {chosen[i].FullName}");
                WinnerAnnouncement = $"Выбрано: {chosen.Count} чел.";
                AddHistory($"Множественный ({chosen.Count})", strategy.Name, string.Join(", ", chosen.Select(s => s.ShortName)));
            }
            else // Случайная очерёдность
            {
                var pool = _activeStudents.ToList();
                var ordered = new List<Student>();
                while (pool.Count > 0)
                {
                    var next = strategy.SelectOne(pool, _rng);
                    ordered.Add(next);
                    pool.Remove(next);
                }

                for (int i = 0; i < ordered.Count; i++) BatchResultList.Add($"{i + 1}. {ordered[i].FullName}");
                WinnerAnnouncement = $"Очерёдность сформирована ({ordered.Count} чел.)";
                AddHistory("Случайная очерёдность", strategy.Name, string.Join(" → ", ordered.Select((s, idx) => $"{idx + 1}. {s.ShortName}")));
            }

            await AppState.SaveAllAsync();
            RebuildWheel();
        }
        finally
        {
            IsSpinning = false;
            SpinCommand.NotifyCanExecuteChanged();
        }
    }

    private void AddHistory(string op, string mode, string summary) =>
        AppState.History.Insert(0, new HistoryRecord
        {
            GroupName = SelectedWheelSource?.DisplayName ?? "",
            OperationType = op,
            SelectionMode = mode,
            ResultSummary = summary
        });

    private bool CanSpin() => !IsSpinning && _activeStudents.Count > 0;
}
