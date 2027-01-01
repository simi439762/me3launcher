using System.Collections.Generic;
using System.Linq;

namespace Me3Launcher.Models;

public record GameDefinition(string Id, string DisplayName, string SteamAppId)
{
    public static IReadOnlyList<GameDefinition> SupportedGames { get; } = new List<GameDefinition>
    {
        new("eldenring", "ELDEN RING", "1245620"),
        new("nightreign", "ELDEN RING NIGHTREIGN", "2622380"),
        new("sekiro", "SEKIRO: SHADOWS DIE TWICE", "814380"),
        new("armoredcore6", "ARMORED CORE VI FIRES OF RUBICON", "1888160"),
        new("darksouls3", "DARK SOULS III", "374320")
    };

    public static GameDefinition GetById(string id) =>
        SupportedGames.FirstOrDefault(g => g.Id == id) ?? SupportedGames[0];
}
