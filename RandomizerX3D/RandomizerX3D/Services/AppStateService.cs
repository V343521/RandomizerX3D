using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using RandomizerX3D.Models;

namespace RandomizerX3D.Services;

public class AppStateService
{
    private readonly JsonStorageService _storage = new();

    public ObservableCollection<AcademicGroup> AcademicGroups { get; } = new();
    public ObservableCollection<Student> Students { get; } = new();
    public ObservableCollection<TemporaryGroup> TemporaryGroups { get; } = new();
    public ObservableCollection<AssignmentSet> AssignmentSets { get; } = new();
    public ObservableCollection<HistoryRecord> History { get; } = new();

    // Состояния студентов в текущей учебной сессии (п. 5 ТЗ)
    // Ключ: ID студента. Если студента нет в словаре — он Available.
    public Dictionary<Guid, StudentSessionState> SessionStates { get; } = new();

    public StudentSessionState GetStudentState(Guid studentId) =>
        SessionStates.TryGetValue(studentId, out var state) ? state : StudentSessionState.Available;

    public void SetStudentState(Guid studentId, StudentSessionState state) =>
        SessionStates[studentId] = state;

    public async Task<List<string>> LoadAllAsync()
    {
        var errors = new List<string>();

        var (groups, err1) = await _storage.LoadAsync<List<AcademicGroup>>("academic_groups.json");
        var (students, err2) = await _storage.LoadAsync<List<Student>>("students.json");
        var (tempGroups, err3) = await _storage.LoadAsync<List<TemporaryGroup>>("temporary_groups.json");
        var (assignments, err4) = await _storage.LoadAsync<List<AssignmentSet>>("assignments.json");
        var (history, err5) = await _storage.LoadAsync<List<HistoryRecord>>("history.json");

        foreach (var e in new[] { err1, err2, err3, err4, err5 }.Where(x => x != null))
            errors.Add(e!);

        AcademicGroups.Clear(); foreach (var g in groups) AcademicGroups.Add(g);
        Students.Clear(); foreach (var s in students) Students.Add(s);
        TemporaryGroups.Clear(); foreach (var tg in tempGroups) TemporaryGroups.Add(tg);
        AssignmentSets.Clear(); foreach (var a in assignments) AssignmentSets.Add(a);
        History.Clear(); foreach (var h in history) History.Add(h);

        return errors;
    }

    public async Task SaveAllAsync()
    {
        await _storage.SaveAsync("academic_groups.json", AcademicGroups);
        await _storage.SaveAsync("students.json", Students);
        await _storage.SaveAsync("temporary_groups.json", TemporaryGroups);
        await _storage.SaveAsync("assignments.json", AssignmentSets);
        await _storage.SaveAsync("history.json", History);
    }

    // Безопасное удаление студента (п. 14 ТЗ — очистка ссылок во временных группах)
    public async Task DeleteStudentAsync(Student student)
    {
        Students.Remove(student);
        SessionStates.Remove(student.Id);

        foreach (var tempGroup in TemporaryGroups)
            tempGroup.StudentIds.Remove(student.Id);

        await SaveAllAsync();
    }

    // Безопасное удаление учебной группы
    public async Task DeleteAcademicGroupAsync(AcademicGroup group)
    {
        var groupStudents = Students.Where(s => s.AcademicGroupId == group.Id).ToList();
        foreach (var st in groupStudents)
            await DeleteStudentAsync(st);

        AcademicGroups.Remove(group);
        await SaveAllAsync();
    }
}
