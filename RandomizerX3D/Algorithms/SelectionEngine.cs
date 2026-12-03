using System;
using System.Collections.Generic;
using System.Linq;
using RandomizerX3D.Models;

namespace RandomizerX3D.Algorithms;

public interface ISelectionStrategy
{
    string Name { get; }
    Student SelectOne(IReadOnlyList<Student> candidates, Random rng);
    void UpdateWeights(IReadOnlyList<Student> allAvailable, IReadOnlyList<Student> selected);
}

public class UniformSelectionStrategy : ISelectionStrategy
{
    public string Name => "Равномерный";
    public Student SelectOne(IReadOnlyList<Student> candidates, Random rng) => candidates[rng.Next(candidates.Count)];
    public void UpdateWeights(IReadOnlyList<Student> allAvailable, IReadOnlyList<Student> selected) { }
}

public class AdaptiveSelectionStrategy : ISelectionStrategy
{
    public string Name => "Адаптивный";
    public Student SelectOne(IReadOnlyList<Student> candidates, Random rng)
    {
        double total = candidates.Sum(s => s.Weight);
        double roll = rng.NextDouble() * total;
        double acc = 0;
        foreach (var s in candidates)
        {
            acc += s.Weight;
            if (roll <= acc) return s;
        }
        return candidates[^1];
    }

    public void UpdateWeights(IReadOnlyList<Student> allAvailable, IReadOnlyList<Student> selected)
    {
        var ids = selected.Select(s => s.Id).ToHashSet();
        foreach (var s in allAvailable)
            s.Weight = ids.Contains(s.Id) ? Math.Max(0.05, s.Weight * 0.5) : s.Weight + 0.25;
    }
}

public class DistributionService
{
    private readonly Random _rng = new();

    public List<(Student Student, AssignmentItem Task)> DistributeAssignments(
        List<Student> students, List<AssignmentItem> tasks, bool allowRepeats)
    {
        if (!allowRepeats && tasks.Count < students.Count)
            throw new InvalidOperationException($"Недостаточно заданий ({tasks.Count}) для {students.Count} студентов.");

        var shuffledStudents = students.OrderBy(_ => _rng.Next()).ToList();
        var pool = new List<AssignmentItem>();

        if (!allowRepeats)
        {
            pool.AddRange(tasks.OrderBy(_ => _rng.Next()));
        }
        else
        {
            while (pool.Count < shuffledStudents.Count)
                pool.AddRange(tasks.OrderBy(_ => _rng.Next()));
        }

        return shuffledStudents.Select((st, i) => (st, pool[i])).ToList();
    }

    public List<List<Student>> FormTeams(List<Student> students, int value, bool byMaxTeamSize)
    {
        int teamCount = byMaxTeamSize
            ? (int)Math.Ceiling((double)students.Count / value)
            : value;

        if (teamCount <= 0 || teamCount > students.Count)
            throw new InvalidOperationException("Некорректные параметры формирования команд.");

        var shuffled = students.OrderBy(_ => _rng.Next()).ToList();
        var teams = Enumerable.Range(0, teamCount).Select(_ => new List<Student>()).ToList();

        for (int i = 0; i < shuffled.Count; i++)
            teams[i % teamCount].Add(shuffled[i]);

        return teams;
    }
}
