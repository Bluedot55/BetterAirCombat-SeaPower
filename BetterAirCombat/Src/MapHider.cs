using HarmonyLib;
using SeaPower.LiveMap;

namespace BetterAirCombat
{
    [HarmonyPatch(typeof(MapCamera), "LateUpdate")]
    public class MapHider
    {

        public static bool Prefix()
        {
            return true;
        }
    }
}