using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Me3Launcher.Models;
using Me3Launcher.Services;

namespace me3launcher.ViewModels;

public partial class InstanceEditViewModel : ObservableObject
{
    private readonly InstanceManager _instanceManager;
    private readonly List<ModItem> _removedMods = new();
    public ModInstance Instance { get; }

    public IReadOnlyList<GameDefinition> SupportedGames => GameDefinition.SupportedGames;

    [ObservableProperty]
    private string _name;

    [ObservableProperty]
    private GameDefinition _selectedGame;

    [ObservableProperty]
    private string _saveFile;

    [ObservableProperty]
    private bool _startOnline;

    public ObservableCollection<ModItem> Mods { get; } = new();

    [ObservableProperty]
    private ModItem? _selectedMod;

    public ObservableCollection<ModItem> AvailableSharedMods { get; } = new();

    [ObservableProperty]
    private ModItem? _selectedSharedModToAdd;

    public InstanceEditViewModel(ModInstance instance, InstanceManager instanceManager)
    {
        Instance = instance;
        _instanceManager = instanceManager;

        _name = instance.Name;
        _selectedGame = GameDefinition.GetById(instance.GameId);
        _saveFile = instance.SaveFile ?? string.Empty;
        _startOnline = instance.StartOnline;

        var ordered = instance.Mods
            .OrderByDescending(m => m.IsEnabled)
            .ThenBy(m => m.Priority)
            .ToList();

        foreach (var mod in ordered)
            Mods.Add(mod);

        RefreshSharedModsList();
    }

    public void RefreshSharedModsList()
    {
        AvailableSharedMods.Clear();
        foreach (var item in _instanceManager.GetSharedMods())
        {
            AvailableSharedMods.Add(item);
        }
        if (AvailableSharedMods.Count > 0)
            SelectedSharedModToAdd = AvailableSharedMods[0];
    }

    [RelayCommand]
    private void MovePriorityUp()
    {
        if (SelectedMod == null) return;
        var index = Mods.IndexOf(SelectedMod);
        if (index > 0)
        {
            Mods.Move(index, index - 1);
        }
    }

    [RelayCommand]
    private void MovePriorityDown()
    {
        if (SelectedMod == null) return;
        var index = Mods.IndexOf(SelectedMod);
        if (index >= 0 && index < Mods.Count - 1)
        {
            Mods.Move(index, index + 1);
        }
    }

    [RelayCommand]
    private void RemoveSelectedMod()
    {
        if (SelectedMod == null) return;
        _removedMods.Add(SelectedMod);
        Mods.Remove(SelectedMod);
    }

    [RelayCommand]
    private void AddFromSharedMod()
    {
        if (SelectedSharedModToAdd == null) return;
        var items = _instanceManager.CopySharedModToInstance(Instance, SelectedSharedModToAdd);
        foreach (var item in items)
        {
            _removedMods.RemoveAll(m => m.RelativePath == item.RelativePath);
            if (!Mods.Contains(item))
            {
                Mods.Add(item);
            }
            SelectedMod = item;
        }
    }

    public void ImportPaths(IEnumerable<string> paths)
    {
        foreach (var path in paths)
        {
            try
            {
                var items = _instanceManager.ImportLocalMod(Instance, path);
                foreach (var item in items)
                {
                    _removedMods.RemoveAll(m => m.RelativePath == item.RelativePath);
                    if (!Mods.Contains(item))
                    {
                        Mods.Add(item);
                    }
                }

                // .me3 同梱 ZIP を読み込んだ場合、画面上の入力欄にも自動反映する
                Name = Instance.Name;
                SelectedGame = GameDefinition.GetById(Instance.GameId);
                SaveFile = Instance.SaveFile ?? string.Empty;
                StartOnline = Instance.StartOnline;
            }
            catch { }
        }
    }

    public void SaveChanges()
    {
        foreach (var removed in _removedMods)
        {
            if (!Mods.Any(m => m.RelativePath == removed.RelativePath))
            {
                _instanceManager.DeleteInstanceModFiles(Instance.Id, removed);
            }
        }
        _removedMods.Clear();

        var rawName = string.IsNullOrWhiteSpace(Name) ? "NewInstance" : Name.Trim();
        if (rawName.Equals("NewInstance", StringComparison.OrdinalIgnoreCase))
        {
            rawName = _instanceManager.GenerateUniqueInstanceName("NewInstance", Instance.Id);
        }
        Instance.Name = rawName;

        Instance.GameId = SelectedGame.Id;

        // セーブファイル名が空欄なら起動構成の名前をベースに自動生成（重複時は連番）
        Instance.SaveFile = _instanceManager.GenerateUniqueSaveFileName(SaveFile, Instance.Name, Instance.Id);
        Instance.StartOnline = StartOnline;

        Instance.Mods.Clear();
        for (int i = 0; i < Mods.Count; i++)
        {
            Mods[i].Priority = i;
            Instance.Mods.Add(Mods[i]);
        }

        _instanceManager.SaveInstance(Instance);
    }
}
