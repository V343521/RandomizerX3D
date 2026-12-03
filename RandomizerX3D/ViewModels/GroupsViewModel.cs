using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RandomizerX3D.Models;
using RandomizerX3D.Services;
using RandomizerX3D.Views;

namespace RandomizerX3D.ViewModels;

public partial class StudentRowViewModel : ObservableObject
{
    private readonly AppStateService _state;
    public Student Model { get; }
    [ObservableProperty] private bool _isAbsent;

    public StudentRowViewModel(Student model, AppStateService state)
    {
        Model = model;
        _state = state;
        _isAbsent = state.GetStudentState(model.Id) == StudentSessionState.Absent;
    }

    partial void OnIsAbsentChanged(bool value) =>
        _state.SetStudentState(Model.Id, value ? StudentSessionState.Absent : StudentSessionState.Available);
}

public partial class GroupsViewModel : ObservableObject
{
    public AppStateService AppState { get; }

    [ObservableProperty] private AcademicGroup? _selectedGroup;
    [ObservableProperty] private bool _isEditMode;
    [ObservableProperty] private string _searchQuery = string.Empty;
    [ObservableProperty] private string _newGroupName = string.Empty;
    [ObservableProperty] private string _newLastName = string.Empty;
    [ObservableProperty] private string _newFirstName = string.Empty;
    [ObservableProperty] private string _newMiddleName = string.Empty;

    // Временные группы
    [ObservableProperty] private TemporaryGroup? _selectedTempGroup;
    [ObservableProperty] private string _newTempGroupName = string.Empty;
    [ObservableProperty] private Student? _studentToAddToTemp;

    public ObservableCollection<StudentRowViewModel> FilteredStudents { get; } = new();
    public ObservableCollection<Student> TempGroupMembers { get; } = new();

    public GroupsViewModel(AppStateService appState)
    {
        AppState = appState;
        SelectedGroup = AppState.AcademicGroups.FirstOrDefault();
        SelectedTempGroup = AppState.TemporaryGroups.FirstOrDefault();
    }

    partial void OnSelectedGroupChanged(AcademicGroup? value) => RefreshStudentList();
    partial void OnSearchQueryChanged(string value) => RefreshStudentList();
    partial void OnSelectedTempGroupChanged(TemporaryGroup? value) => RefreshTempMembers();

    public void RefreshStudentList()
    {
        FilteredStudents.Clear();
        if (SelectedGroup == null) return;
        var q = SearchQuery.Trim().ToLowerInvariant();
        foreach (var s in AppState.Students
                     .Where(s => s.AcademicGroupId == SelectedGroup.Id)
                     .Where(s => string.IsNullOrEmpty(q) || s.FullName.ToLowerInvariant().Contains(q))
                     .OrderBy(s => s.LastName))
        {
            FilteredStudents.Add(new StudentRowViewModel(s, AppState));
        }
    }

    public void RefreshTempMembers()
    {
        TempGroupMembers.Clear();
        if (SelectedTempGroup == null) return;
        foreach (var id in SelectedTempGroup.StudentIds)
        {
            var st = AppState.Students.FirstOrDefault(s => s.Id == id);
            if (st != null) TempGroupMembers.Add(st);
        }
    }

    [RelayCommand]
    private async Task AddGroupAsync()
    {
        if (string.IsNullOrWhiteSpace(NewGroupName)) return;
        var g = new AcademicGroup { Name = NewGroupName.Trim() };
        AppState.AcademicGroups.Add(g);
        SelectedGroup = g;
        NewGroupName = string.Empty;
        await AppState.SaveAllAsync();
    }

    [RelayCommand]
    private async Task DeleteGroupAsync()
    {
        if (SelectedGroup == null || !IsEditMode) return;
        if (!await ConfirmAsync($"Удалить учебную группу «{SelectedGroup.Name}» и всех её студентов?")) return;
        await AppState.DeleteAcademicGroupAsync(SelectedGroup);
        SelectedGroup = AppState.AcademicGroups.FirstOrDefault();
    }

    [RelayCommand]
    private async Task AddStudentAsync()
    {
        if (SelectedGroup == null || !IsEditMode) return;
        if (string.IsNullOrWhiteSpace(NewLastName) || string.IsNullOrWhiteSpace(NewFirstName)) return;

        AppState.Students.Add(new Student
        {
            LastName = NewLastName.Trim(),
            FirstName = NewFirstName.Trim(),
            MiddleName = string.IsNullOrWhiteSpace(NewMiddleName) ? null : NewMiddleName.Trim(),
            AcademicGroupId = SelectedGroup.Id
        });
        NewLastName = NewFirstName = NewMiddleName = string.Empty;
        RefreshStudentList();
        await AppState.SaveAllAsync();
    }

    [RelayCommand]
    private async Task DeleteStudentAsync(StudentRowViewModel? row)
    {
        if (row == null || SelectedGroup == null || !IsEditMode) return;
        if (!await ConfirmAsync($"Удалить студента {row.Model.FullName}?")) return;
        await AppState.DeleteStudentAsync(row.Model);
        RefreshStudentList();
    }

    // Команды временных групп
    [RelayCommand]
    private async Task AddTempGroupAsync()
    {
        if (string.IsNullOrWhiteSpace(NewTempGroupName)) return;
        var tg = new TemporaryGroup { Name = NewTempGroupName.Trim() };
        AppState.TemporaryGroups.Add(tg);
        SelectedTempGroup = tg;
        NewTempGroupName = string.Empty;
        await AppState.SaveAllAsync();
    }

    [RelayCommand]
    private async Task DeleteTempGroupAsync()
    {
        if (SelectedTempGroup == null) return;
        if (!await ConfirmAsync($"Удалить временную группу «{SelectedTempGroup.Name}»?")) return;
        AppState.TemporaryGroups.Remove(SelectedTempGroup);
        SelectedTempGroup = AppState.TemporaryGroups.FirstOrDefault();
        await AppState.SaveAllAsync();
    }

    [RelayCommand]
    private async Task AddToTempGroupAsync()
    {
        if (SelectedTempGroup == null || StudentToAddToTemp == null) return;
        if (!SelectedTempGroup.StudentIds.Contains(StudentToAddToTemp.Id))
        {
            SelectedTempGroup.StudentIds.Add(StudentToAddToTemp.Id);
            RefreshTempMembers();
            await AppState.SaveAllAsync();
        }
    }

    [RelayCommand]
    private async Task RemoveFromTempGroupAsync(Student? student)
    {
        if (SelectedTempGroup == null || student == null) return;
        SelectedTempGroup.StudentIds.Remove(student.Id);
        RefreshTempMembers();
        await AppState.SaveAllAsync();
    }

    private static async Task<bool> ConfirmAsync(string msg)
    {
        var win = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
        return win != null && await new ConfirmDialog(msg).ShowDialog<bool>(win);
    }
}
