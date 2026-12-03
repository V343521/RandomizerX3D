using System;
using System.Collections.Generic;

namespace RandomizerX3D.Models;

public enum StudentSessionState
{
    Available,
    Absent,
    TemporarilyExcluded
}

public class Student
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string LastName { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public Guid AcademicGroupId { get; set; }
    public double Weight { get; set; } = 1.0;

    public string FullName => $"{LastName} {FirstName} {MiddleName}".Trim();
    public string ShortName => string.IsNullOrWhiteSpace(FirstName)
        ? LastName
        : $"{LastName} {FirstName[0]}." + (string.IsNullOrWhiteSpace(MiddleName) ? "" : $"{MiddleName[0]}.");
}

public class AcademicGroup
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
}

public class TemporaryGroup
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public List<Guid> StudentIds { get; set; } = new();
}

public class AssignmentItem
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class AssignmentSet
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public List<AssignmentItem> Items { get; set; } = new();
}

public class HistoryRecord
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.Now;
    public string GroupName { get; init; } = string.Empty;
    public string OperationType { get; init; } = string.Empty;
    public string SelectionMode { get; init; } = string.Empty;
    public string ResultSummary { get; init; } = string.Empty;
    public string FormattedDate => Timestamp.ToString("dd.MM.yyyy HH:mm:ss");
}

// Универсальный источник группы для рулетки, заданий и команд
public record GroupSourceOption(Guid Id, string DisplayName, bool IsTemporary);
