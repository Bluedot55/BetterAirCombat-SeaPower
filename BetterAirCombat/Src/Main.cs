using System;
using System.IO;
using System.Reflection;
using AnchorChain;
using HarmonyLib;
using SeaPower;
using UnityEngine;
namespace BetterAirCombat
{
    [ACPlugin("bluedotGithubPage", "betterAirCombat", "0.1.0")]
    public class Main : IAnchorChainMod
    {
        public void TriggerEntryPoint()
        {
            //IL_002d: Unknown result type (might be due to invalid IL or missing references)
            //IL_0033: Expected O, but got Unknown
            Debug.Log("Attempting to load better air combat");
            bool flag;
            try
            {

                flag = CheckModActive(GetOwnModID());
            }
            catch
            {
                Debug.Log("Error on Harmony.BetterAirCombat CheckActive; aborting Patch");
                flag = false;
            }

            if (flag)
            {
                var harmony = new Harmony("com.seapower.betteraircombat");
                try
                {
                    harmony.PatchAll();
                }
                catch (Exception message)
                {
                    Debug.LogError("Harmony.BetterAirCombat patch failed");
                    Debug.LogError(message);
                    return;
                }

                Debug.Log("Harmony.BetterAirCombat active");
            }
        }

        public static bool CheckModActive(string modID)
        {
            IniHandler iniHandler = Utils.openPersistentIniFile("", "usersettings.ini", logErrors: true, useCaching: false);
            int num = iniHandler.readValue("LoadOrder", "NumberOfModFiles", 0);
            for (int i = 1; i <= num; i++)
            {
                string[] array = iniHandler.readValue("LoadOrder", $"Mod{i}Directory", string.Empty).Split(new char[1] { ',' });
                string text = array[0].Trim();
                bool result = false;
                if (array.Length > 1)
                {
                    bool.TryParse(array[1], out result);
                }

                if (result && !string.IsNullOrEmpty(text) && string.Equals(text, modID))
                {
                    return true;
                }
            }

            return false;
        }

        public static string GetOwnModID()
        {
            string text = "StreamingAssets\\";
            string text2 = "1286220\\";
            string directoryName = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            int num = directoryName.IndexOf(text);
            string text3 = ((num != -1) ? directoryName.Substring(num + text.Length) : directoryName.Substring(directoryName.IndexOf(text2) + text2.Length));
            int num2 = text3.IndexOf("\\");
            return (num2 == -1) ? text3 : text3.Substring(0, num2);
        }
    }
}
