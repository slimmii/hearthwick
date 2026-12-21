// The other players on the map and the minimap (UI/MapFeature.cs, UI/Minimap.cs): a little figure in their clothes'
// colour where they are, a tick the way they face, and their name. Where they are is what their state says (far-off
// players come once a second, Net/Shared/GameServer.cs SendStates), so nothing new is sent or saved. The dedicated
// host's own player is never one of them: the server never tells of it.
using System.Collections.Generic;
using Hearthwick.Core;
using Hearthwick.UI;

namespace Hearthwick.Net
{
    public sealed partial class NetFeature : IMapMarks
    {
        /// <summary>The map mark's id of a player (MapFeature.Show rings it).</summary>
        public static string MarkOf(int id) => $"player:{id}";

        public IEnumerable<MapMark> MapMarks(GameWorld w)
        {
            if (!Online) yield break;
            foreach (var r in remotes.Values)
            {
                if (!r.HasState || !r.Present || r.Look == null) continue;
                yield return new MapMark(r.GlobalPosition, r.PlayerName, MarkOf(r.Id), MapSign.Player, Yaw: r.Rig.Rotation.Y, Tint: r.Look.OutfitC);
            }
        }
    }
}
