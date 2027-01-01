using Me3Launcher.Models;
using Me3Launcher.Services;

namespace me3launcher.ViewModels;

public class InstanceCardViewModel
{
    public ModInstance Instance { get; }
    public string Name => Instance.Name;
    public string GameDisplayName => GameDefinition.GetById(Instance.GameId).DisplayName;
    public string ModCountText => LocalizationService.Instance.Format(
        "CardModCount",
        Instance.Mods.FindAll(m => m.IsEnabled).Count,
        Instance.Mods.Count);

    public InstanceCardViewModel(ModInstance instance)
    {
        Instance = instance;
    }
}
