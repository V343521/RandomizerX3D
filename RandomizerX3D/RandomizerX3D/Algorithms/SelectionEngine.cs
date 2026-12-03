using System;
using System.Collections.Generic;
using System.Linq;
using RandomizerX3D.Models;

namespace RandomizerX3D.Algorithms;

public interface ISelectionStrategy
{
    string Name { get; }
    Student SelectOne(IReadOnlyList<Student> candidates, Random rng);
    void UpdateWeightsAfterSelection(IReadOnlyList<Student> allAvailable, IReadOnlyList<Student> selected);
}

// 1. Равномерный выбор
public class UniformSelectionStrategy : ISelectionStrategy
{
    public string Name => "Равномерный";

    public Student SelectOne(IReadOnlyList<Student> candidates, Random rng)
    {
        int index = rng.Next(candidates.Count);
        return candidates[index];
    }

    public void UpdateWeightsAfterSelection(IReadOnlyList<Student> allAvailable, IReadOnlyList<Student> selected)
    {
        // Веса не меняются
    }
}

// 2. Адаптивный выбор с пересчётом весов
public class AdaptiveSelectionStrategy : ISelectionStrategy
{
    public string Name => "Адаптивный";
    private const double PenaltyFactor = 0.5; // Уменьшение веса выбранного
    private const double BonusStep = 0.25;    // Прибавка невыбранным
    private const double MinWeight = 0.05;

    public Student SelectOne(IReadOnlyList<Student> candidates, Random rng)
    {
        double totalWeight = candidates.Sum(s => s.Weight);
        double roll = rng.NextDouble() * totalWeight;
        double cumulative = 0;

        foreach (var student in candidates)
        {
            cumulative += student.Weight;
            if (roll <= cumulative)
                return student;
        }
        return candidates[^1];
    }

    public void UpdateWeightsAfterSelection(IReadOnlyList<Student> allAvailable, IReadOnlyList<Student> selected)
    {
        var selectedIds = selected.Select(s => s.Id).ToHashSet();

        foreach (var student in allAvailable)
        {
            if (selectedIds.Contains(student.Id))
                student.Weight = Math.Max(MinWeight, student.Weight * PenaltyFactor);
            else
                student.Weight += BonusStep;
        }
    }
}

// Сервис выполнения операций
public class DistributionService
{
    private readonly Random _rng = new();

    // Распределение заданий (с повторениями или без)
    public Dictionary<Student, AssignmentItem> DistributeAssignments(
        List<Student> students, List<AssignmentItem> assignments, bool allowRepeats)
    {
        if (!allowRepeats && assignments.Count < students.Count)
            throw new InvalidOperationException("Недостаточно уникальных заданий для всех студентов.");

        var shuffledStudents = students.OrderBy(_ => _rng.Next()).ToList();
        var result = new Dictionary<Student, AssignmentItem>();

        if (!allowRepeats)
        {
            var shuffledTasks = assignments.OrderBy(_ => _rng.Next()).ToList();
            for (int i = 0; i < shuffledStudents.Count; i++)
                result[shuffledStudents[i]] = shuffledTasks[i];
        }
        else
        {
            // Равномерное распределение с повторами (разница не более 1)
            var pool = new List<AssignmentItem>();
            while (pool.Count < shuffledStudents.Count)
                pool.AddRange(assignments.OrderBy(_ => _rng.Next()));

            for (int i = 0; i < shuffledStudents.Count; i++)
                result[shuffledStudents[i]] = pool[i];
        }

        return result;
    }

    // Формирование команд (разница размеров <= 1)
    public List<List<Student>> FormTeamsByCount(List<Student> students, int teamCount)
    {
        if (teamCount <= 0 || teamCount > students.Count)
            throw new ArgumentException("Некорректное количество команд.");

        var shuffled = students.OrderBy(_ => _rng.Next()).ToList();
        var teams = Enumerable.Range(0, teamCount).Select(_ => new List<Student>()).ToList();

        for (int i = 0; i < shuffled.Count; i++)
            teams[i % teamCount].Add(shuffled[i]);

        return teams;
    }
}
