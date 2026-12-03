using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RandomizerX3D.Models;
using RandomizerX3D.Services;
using RandomizerX3D.Views;

namespace RandomizerX3D.ViewModels;

public partial class GroupsViewModel : ObservableObject
{
    private readonly AppStateService _appState;

    [ObservableProperty] private AcademicGroup? _selectedGroup;
    [ObservableProperty] private bool _isEditMode; // Режим защиты от редактирования (п. 3.3 ТЗ)

    public GroupsViewModel(AppStateService appState)
    {
        _appState = appState;
    }

    // Команда привязывается к кнопке "Удалить" напротив каждого студента
    [RelayCommand]
    private async Task DeleteStudentAsync(Student? student)
    {
        // Проверяем, что студент и группа выбраны, а режим редактирования включен
        if (student == null || SelectedGroup == null || !IsEditMode)
            return;

        // Получаем ссылку на главное окно приложения
        var mainWindow = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
        if (mainWindow == null)
            return;

        // 👇 ВАШ КОД ВСТАВЛЯЕТСЯ СЮДА 👇
        var dialog = new ConfirmDialog(
            $"Вы действительно хотите удалить студента {student.FullName} из учебной группы {SelectedGroup.Name}?");

        bool confirmed = await dialog.ShowDialog<bool>(mainWindow);

        if (confirmed)
        {
            await _appState.DeleteStudentAsync(student);
        }
    }
}
