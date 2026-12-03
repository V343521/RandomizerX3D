using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input.Platform;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RandomizerX3D.Algorithms;
using RandomizerX3D.Models;
using RandomizerX3D.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RandomizerX3D.ViewModels;

public record AssignmentResultRow(string StudentName, string TaskTitle);
public record TeamResultRow(string TeamName, string MembersText);

public partial class AssignmentsAndTeamsViewModel : ObservableObject
{
    public AppStateService AppState { get; }
    private readonly DistributionService _distributor = new();

    [ObservableProperty] private ObservableCollection<GroupSourceOption> _groupSources = new();
    [ObservableProperty] private GroupSourceOption? _selectedSource;

    // Задания
    [ObservableProperty] private AssignmentSet? _selectedSet;
    [ObservableProperty] private string _newSetName = string.Empty;
    [ObservableProperty] private string _newTaskTitle = string.Empty;
    [ObservableProperty] private int _generateVariantsCount = 10;
    [ObservableProperty] private bool _allowRepeats;
    [ObservableProperty] private string _assignmentStatus = string.Empty;
    public ObservableCollection<AssignmentResultRow> AssignmentResults { get; } = new();

    // Команды
    [ObservableProperty] private int _teamParameterValue = 2;
    [ObservableProperty] private bool _byMaxTeamSize;
    [ObservableProperty] private string _newSavedTempGroupName = string.Empty;
    [ObservableProperty] private string _teamStatus = string.Empty;
    public ObservableCollection<TeamResultRow> TeamResults { get; } = new();
    private List<List<Student>> _lastFormedTeams = new();

    public AssignmentsAndTeamsViewModel(AppStateService appState)
    {
        AppState = appState;
        RefreshSources();
        SelectedSet = AppState.AssignmentSets.FirstOrDefault();
    }

    public void RefreshSources()
    {
        var prevId = SelectedSource?.Id;
        GroupSources = new ObservableCollection<GroupSourceOption>(AppState.GetAllGroupSources());
        SelectedSource = GroupSources.FirstOrDefault(x => x.Id == prevId) ?? GroupSources.FirstOrDefault();
    }

    [RelayCommand]
    private async Task AddSetAsync()
    {
        if (string.IsNullOrWhiteSpace(NewSetName)) return;
        var set = new AssignmentSet { Name = NewSetName.Trim() };
        AppState.AssignmentSets.Add(set);
        SelectedSet = set;
        NewSetName = string.Empty;
        await AppState.SaveAllAsync();
    }

    [RelayCommand]
    private async Task AddTaskAsync()
    {
        if (SelectedSet == null || string.IsNullOrWhiteSpace(NewTaskTitle)) return;
        SelectedSet.Items.Add(new AssignmentItem { Title = NewTaskTitle.Trim() });
        NewTaskTitle = string.Empty;
        var temp = SelectedSet; SelectedSet = null; SelectedSet = temp; // Обновление UI
        await AppState.SaveAllAsync();
    }

    [RelayCommand]
    private async Task GenerateVariantsAsync()
    {
        if (SelectedSet == null || GenerateVariantsCount <= 0) return;
        for (int i = 1; i <= GenerateVariantsCount; i++)
            SelectedSet.Items.Add(new AssignmentItem { Title = $"Вариант № {i}" });

        var temp = SelectedSet; SelectedSet = null; SelectedSet = temp;
        await AppState.SaveAllAsync();
    }

    [RelayCommand]
    private async Task DistributeAssignmentsAsync()
    {
        AssignmentResults.Clear();
        var students = AppState.GetAvailableStudents(SelectedSource);
        if (students.Count == 0 || SelectedSet == null || SelectedSet.Items.Count == 0)
        {
            AssignmentStatus = "Ошибка: выберите группу с присутствующими студентами и непустой набор заданий.";
            return;
        }

        try
        {
            var pairs = _distributor.DistributeAssignments(students, SelectedSet.Items, AllowRepeats);
            foreach (var (st, task) in pairs)
                AssignmentResults.Add(new AssignmentResultRow(st.FullName, task.Title));

            AssignmentStatus = $"Распределено заданий: {pairs.Count}";
            AppState.History.Insert(0, new HistoryRecord
            {
                GroupName = SelectedSource!.DisplayName,
                OperationType = $"Распределение ({SelectedSet.Name})",
                SelectionMode = AllowRepeats ? "С повторами" : "Уникальные",
                ResultSummary = string.Join("; ", pairs.Select(p => $"{p.Student.ShortName} — {p.Task.Title}"))
            });
            await AppState.SaveAllAsync();
        }
        catch (Exception ex)
        {
            AssignmentStatus = ex.Message;
        }
    }

    [RelayCommand]
    private async Task CopyAssignmentsToClipboardAsync()
    {
        if (AssignmentResults.Count == 0) return;
        var sb = new StringBuilder();
        foreach (var r in AssignmentResults) sb.AppendLine($"{r.StudentName} — {r.TaskTitle}");
        var topLevel = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
        if (topLevel?.Clipboard != null)
            await topLevel.Clipboard.SetTextAsync(sb.ToString());
        AssignmentStatus = "Скопировано в буфер обмена.";
    }

    [RelayCommand]
    private async Task BuildTeamsAsync()
    {
        TeamResults.Clear();
        var students = AppState.GetAvailableStudents(SelectedSource);
        if (students.Count == 0)
        {
            TeamStatus = "В выбранной группе нет присутствующих студентов.";
            return;
        }

        try
        {
            _lastFormedTeams = _distributor.FormTeams(students, TeamParameterValue, ByMaxTeamSize);
            for (int i = 0; i < _lastFormedTeams.Count; i++)
            {
                var names = string.Join(", ", _lastFormedTeams[i].Select(s => s.FullName));
                TeamResults.Add(new TeamResultRow($"Команда {i + 1} ({_lastFormedTeams[i].Count} чел.)", names));
            }

            TeamStatus = $"Сформировано команд: {_lastFormedTeams.Count}";
            AppState.History.Insert(0, new HistoryRecord
            {
                GroupName = SelectedSource!.DisplayName,
                OperationType = "Формирование команд",
                SelectionMode = ByMaxTeamSize ? $"По макс. размеру ({TeamParameterValue})" : $"На {TeamParameterValue} команд",
                ResultSummary = string.Join(" | ", TeamResults.Select(t => $"{t.TeamName}: {t.MembersText}"))
            });
            await AppState.SaveAllAsync();
        }
        catch (Exception ex)
        {
            TeamStatus = ex.Message;
        }
    }

    [RelayCommand]
    private async Task SaveTeamsAsTempGroupsAsync()
    {
        if (_lastFormedTeams.Count == 0) return;
        var prefix = string.IsNullOrWhiteSpace(NewSavedTempGroupName) ? "Команда" : NewSavedTempGroupName.Trim();

        for (int i = 0; i < _lastFormedTeams.Count; i++)
        {
            AppState.TemporaryGroups.Add(new TemporaryGroup
            {
                Name = $"{prefix} #{i + 1}",
                StudentIds = _lastFormedTeams[i].Select(s => s.Id).ToList()
            });
        }
        TeamStatus = "Команды сохранены во вкладку «Временные группы».";
        await AppState.SaveAllAsync();
    }
}
