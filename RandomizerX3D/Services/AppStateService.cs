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
    public Dictionary<Guid, StudentSessionState> SessionStates { get; } = new();

    public event Action? StateChanged;
    public void NotifyStateChanged() => StateChanged?.Invoke();

    public StudentSessionState GetStudentState(Guid id) =>
        SessionStates.TryGetValue(id, out var st) ? st : StudentSessionState.Available;

    public void SetStudentState(Guid id, StudentSessionState st)
    {
        SessionStates[id] = st;
        NotifyStateChanged();
    }

    public List<GroupSourceOption> GetAllGroupSources()
    {
        var list = new List<GroupSourceOption>();
        list.AddRange(AcademicGroups.Select(g => new GroupSourceOption(g.Id, $"[Учебная] {g.Name}", false)));
        list.AddRange(TemporaryGroups.Select(g => new GroupSourceOption(g.Id, $"[Временная] {g.Name}", true)));
        return list;
    }

    public List<Student> GetAvailableStudents(GroupSourceOption? source)
    {
        if (source == null) return new();

        IEnumerable<Student> raw = source.IsTemporary
            ? Students.Where(s => TemporaryGroups.FirstOrDefault(t => t.Id == source.Id)?.StudentIds.Contains(s.Id) == true)
            : Students.Where(s => s.AcademicGroupId == source.Id);

        return raw.Where(s => GetStudentState(s.Id) == StudentSessionState.Available)
                  .OrderBy(s => s.LastName)
                  .ToList();
    }

    public async Task<string?> LoadAllAsync()
    {
        var errors = new List<string>();
        var (g, e1) = await _storage.LoadAsync<List<AcademicGroup>>("academic_groups.json");
        var (s, e2) = await _storage.LoadAsync<List<Student>>("students.json");
        var (t, e3) = await _storage.LoadAsync<List<TemporaryGroup>>("temporary_groups.json");
        var (a, e4) = await _storage.LoadAsync<List<AssignmentSet>>("assignments.json");
        var (h, e5) = await _storage.LoadAsync<List<HistoryRecord>>("history.json");

        foreach (var e in new[] { e1, e2, e3, e4, e5 }.Where(x => x != null)) errors.Add(e!);

        AcademicGroups.Clear(); foreach (var item in g) AcademicGroups.Add(item);
        Students.Clear(); foreach (var item in s) Students.Add(item);
        TemporaryGroups.Clear(); foreach (var item in t) TemporaryGroups.Add(item);
        AssignmentSets.Clear(); foreach (var item in a) AssignmentSets.Add(item);
        History.Clear(); foreach (var item in h) History.Add(item);

        if (AcademicGroups.Count == 0 && errors.Count == 0)
        {
            var demo = new AcademicGroup { Name = "ИС-23" };
            AcademicGroups.Add(demo);
            Students.Add(new Student { LastName = "Иванов", FirstName = "Иван", AcademicGroupId = demo.Id });
            Students.Add(new Student { LastName = "Петрова", FirstName = "Анна", AcademicGroupId = demo.Id });
            Students.Add(new Student { LastName = "Сидоров", FirstName = "Максим", AcademicGroupId = demo.Id });
            Students.Add(new Student { LastName = "Смирнова", FirstName = "Елена", AcademicGroupId = demo.Id });
            await SaveAllAsync();
        }

        NotifyStateChanged();
        return errors.Count > 0 ? string.Join("\n", errors) : null;
    }

    public async Task SaveAllAsync()
    {
        await _storage.SaveAsync("academic_groups.json", AcademicGroups);
        await _storage.SaveAsync("students.json", Students);
        await _storage.SaveAsync("temporary_groups.json", TemporaryGroups);
        await _storage.SaveAsync("assignments.json", AssignmentSets);
        await _storage.SaveAsync("history.json", History);
        NotifyStateChanged();
    }

    public async Task DeleteStudentAsync(Student student)
    {
        Students.Remove(student);
        SessionStates.Remove(student.Id);
        foreach (var tg in TemporaryGroups) tg.StudentIds.Remove(student.Id);
        await SaveAllAsync();
    }

    public async Task DeleteAcademicGroupAsync(AcademicGroup group)
    {
        foreach (var s in Students.Where(x => x.AcademicGroupId == group.Id).ToList())
            await DeleteStudentAsync(s);
        AcademicGroups.Remove(group);
        await SaveAllAsync();
    }
}
