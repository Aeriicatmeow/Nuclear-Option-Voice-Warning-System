using BepInEx.Configuration;
using BepInEx.Logging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements.Collections;

namespace NuclearOptionVWS
{
    //temporary class. While it will remain in the source code for archiving sake, i will most likely disable it.
    internal static class Unit_AAThreat_Ripper
    {
        private static List<string> UnitTypeName;
        private static List<string> UnitCodes;
        private static List<float> AAThreat;
        private static bool Initialised = false;
        public static void Initialise()
        {
            UnitTypeName = new List<string>();
            UnitCodes = new List<string>();
            AAThreat = new List<float>();
            Initialised = true;
        }
        public static void ConsiderUnitForList(Unit unit)
        {
            try
            {
                if (Initialised & unit.NetId != 0)
                {
                    if (!UnitTypeName.Contains(unit.definition.unitName) & unit.definition.typeIdentity.missile < 0.5)
                    {
                        string code;
                        if (unit.definition.typeIdentity.air > 0.5)
                        {
                            code = "AIRCRAFT";
                        }
                        else
                        {
                            code = unit.definition.code;
                        }
                        int Index = UnitCodes.IndexOf(code);
                        if (Index != -1)
                        {
                            UnitTypeName.Insert(Index, unit.definition.unitName);
                            UnitCodes.Insert(Index, code);
                            AAThreat.Insert(Index, HostileHazardConfig.GetAAThreat(unit));
                        }
                        else
                        {
                            UnitTypeName.Add(unit.definition.unitName);
                            UnitCodes.Add(code);
                            AAThreat.Add(HostileHazardConfig.GetAAThreat(unit));

                        }

                    }
                }
            }
            catch(Exception EXP)
            {
                Plugin.I.Log(BepInEx.Logging.LogLevel.Fatal, EXP);
            }
        }
        public static void DumpData(string Path)
        {
            if (Initialised)
            {
                string CurrentCode = "";
                string ReturnString = "";
                for (int i = 0; i < UnitTypeName.Count; i++)
                {
                    if (UnitCodes[i] != CurrentCode)
                    {
                        ReturnString += "["+UnitCodes[i] + "]\n";
                        CurrentCode = UnitCodes[i];
                    }
                    ReturnString += UnitTypeName[i] + " = " + AAThreat[i] +"\n";
                }

                File.WriteAllText(Path, ReturnString);
            }
        }
    }

    public static class DebugMode
    {
        private static Plugin BasePlugin;
        private static ConfigEntry<bool> ConfigEnabled;
        private static bool BoolEnabled = false;
        public static void Initialise(Plugin ExternalBasePlugin)
        {
            BasePlugin = ExternalBasePlugin;
            ConfigEnabled = BasePlugin.Config.Bind("General", "Debug Mode", false, "If enabled, mod will create larger debug logs in log output.log. This does cost some performance so only enable it to collect data before submitting a bug report.");
            if (ConfigEnabled.Value)
            {
                BasePlugin.Log(LogLevel.Info, "[DEBUG MODE ENABLED]");
                BoolEnabled = true;
            }
        }
        public static void OnUpdate()
        {
            if (ConfigEnabled.Value != BoolEnabled)
            {
                if (ConfigEnabled.Value)
                {
                    BasePlugin.Log(LogLevel.Info, "[DEBUG MODE ENABLED]");
                }
                else
                {
                    BasePlugin.Log(LogLevel.Info, "[DEBUG MODE DISABLED]");
                }
                BoolEnabled = ConfigEnabled.Value;
            }
        }
        public static void Log(LogLevel Loglevel, object Data, string CallingScript = "")
        {
            if (!ConfigEnabled.Value)
            {
                return;
            }
            BasePlugin.Log(Loglevel, "[DEBUG MODE+ |" + CallingScript + "@+" + Time.timeSinceLevelLoad + "| ]: " + Data);
            
        }

        public static void LogInfo(object Data, string CallingScript)
        {
            if (!ConfigEnabled.Value)
            {
                return;
            }
            Log(LogLevel.Info, Data,CallingScript);
        }
        public static void LogError(object Data, string CallingScript)
        {
            if (!ConfigEnabled.Value)
            {
                return;
            }
            Log(LogLevel.Error, Data, CallingScript);
        }
        public static void LogFatal(object Data, string CallingScript)
        {
            if (!ConfigEnabled.Value)
            {
                return;
            }
            Log(LogLevel.Fatal, Data, CallingScript);
        }
    }

    public static class DefaultJenniferAudio
    {
        private static ConfigEntry<string> CFG_AoAAudioConfig;
        private static ConfigEntry<string> CFG_ALTAudioConfig;
        private static ConfigEntry<string> CFG_FUELAudioConfig;
        public static bool PingedAltitude = false;
        private static float TimeOfLastWarnInternal = 0;
        public static void Initialise()
        {
            CFG_AoAAudioConfig = Plugin.I.GetInstructionHazardConfig().GetInstructionHazardDictionary().Get("AoA");
            CFG_ALTAudioConfig = Plugin.I.GetInstructionHazardConfig().GetInstructionHazardDictionary().Get("Altitude");
            CFG_FUELAudioConfig = Plugin.I.GetInstructionHazardConfig().GetInstructionHazardDictionary().Get("Check Fuel");
            


        }
        public static void ResetInternalTime()
        {
            TimeOfLastWarnInternal = 0;
        }
        public static AudioClip DefaultJenniferStall;
        public static AudioClip GetProposedJenniferStallReplacement() => Plugin.I.GetAudioHandler().Search(CFG_AoAAudioConfig.Value);

        public static AudioClip DefaultJenniferAltitude;
        public static AudioClip GetProposedJenniferALTReplacement() => Plugin.I.GetAudioHandler().Search(CFG_ALTAudioConfig.Value);
        public static AudioClip GetAudioClipDependentOnbase(Aircraft PlayerAircraft,bool TerrainWarningActive, float LastAudibleWarning, float Urgency)
        {
            bool flag = PlayerAircraft.speed > 20f & !PlayerAircraft.gearDeployed & PlayerAircraft.radarAlt < 1000f & PlayerAircraft.radarAlt > 1f;
            if (Urgency>0.2f & flag)
            {
                //Plugin.I.Log(LogLevel.Info,"FIRST");
                ConfigEntry<string>[] Warning = Plugin.I.GetInstructionHazardConfig().AssembleTerrainWarning(PlayerAircraft);

                //bool offCooldown = (Time.timeSinceLevelLoad - LastAudibleWarning > 14.9f && Urgency > 2f);
                //Plugin.I.Log(LogLevel.Info, offCooldown + " : " + Urgency + " : " + LastAudibleWarning + "/" + Time.timeSinceLevelLoad);
                //if (offCooldown & !PingedAltitude)
                //{
                //    PingedAltitude = true;
                //    Plugin.I.Log(LogLevel.Info, "branch 1");
                //    return Plugin.I.GetAudioHandler().Search(Warning[0].Value);
                //}
                //else if (PingedAltitude || ((Time.timeSinceLevelLoad-Time.deltaTime) < LastAudibleWarning & LastAudibleWarning < (Time.timeSinceLevelLoad+Time.deltaTime)))
                //{
                //    PingedAltitude = false;
                //    AudioClip a = Plugin.I.GetAudioHandler().Search(Warning[1].Value);
                //    Plugin.I.Log(LogLevel.Info, "branch 2");
                //    if (!offCooldown)
                //    {
                //        SoundManager.PlayInterfaceOneShot(a);//this is nessecary as by the time this is heard, the altitude warning will be on cooldown when this is issued
                //    }
                //    return a;
                //}
                AudioClip a = Plugin.I.GetAudioHandler().Search(Warning[0].Value);
                if (TimeOfLastWarnInternal != LastAudibleWarning)
                {
                    TimeOfLastWarnInternal = LastAudibleWarning;
                    PingedAltitude = true;
                }
                if (Time.timeSinceLevelLoad > TimeOfLastWarnInternal + a.length & PingedAltitude)
                {
                    SoundManager.PlayInterfaceOneShot(Plugin.I.GetAudioHandler().Search(Warning[1].Value));
                    PingedAltitude = false;
                }
                return a;


            }
            else
            {
                PingedAltitude = false;
            }
            return GetProposedJenniferALTReplacement();
        }

        public static AudioClip DefaultJenniferFuel;
        public static AudioClip GetProposedJenniferFUELReplacement() => Plugin.I.GetAudioHandler().Search(CFG_FUELAudioConfig.Value);

    }
}
