using BepInEx.Configuration;
using BepInEx.Logging;
using Lock_Shoot_Tone_Ping;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine.UIElements.Collections;
using UnityEngine;
using NuclearOption.Networking;
using System.Transactions;
using System.Runtime.CompilerServices;
using UnityEngine.UIElements;

namespace NuclearOptionVWS
{
    #region AudioStorage
    internal static class MiscData
    {
        public const int FirstStagePriority = Int16.MinValue;
        public const int SecondStagePriority = Int32.MinValue;
        public const string PriorityDescriptionText = "(Higher number = Higher Priority). A priority of 0 will result in the audio not being played at all";
        public static int[] DefaultUncalledRoughPosition = { int.MaxValue, int.MaxValue };
        public static int[] GetPriorityDropDownArray()
        {
            int[] PriorityDropDown = new int[10];
            for (int i = 0; i < PriorityDropDown.Length; i++)
            {
                PriorityDropDown[i] = i;
            }
            return PriorityDropDown;
        }
        public static string GetAudioNameProtected(ConfigEntry<string> HazardCFG)
        {
            if (HazardCFG != null)
            {
                return HazardCFG.Value;
            }
            else
            {
                return AudioHandler.NoAudio;
            }
        }
        public static double ApplyDistanceInclusivePriority(int BasePriority, float Distance)
        {
            return BasePriority + 0.9 * Math.Exp(-Distance / (1000 * 50));
        }
        public static double ApplyDistanceInclusivePriority(double Priority, float Distance)
        {
            return Math.Floor(Priority) + 0.9 * Math.Exp(-Distance / (1000 * 50));
        }
    }
    internal class BearingAudConfig
    {
        private ConfigEntry<string>[] Bearings;
        private ConfigEntry<string> High;
        private ConfigEntry<string> Low;
        private ConfigEntry<float> SignificantAngle;
        //[0] - 12 o'clock
        //[1] - 3 o'clock
        //[2] - 6 o'clock
        //[3] - 9 o'clock
        public BearingAudConfig(Plugin plugin, string[] ArrayOfAllAudio)
        {
            plugin.Log(LogLevel.Info, "Initialising bearing configs");
            Bearings = new ConfigEntry<string>[4];
            for (int i = 0; i < Bearings.Length; i++)
            {
                string TextDesc = "What sound do you want to be played to tell you that a Hazard is at " + (12 - i * 3) + " O'Clock Audio [" + GetLowerBearing(i) + "-" + GetUpperBearing(i) + "]";
                string Bearing = (12 - i * 3) + " OClock Audio";
                Bearings[i] = plugin.Config.Bind("Position Audio", Bearing, AudioHandler.NoAudio,
                    new ConfigDescription(TextDesc,
                    new AcceptableValueList<string>(ArrayOfAllAudio)));//Its this way more for sake of programming ease than anything else. Counterclockwise generally sucks but oh well
            }

            High = plugin.Config.Bind("Position Audio", "High Audio", AudioHandler.NoAudio,
                new ConfigDescription("What sound do you want to be played to tell you that a Hazard is more than [Significant Angle] degrees above your current aircraft angle", new AcceptableValueList<string>(ArrayOfAllAudio)));

            Low = plugin.Config.Bind("Position Audio", "Low Audio", AudioHandler.NoAudio,
            new ConfigDescription("What sound do you want to be played to tell you that a Hazard is more than [Significant Angle] degrees below your current aircraft angle ", new AcceptableValueList<string>(ArrayOfAllAudio)));

            SignificantAngle = plugin.Config.Bind("Position Audio", "Significant Angle", 10f, new ConfigDescription("the Angle of deviation from the chord line of your aircraft before the VWS considers an object to be high or low", new AcceptableValueRange<float>(5, 45)));
        }

        private static int GetUpperBearing(int i) => (i * 90 + 45 + 360) % 360;
        private static int GetLowerBearing(int i) => (i * 90 - 45 + 360) % 360;
        public static int GetIndex(int Bearing) => ((Bearing + 45) / 90) % 4;
        public static int GetIndex(Aircraft PlayerAircraft, Unit EnemyUnit)
        {
            return GetIndex((int)Math.Round(GetRelativeBearing(PlayerAircraft, EnemyUnit.GlobalPosition())));
        }
        public int GetAltitudeClass(Aircraft PlayerAircraft,Unit EnemyUnit, bool RelativeToCockpit = true)
        {
            double ChordAngleDeviation = GetRelativeAltitudeDifferenceAngle(PlayerAircraft, EnemyUnit.GlobalPosition(),RelativeToCockpit);
            if (Math.Abs(ChordAngleDeviation) >= SignificantAngle.Value)
            {
                if(ChordAngleDeviation < 0)
                {
                    return -1;
                }
                else
                {
                    return 1;
                }
            }
            else
            {
                return 0;
            }
        }
        public ConfigEntry<string>[] GetPositionAudioString(Aircraft Player, GlobalPosition EnemyPosition, bool RelativeToCockpit = true)
        {
            ConfigEntry<string>[] ReturnString;
            //GlobalPosition PlayerPosition = Player.GlobalPosition();
            //float dx = PlayerPosition.x - EnemyPosition.x;
            //float dy = PlayerPosition.y - EnemyPosition.y;
            //float dz = PlayerPosition.z - EnemyPosition.z;

            //float Distance = FastMath.Distance(EnemyPosition, PlayerPosition);

            ////Z is northways apparently...which isnt very intuative but oh well
            //double RelativeBearing = ((Math.Atan2(dx, dz) + 3 * Math.PI) % (2 * Math.PI) * 180 / Math.PI) - Player.rb.rotation.eulerAngles.y;
            //if(RelativeBearing < 0)
            //{
            //    RelativeBearing += 360;
            //}
            //double ChordAngleDeviation = ((Math.Atan2(dx, Distance) + 3 * Math.PI) % (2 * Math.PI) * 180 / Math.PI) - Player.rb.rotation.eulerAngles.x;//(Math.Atan2(dy, Distance) * 180 / Math.PI) - Player.rb.rotation.eulerAngles.x;
            double RelativeBearing = GetRelativeBearing(Player, EnemyPosition);
            double ChordAngleDeviation = GetRelativeAltitudeDifferenceAngle(Player, EnemyPosition, RelativeToCockpit);

            DebugMode.Log(LogLevel.Info, "ANGLE: "+ChordAngleDeviation, "GetPositionAudioString()");
            if (Math.Abs(ChordAngleDeviation) >= SignificantAngle.Value)
            {
                ReturnString = new ConfigEntry<string>[2];
                if (ChordAngleDeviation > 0)
                {
                    ReturnString[1] = High;
                }
                else
                {
                    ReturnString[1] = Low;
                }
            }
            else
            {
                ReturnString = new ConfigEntry<string>[1];
            }

            ReturnString[0] = Bearings[GetIndex((int)Math.Round(RelativeBearing))];

            return ReturnString;

        }

        public static float GetRelativeBearing(Aircraft Player, GlobalPosition EnemyPosition)
        {
            //This is the way base game NO does it so ill follow suit as the small discrepencies are annoying me
            Vector3 PlayerPos = new Vector3(Player.GlobalPosition().x, 0f, Player.GlobalPosition().z);
            Vector3 EnemyPos = new Vector3(EnemyPosition.x, 0f, EnemyPosition.z);
            Vector3 Difference = (EnemyPos - PlayerPos).normalized;

            Vector3 Forward = Player.transform.forward;

            float Angle = -Vector3.SignedAngle(Forward, Difference, Player.transform.up);
            if (Angle < 0)
            {
                Angle += 360;
            }
            return Angle;

        }

        public static float GetRelativeAltitudeDifferenceAngle(Aircraft Player, GlobalPosition EnemyPosition, bool RelativeToCockpit)
        {
            Vector3 PlayerPos = Player.GlobalPosition().AsVector3();
            Vector3 EnemyPos = EnemyPosition.AsVector3();



            if (RelativeToCockpit)
            {
                Vector3 Difference = (EnemyPos - PlayerPos).normalized;
                Vector3 up = Player.transform.up;

                float Angle = Vector3.Angle(up, Difference);

                return (Angle - 90) * -1;//this converts it to the format accepted by the mod
            }
            else
            {
                Vector3 Difference = (EnemyPos - PlayerPos);
                Vector3 HorizontalDifference = new Vector3(Difference.x, 0, Difference.z);
                double Angle = Math.Atan2(Difference.y, HorizontalDifference.magnitude) * 180f / Math.PI;
                DebugMode.Log(LogLevel.Info, Angle, "GetRelativeAltitudeDifferenceAngle()");
                return (float)Angle;
            }
        }
        public void AddToCFGDictionary(ref ExternalPackHandler EPH)
        {
            foreach (ConfigEntry<string> c in Bearings)
            {
                EPH.AddToDictionary(c);
            }
            EPH.AddToDictionary(Low);
            EPH.AddToDictionary(High);
        }
    }
    internal class HostileHazardConfig
    {
        public static Regex CRAMcheck = new Regex("CRAM");

        private ConfigEntry<string>[] HostileHazards;
        private ConfigEntry<int>[] Priority;
        public HostileHazardConfig(Plugin plugin, string[] ArrayOfAllAudio)
        {
            plugin.Log(LogLevel.Info, "Initialising hazard configs");

            const int GroundAirSplit = 5;
            string[] HazardNames =
            {
            "High Priotiy Misc Ground",//this includes naval units
            "Low Priority Misc Ground",
            "Manpads",
            "SPAAG",
            "SAM",
            "Air",
            "Missile"
            };
            int[] DefaultHazardPriority =
            {
                5,
                2,
                1,
                3,
                4,
                5,
                5,
            };
            int[] PriorityDropDown = MiscData.GetPriorityDropDownArray();
            HostileHazards = new ConfigEntry<string>[HazardNames.Length];
            Priority = new ConfigEntry<int>[HazardNames.Length + 1];
            string Category;
            for (int i = 0; i < HostileHazards.Length; i++)
            {
                //plugin.Log(LogLevel.Info, i+"/"+HazardNames.Length);
                if (i < GroundAirSplit)
                {
                    Category = "Ground Hazards";
                }
                else
                {
                    Category = "Air Hazards";
                }

                HostileHazards[i] = plugin.Config.Bind(Category, HazardNames[i], AudioHandler.NoAudio,
                    new ConfigDescription("What sound do you want to be played to alert you of a " + HazardNames[i] + " threat.", new AcceptableValueList<string>(ArrayOfAllAudio)));

                Priority[i] = plugin.Config.Bind(Category, HazardNames[i] + " Priority", DefaultHazardPriority[i],
                    new ConfigDescription("What priority do you want to assign " + HazardNames[i] + " hazards " + MiscData.PriorityDescriptionText, new AcceptableValueList<int>(PriorityDropDown)));

                if (HazardNames[i] == "Missile")
                {
                    int LockedPriority = DefaultHazardPriority[i];
                    if (LockedPriority < Priority.Length - 1)
                    {
                        LockedPriority++;
                    }

                    Priority[HazardNames.Length] = plugin.Config.Bind(Category, "Missile Locked Priority", LockedPriority,
                        new ConfigDescription("What priority do you want to assign Locked Missile hazards " + MiscData.PriorityDescriptionText, new AcceptableValueList<int>(PriorityDropDown)));
                }
            }
        }
        private ConfigEntry<string> GetHazardCFG(string HazardName, out int HazardPriority)
        {
            for (int i = 0; i < HostileHazards.Length; i++)
            {
                if (HostileHazards[i].Definition.Key == HazardName)
                {
                    HazardPriority = Priority[i].Value;
                    return HostileHazards[i];
                }
            }
            HazardPriority = 0;
            return null;
        }
        public int GetLockedMissilePriority() => Priority[Priority.Length - 1].Value;
        public int GetMissilePriority() => Priority[Priority.Length - 2].Value;
        public ConfigEntry<string> GetUnitAudio(Unit unit, ConfigEntry<float> MinAirThreat, out int HazardPriority, bool Locked = false)
        {
            
            ConfigEntry<string> ReturnConfig;
            if (unit.definition.typeIdentity.missile >= 0.5)
            {
                if (Locked)
                {
                    HazardPriority = GetLockedMissilePriority();
                    int tmp;
                    ReturnConfig = GetHazardCFG("Missile", out tmp);
                }
                else
                {
                    ReturnConfig = GetHazardCFG("Missile", out HazardPriority);
                }
            }
            else if (unit.definition.typeIdentity.air >= 0.5)
            {
                ReturnConfig = GetHazardCFG("Air", out HazardPriority);
            }
            else
            {
                for (int i = 0; i < HostileHazards.Length; i++)
                {
                    if (!HostileHazards[i].Definition.Key.Contains(' '))
                    {
                        Regex tmpRegex = new Regex(HostileHazards[i].Definition.Key.ToUpper());
                        if (tmpRegex.Match(unit.definition.code).Success
                            || unit.definition.code == "AAA" & HostileHazards[i].Definition.Key == "Manpads")
                        {
                            HazardPriority = Priority[i].Value;
                            return HostileHazards[i];
                        }
                    }
                }

                float AAThreat = GetAAThreat(unit);

                if (AAThreat >= MinAirThreat.Value + (1 - MinAirThreat.Value) / 2)
                {
                    ReturnConfig = GetHazardCFG("High Priotiy Misc Ground", out HazardPriority);
                }
                else
                {
                    ReturnConfig = GetHazardCFG("Low Priority Misc Ground", out HazardPriority);
                }
            }

            if (ReturnConfig.Value == AudioHandler.NoAudio)
            {
                HazardPriority = 0;
            }
            return ReturnConfig;
        }
        public ConfigEntry<string> GetUnitAudio(Unit unit, ConfigEntry<float> MinAirThreat)
        {
            int tmp;
            return GetUnitAudio(unit, MinAirThreat, out tmp);
        }
        public bool IsUnitExcludedViaConfig(Unit unit, Aircraft PlayerAircraft,ConfigEntry<float> MinThreatConfig, bool IsLocked)
        {
            int ThreatPriority;
            ConfigEntry<string> AudioToUse = GetUnitAudio(unit, MinThreatConfig, out ThreatPriority, IsLocked);
            DebugMode.Log(LogLevel.Info,unit.Identity + ":" + ThreatPriority, "GetUnitAudio");
            if(ThreatPriority == 0)
            {
                return true;
            }
            if (AudioToUse.Value == AudioHandler.NoAudio)
            {
                return true;
            }
            return false;



        }
        public static float GetAAThreat(Unit unit)
        {
            float AAthreat = unit.definition.roleIdentity.antiAir;
            if (HostileHazardConfig.CRAMcheck.Match(unit.unitName).Success)
            {
                AAthreat = 0.6f;//I justify this by saying that the CRAM is very similar to the SPAAG. NO said that CRAM poses no risk to aircraft. this is wrong imo.
                                //Ill say that CRAM is slightly weaker than SPAAG (0.7) as NO seems to think it poses no airthreat
            }
            return AAthreat;
        }
        public void AddToCFGDictionary(ref ExternalPackHandler EPH)
        {
            foreach (ConfigEntry<string> c in HostileHazards)
            {
                EPH.AddToDictionary(c);
            }
        }
    }
    internal class InstructionHazard
    {
        public ConfigEntry<string> CFG_AudioOut;
        public ConfigEntry<float> CFG_SecondsToCollision;
        public ConfigEntry<int> CFG_DangerousAltitude;
        public ConfigEntry<int> CFG_InstructionHazardPriority;
        public ConfigEntry<float> CFG_GForceTolerance;
        public ConfigEntry<bool> CFG_InstructMissileCounterMeasures;
        public ConfigEntry<double> CFG_MinimunSustainedGForceTime;
        public ConfigEntry<float> CFG_MinimunDelayBetweenWarnings;

        private Dictionary<string, ConfigEntry<string>> CFG_InstructionHazards;

        private ConfigEntry<bool> CFG_AdviseNotch;
        private ConfigEntry<int> CFG_EjectWarningRepeat;

        public InstructionHazard(Plugin plugin, string[] ArrayOfAllAudio)
        {
            ResetAll();

            ConfigEntry<string>[] CFG_EnvironmentHazards;
            plugin.Log(LogLevel.Info, "Initialising Instruction Hazard Configs");
            const int InstructionCMSplit = 11;
            string[] HazardNames =
            {
            "OverG",
            "Roll Right",
            "Roll Left",
            "AoA",
            "Altitude",
            "Critical Altitude",
            "Pull Up",
            "Dangerous Altitude",
            "Check Fuel",
            "Low Fuel",
            "Bingo Fuel",
            "Eject",
            "Flare",
            "Decrease Throttle",
            "Jammer",
            "Notch",
            };
            string[] HazardDescriptions =
            {
                "To be played when G force is sufficienly high enough to make you unconscious",
                "To be played when bank angle exceeds a safe bank angle to the left when close to the ground",
                "To be played when bank angle exceeds a safe bank angle to the right when close to the ground",
                "To be played when AoA approaches Stall angle (but before stalling)",
                "To be played when there are 2*[seconds to collision] time left before collision with ground. will not tirgger if gear is down",
                "To be played when there are [seconds to collision] time left before collision with ground. will not trigger if gear is down",
                "To be played when AoA is too steep for landing or when at an AoA where a collsion with ground is imminent",
                "To be played when aircraft is below [dangerous altitude]",
                "To be played when to alert you to how much fuel you have left (plays during BINGO or when you have <30% fuel)",
                "To be played when fuel is very low (<10%)",
                "To be played when there is approximately just enough fuel for you to return to your closest airfield or carrier (does not take into consideration airframe)",
                "To be played when aircraft is sufficiently damaged that ejecting is recomendable",
                "To be played when flaring is advised",
                "To be played when decreasing your throttle is advised (to counter IR missiles)",
                "To be played when Jamming is advised",
                "To be played when notiching is advised"

            };

            CFG_EnvironmentHazards = new ConfigEntry<string>[HazardNames.Length];
            const string Headder = "Instruction Hazards";
            string Category = Headder;
            for (int i = 0; i < CFG_EnvironmentHazards.Length; i++)
            {

                if (i > InstructionCMSplit)
                {
                    Category = "Counter Measure " + Headder;
                }
                else
                {
                    Category = Headder;
                }
                plugin.Log(LogLevel.Info, i + "/" + CFG_EnvironmentHazards.Length);
                CFG_EnvironmentHazards[i] = plugin.Config.Bind(Category, HazardNames[i], AudioHandler.NoAudio,
                    new ConfigDescription(HazardDescriptions[i], new AcceptableValueList<string>(ArrayOfAllAudio)));
            }

            CFG_InstructMissileCounterMeasures = plugin.Config.Bind(Category, "Instruct on countermeasures", true, "If Enabled, All missile warnings will be appended with some instructions on how to counter them");
            plugin.Log(LogLevel.Info,"Notch fringe cases");
            CFG_AdviseNotch = plugin.Config.Bind(Category, "AdviseToNotchOnFringeCases", true, "If a Laser/Optical/ARAD missile is fired at you, the VWS will instruct you to notch it if 'Instruct on countermeasures' is enabled");

            const string HazardSettings = "Instruction Hazards Settings";
            plugin.Log(LogLevel.Info, "OUT");
            CFG_AudioOut = plugin.Config.Bind(HazardSettings, "Suffix Depleted", AudioHandler.NoAudio,
                new ConfigDescription("To be Appended onto the end of either the Jammer Audio (when Capacitor is low) or onto the end of the Flare Audio (When Flares are low)", new AcceptableValueList<string>(ArrayOfAllAudio)));
            plugin.Log(LogLevel.Info, "STC");
            CFG_SecondsToCollision = plugin.Config.Bind(HazardSettings, "Seconds to collsion", 1.5f, "The number of seconds [s] you can continue to descend at this speed before crahsing into the ground. This value determines when the altitude warnings are played");
            plugin.Log(LogLevel.Info, "ALT");
            CFG_DangerousAltitude = plugin.Config.Bind(HazardSettings, "dangerous Altitude", 10, "If your relative altitude [m] is below this number, the dangerous altitude audio will be played");
            plugin.Log(LogLevel.Info, "PRIOR");
            CFG_InstructionHazardPriority = plugin.Config.Bind(HazardSettings, "Instruction hazard Priority", 7, new ConfigDescription("What priority do you want to assign instruction hazards " + MiscData.PriorityDescriptionText, new AcceptableValueList<int>(MiscData.GetPriorityDropDownArray())));
            plugin.Log(LogLevel.Info, "GeForce");
            CFG_GForceTolerance = plugin.Config.Bind(HazardSettings, "GeForce Tolerance", 8f, new ConfigDescription("How many Gs do you want to be pulled before an overG warning is issued", new AcceptableValueRange<float>(2, 10)));
            CFG_MinimunSustainedGForceTime = plugin.Config.Bind(HazardSettings, "Minimun Sustained GForce Time", 0.25d, new ConfigDescription("How long do you want to experience high GForce before a warning is triggered", new AcceptableValueRange<double>(0, 10)));
            plugin.Log(LogLevel.Info, "MinInstructionDelay");
            CFG_MinimunDelayBetweenWarnings = plugin.Config.Bind(HazardSettings, "MinimunDelayBeforeInstructionWarningReIssued", 0f, "What is the minimun amount of time do you want to pass before you hear the same instruction warning again? [note this only applies for repeat warnings. i.e. AoA and OverG");
            plugin.Log(LogLevel.Info, "MaxEjectWarn");
            CFG_EjectWarningRepeat = plugin.Config.Bind(HazardSettings, "EjectionWarningLineRepeats", 6, "What is the maximun number of times you want to be told to eject per life? after the aircraft is deemed nolonger functional");
            plugin.Log(LogLevel.Info, "Dictionary");
            CFG_InstructionHazards = new Dictionary<string, ConfigEntry<string>>();

            foreach (ConfigEntry<string> CFG in CFG_EnvironmentHazards)
            {
                CFG_InstructionHazards.Add(CFG.Definition.Key, CFG);
            }

        }
        public Dictionary<string, ConfigEntry<string>> GetInstructionHazardDictionary() => CFG_InstructionHazards;
        private float ConvertAngleToNegpi2piRange(float Angle)
        {
            if (Angle > 180)
            {
                Angle -= 360;
            }
            return Angle;
        }

        private bool DangerCloseFired = true;
        private bool FlaresLowFired = true;
        private bool CapacitorLowFired = true;
        private double TimeOfLastAcceptableGForce = 0;

        private bool InSecondStageOfAltitudeComplaint = false;

        private float TimeOfLastAoAWarning;
        private float TimeOfLastOverGWarning;
        private float TimeOfLastAltitudeWarning;
        public void ResetAltitudeComplaintStatus()
        {
            InSecondStageOfAltitudeComplaint = false;
        }
        private bool MinDelaySinceLastWarning(float TimeOfLastWarning)
        {
            return Time.timeSinceLevelLoad - TimeOfLastWarning > CFG_MinimunDelayBetweenWarnings.Value;
        }
        public void InstructionWarnings(Aircraft PlayerAircraft, AudioHandler Audio, Plugin Plugin, out bool ClearToProceed)
        {

            DebugMode.Log(LogLevel.Info, "Instrucion Hazards", "{InstructionWarnings() 1} \n" + "AoA: " + DangerousAoA + "{InstructionWarnings() 2} \n" + "GForce: " + DangerousGForce + "{InstructionWarnings() 3} \n" + "Altitude: " + FatalTrajectory + "{InstructionWarnings() 4}");
            //DebugMode.Log(LogLevel.Info, "AoA: " + DangerousAoA, "InstructionWarnings() 2");
            //DebugMode.Log(LogLevel.Info, "GForce: " + DangerousGForce, "InstructionWarnings() 3");
            //DebugMode.Log(LogLevel.Info, "Altitude: " + FatalTrajectory, "InstructionWarnings() 4");

            int Priority = CFG_InstructionHazardPriority.Value;

            float Alt = PlayerAircraft.radarAlt;
            //These need to be considered as valuable constant warnings along the others



            float VerticalVel = Vector3.Dot(PlayerAircraft.CockpitRB().velocity, Vector3.up);



            bool InstructionHierarchyCheck = false;

            if (Audio.GetTotalQueueLength() == 0)
            {
                //AoA
                if ((Plugin.GetHighestBasePriority() < CFG_InstructionHazardPriority.Value) & (DangerousAoA || FatalAoA))
                {

                    ConfigEntry<string> Warning = CFG_InstructionHazards.Get("AoA");
                    if (Warning.Value != AudioHandler.NoAudio & MinDelaySinceLastWarning(TimeOfLastAoAWarning) & !Plugin.I.IsOnSuplementMoode())  //Suppliment mode may cause problems in later versions
                    {
                        InstructionHierarchyCheck = true;
                        ResetAltitudeComplaintStatus();
                        Plugin.I.ConsiderInterrupt(PlayerAircraft, Priority);
                        Audio.AddToQueueNoDuplicates(Warning.Value);

                        TimeOfLastAoAWarning = Time.timeSinceLevelLoad;
                    }
                }
                //OverG
                if (Plugin.GetHighestBasePriority() < CFG_InstructionHazardPriority.Value)
                {
                    if (Math.Abs(PlayerAircraft.gForce) > CFG_GForceTolerance.Value)
                    {
                        DangerousGForce = true;
                        
                        if (!InstructionHierarchyCheck & (Time.timeSinceLevelLoadAsDouble - TimeOfLastAcceptableGForce)>CFG_MinimunSustainedGForceTime.Value & MinDelaySinceLastWarning(TimeOfLastOverGWarning))
                        {
                            ConfigEntry<string> Warning = CFG_InstructionHazards.Get("OverG");
                            if (Warning.Value != AudioHandler.NoAudio) 
                            {
                                InstructionHierarchyCheck = true;
                                ResetAltitudeComplaintStatus();
                                Plugin.I.ConsiderInterrupt(PlayerAircraft, Priority);
                                Audio.AddToQueueNoDuplicatesLowPriority(Warning.Value);

                                TimeOfLastOverGWarning = Time.timeSinceLevelLoad;
                            }
                        }
                    }
                    else
                    {
                        DangerousGForce = false;
                        TimeOfLastAcceptableGForce = Time.timeSinceLevelLoadAsDouble;
                    }
                }

                if (VerticalVel * -1 * CFG_SecondsToCollision.Value * 2 > Alt & !PlayerAircraft.gearDeployed & PlayerAircraft.speed > 10 & !Plugin.I.IsOnSuplementMoode())//Suppliment mode may cause problems in later versions
                {


                    if (Plugin.GetHighestBasePriority() < CFG_InstructionHazardPriority.Value & !InstructionHierarchyCheck /*& MinDelaySinceLastWarning(TimeOfLastAltitudeWarning)*/)
                    {
                        ConfigEntry<string>[] AltitudeWarningLine = AssembleTerrainWarning(PlayerAircraft, VerticalVel);//added 0.3.7 so it can be used in conjuction with betty
                        InstructionHierarchyCheck = true;
                        bool tmp = InSecondStageOfAltitudeComplaint;
                        Plugin.I.ConsiderInterrupt(PlayerAircraft, Priority, true);
                        InSecondStageOfAltitudeComplaint = tmp;
                        if (!InSecondStageOfAltitudeComplaint)
                        {
                            Audio.AddToQueueNoDuplicates(AltitudeWarningLine[0].Value);
                        }
                        else
                        {
                            Audio.AddToQueueNoDuplicates(AltitudeWarningLine[1].Value);
                        }
                        InSecondStageOfAltitudeComplaint = !InSecondStageOfAltitudeComplaint;
                        //foreach (ConfigEntry<string> s in AltitudeWarningLine)
                        //{
                        //    Audio.AddToQueueNoDuplicatesLowPriority(s.Value);
                        //}

                        TimeOfLastAltitudeWarning = Time.timeSinceLevelLoad;
                    }
                }
                else
                {
                    FatalTrajectory = false;
                    if (VerticalVel * -1 * CFG_SecondsToCollision.Value * 2 > Alt & !PlayerAircraft.gearDeployed)
                    {
                        ResetAltitudeComplaintStatus();
                    }
                }

                if (!InstructionHierarchyCheck & Plugin.I.LastHadPriortyOverride)
                {
                    DebugMode.Log(LogLevel.Info, "Clearing low priorty due to instructions nolonger being used", "InstructionWarnings() 6");
                    Audio.ClearQueueLowPriority();
                    ResetAltitudeComplaintStatus();
                }

            }
            //one off things will be injected directly into the audio handler so they cannot be ignored

            if (Alt >= CFG_DangerousAltitude.Value)
            {
                DangerCloseFired = false;
            }
            else if (!DangerCloseFired)
            {
                DangerCloseFired = true;
                Audio.AddToQueue(CFG_InstructionHazards.Get("Dangerous Altitude").Value);
            }



            //Flares
            if (PlayerAircraft.countermeasureManager.GetActiveCountermeasure().ammo >= 14)
            {
                FlaresLowFired = false;
            }
            else if (!FlaresLowFired & PlayerAircraft.countermeasureManager.GetActiveCountermeasure().chargeable == false)
            {
                FlaresLowFired = true;
                DebugMode.Log(LogLevel.Info, "LowFlares", "InstructionWarnings() 7");
                Audio.AddToQueue(CFG_InstructionHazards.Get("Flare").Value);
                Audio.AddToQueue(CFG_AudioOut.Value);
            }

            //Jammer
            DebugMode.Log(LogLevel.Info, "JAMMER: " + PlayerAircraft.GetPowerSupply().GetCharge(), "InstructionWarnings() 8");
            if (PlayerAircraft.GetPowerSupply() != null)
            {
                if (PlayerAircraft.GetPowerSupply().GetCharge() > 0.6f)
                {
                    CapacitorLowFired = false;
                }
                else if (!CapacitorLowFired)
                {
                    CapacitorLowFired = true;
                    Audio.AddToQueue(CFG_InstructionHazards.Get("Jammer").Value);
                    Audio.AddToQueue(CFG_AudioOut.Value);
                }
            }
            DebugMode.Log(LogLevel.Info, "IR Sig: " + PlayerAircraft.GetIRSource().intensity, "InstructionWarnings() 9");

            UpdateAircraftHealth(PlayerAircraft);
            DebugMode.Log(LogLevel.Info, "DMG: " + PlayerAircraft.partDamageTracker.GetDetachedRatio(), "InstructionWarnings() 10");
            if (CheckIfEjectAdvisable(PlayerAircraft)&!PlayerAircraft.HasEjected() & TimesEjectWarningIssued < CFG_EjectWarningRepeat.Value)
            {
                if (Audio.AddToQueueNoDuplicates(CFG_InstructionHazards.Get("Eject").Value))
                {
                    TimesEjectWarningIssued++;
                }
            }

            ClearToProceed = !InstructionHierarchyCheck;
        }

        private ConfigEntry<string>[] AssembleTerrainWarning(Aircraft PlayerAircraft, float VerticalVel)
        {
            float BankAngle = ConvertAngleToNegpi2piRange(PlayerAircraft.transform.eulerAngles.z);//Vector3.SignedAngle(Vector3.up, PlayerAircraft.transform.up, PlayerAircraft.transform.forward);
            DebugMode.Log(LogLevel.Info, "[BANKANGLE]" + BankAngle, "InstructionWarnings() 5");
            ConfigEntry<string>[] AltitudeWarningLine = new ConfigEntry<string>[2];
            if (VerticalVel * -1 * CFG_SecondsToCollision.Value > PlayerAircraft.radarAlt)
            {
                FatalTrajectory = true;
                AltitudeWarningLine[0] = CFG_InstructionHazards.Get("Critical Altitude");
            }
            else
            {
                FatalTrajectory = true;
                AltitudeWarningLine[0] = CFG_InstructionHazards.Get("Altitude");
            }


            if (Math.Abs(BankAngle) > 60)
            {
                if (BankAngle < 0)
                {
                    AltitudeWarningLine[1] = CFG_InstructionHazards.Get("Roll Left");
                }
                else
                {
                    AltitudeWarningLine[1] = CFG_InstructionHazards.Get("Roll Right");
                }
            }
            else
            {
                AltitudeWarningLine[1] = CFG_InstructionHazards.Get("Pull Up");
            }
            return AltitudeWarningLine;
        }
        public ConfigEntry<string>[] AssembleTerrainWarning(Aircraft PlayerAircraft)
        {
            float VerticalVel = Vector3.Dot(PlayerAircraft.CockpitRB().velocity, Vector3.up);
            return AssembleTerrainWarning(PlayerAircraft, VerticalVel);
        }
        private int TimesEjectWarningIssued = 0;

        private bool FatalAoA = false;
        private bool DangerousAoA = false;
        private bool FatalTrajectory = false;
        private bool DangerousGForce = false;

        private float TimeOfLastPilotVitalReading = 0;
        Queue<float> PilotHealthTrend;

        private float TimeOfLastHealthCheck = 0;
        private float MaxAircraftHealth = 0;
        //private float MaxAerodynamicHealth = 0;
        private bool FatalDamage = false;


        private bool CheckIfEjectAdvisable(Aircraft PlayerAircraft)
        {
            if (PlayerAircraft.partDamageTracker.GetDetachedRatio() > 0.4)
            {
                return true;
            }

            if (FatalAoA & FatalTrajectory & PlayerAircraft.partDamageTracker.GetDetachedRatio() > 0.2)
            {
                return true;
            }

            if (PlayerAircraft.cockpit.hitPoints < 5)
            {
                return true;
            }

            if (FatalDamage)
            {
                return true;
            }
            //if(TimeOfLastPilotVitalReading - Time.timeSinceLevelLoad > 0.2f)
            //{
            //    TimeOfLastPilotVitalReading = Time.timeSinceLevelLoad;
            //    float MainPilotHealth = 0;
            //    foreach(Pilot p in PlayerAircraft.pilots)
            //    {
            //        if (p.playerControlled)
            //        {

            //            float PilotHP = (float)(typeof(Pilot).GetField("hitPoints", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(p));
            //            MainPilotHealth += PilotHP;
            //        }
            //    }

            //    while (PilotHealthTrend.Count < 3)
            //    {
            //        PilotHealthTrend.Enqueue(MainPilotHealth);
            //    }
            //    PilotHealthTrend.Dequeue();
            //    PilotHealthTrend.Enqueue(MainPilotHealth);
                
            //}

            return false;
        }
        private void GetAircraftHealthComponents(Aircraft PlayerAircraft, out float GeneralHealth, out float AerodynamicHealth)
        {
            AerodynamicHealth = 0;
            GeneralHealth = 0;
            foreach (UnitPart p in PlayerAircraft.GetAllParts())
            {
                if (p.GetType() == typeof(AeroPart))
                {
                    AerodynamicHealth += p.hitPoints;
                }
                GeneralHealth += p.hitPoints;

                DebugMode.Log(LogLevel.Info,"HP"+p.hitPoints, "GetAircraftHealthComponents()");
            }
        }
        private void UpdateAircraftHealth(Aircraft Player)
        {
            //DebugMode.Log(LogLevel.Info, Time.timeSinceLevelLoad - TimeOfLastHealthCheck, "UpdateAircraftHealth() 1");
            if (Time.timeSinceLevelLoad - TimeOfLastHealthCheck > 0.1)
            {
                //DebugMode.Log(LogLevel.Info, Time.timeSinceLevelLoad, "UpdateAircraftHealth() 2");
                float MaxAeroHitpoints = 0;
                float MaxGenHitpoints = 0;

                GetAircraftHealthComponents(Player,out MaxGenHitpoints,out MaxAeroHitpoints);

                DebugMode.Log(LogLevel.Info, MaxAeroHitpoints + ":" + MaxGenHitpoints, "UpdateAircraftHealth() 3");

                //if (MaxAeroHitpoints > MaxAerodynamicHealth)
                //{
                //    MaxAerodynamicHealth = MaxAeroHitpoints;
                //}
                if (MaxGenHitpoints > MaxAircraftHealth)
                {
                    DebugMode.Log(LogLevel.Info,"Setting Max HP", "UpdateAircraftHealth() 4");
                    MaxAircraftHealth = MaxGenHitpoints;
                }
                else 
                {
                    DebugMode.Log(LogLevel.Info, "GEN:" + MaxGenHitpoints / MaxAircraftHealth + "{UpdateAircraftHealth() 5} \n" + MaxGenHitpoints + "/ \n" + MaxAircraftHealth + "{UpdateAircraftHealth() 6}");
                    //DebugMode.Log(LogLevel.Info, MaxGenHitpoints + "/" + MaxAircraftHealth, "UpdateAircraftHealth() 6");
                    if (MaxGenHitpoints / MaxAircraftHealth < 0.2)
                    {
                        FatalDamage = true;
                    }
                    else
                    {
                        FatalDamage = false;
                    }
                }

                TimeOfLastHealthCheck = Time.timeSinceLevelLoad;
            }
        }

        public void ResetAll()
        {
            ResetFuelWarningStates();

            ResetBINGOData();
            DangerCloseFired = true;
            FlaresLowFired = true;
            CapacitorLowFired = true;

            FatalAoA = false;
            DangerousAoA = false;
            FatalTrajectory = false;
            DangerousGForce = false;

            InSecondStageOfAltitudeComplaint = false;
            ResetAircraftHealth();
            ResetInstructionWarningTimes();

            TimesEjectWarningIssued = 0;
        }
        public void ResetInstructionWarningTimes()
        {
            TimeOfLastAltitudeWarning = 0;
            TimeOfLastOverGWarning = 0;
            TimeOfLastAoAWarning = 0;
        }
        public void ResetAircraftHealth()
        {
            //MaxAerodynamicHealth = 0;
            MaxAircraftHealth = 0;
            FatalDamage = false;
        }

        private double TotalFuelUsed = 0;//Must be double due to how large the numbers will become over run time.
        private int TotalEvaluations = 0;
        private int TotalSecondsOfFuelConsumption = 0;
        private double TotalSummedSpeed = 0;

        private bool BINGOTriggered = false;
        private bool CheckFuelTriggered = false;
        private bool FuelLowTriggered = false;
        public void ResetFuelWarningStates()
        {
            BINGOTriggered = false;
            CheckFuelTriggered = false;
            FuelLowTriggered = false;
            ResetBINGOData();
        }
        public void ResetBINGOData()
        {
            TotalFuelUsed = 0;
            TotalEvaluations = 0;
            TotalSecondsOfFuelConsumption = 0;
            TotalSummedSpeed = 0;
            BINGOTriggered = false;
        }
        public void CheckBINGOWarning(Aircraft Aircraft, float FuelUsedOnTick, AudioHandler Audio)
        {
            if (Aircraft.speed >= Aircraft.GetAircraftParameters().takeoffSpeed & BINGOTriggered == false)
            {
                
                TotalSummedSpeed += Aircraft.speed;
                //DebugMode.Log(LogLevel.Info, Aircraft.speed, "CheckBINGOWarning() 1");
                TotalFuelUsed += FuelUsedOnTick;
                TotalEvaluations++;
                //DebugMode.Log(LogLevel.Info, "TotalEval: " + TotalEvaluations, "CheckBINGOWarning() 2");

                int NumberOfAircraftEngines = Aircraft.engineStates.Count;
                DebugMode.Log(LogLevel.Info, "EngineNum: " + NumberOfAircraftEngines+ "{CheckBINGOWarning() 3} \n" + "TotalEval: " + TotalEvaluations + "{CheckBINGOWarning() 2} \n" + Aircraft.speed, "{CheckBINGOWarning() 1} \n");
                if (NumberOfAircraftEngines < 1)
                {
                    return;
                }
                if ((TotalEvaluations % NumberOfAircraftEngines) == 0)
                {
                    //On full tick

                    TotalSecondsOfFuelConsumption++;

                    if (Aircraft.radarAlt > 1)//If Airborne
                    {
                        
                        double AVGFuelConsumption = TotalFuelUsed / TotalSecondsOfFuelConsumption;
                        double AVGSpeed = TotalSummedSpeed / TotalEvaluations;
                        Airbase NearestAirbase = Aircraft.NetworkHQ.GetNearestAirbase(Aircraft.transform.position, new RunwayQuery
                        {
                            RunwayType = RunwayQueryType.Any,
                            MinSize = Aircraft.GetAircraftParameters().takeoffDistance,
                            TailHook = Aircraft.weaponManager.HasTailHook(),
                            LandingSpeed = Mathf.Sqrt(Aircraft.GetMass() / Aircraft.definition.aircraftInfo.maxWeight) * Aircraft.GetAircraftParameters().takeoffSpeed
                        });
                        if(NearestAirbase == null)
                        {
                            Plugin.I.Log(LogLevel.Error, "No Airbase found. Cannot do a BINGO check");
                            return;
                        }
                        int SecondsToRTB = (int)Math.Ceiling(FastMath.Distance(NearestAirbase.center.position, Aircraft.transform.position) / AVGSpeed);//distance(m), speed(ms-1)
                        if (SecondsToRTB * AVGFuelConsumption * 1.1f > Aircraft.GetFuelQuantity())
                        {
                            
                            Audio.AddToQueue(CFG_InstructionHazards.Get("Check Fuel").Value);
                            Audio.AddToQueue(CFG_InstructionHazards.Get("Bingo Fuel").Value);

                            BINGOTriggered = true;
                        }

                        DebugMode.Log(LogLevel.Info, "AVG FUEL OUT: " + AVGFuelConsumption+ "{CheckBINGOWarning() 4} \n"+ "AVG SPEED: " + AVGSpeed+ "{CheckBINGOWarning() 5} \n" + "SECONDS TO RTB: " + SecondsToRTB, "{CheckBINGOWarning() 6} \n" + Aircraft.GetFuelQuantity()+ "{CheckBINGOWarning() 7}");
                        //DebugMode.Log(LogLevel.Info, "AVG SPEED: " + AVGSpeed, "CheckBINGOWarning() 5");
                        //DebugMode.Log(LogLevel.Info, "SECONDS TO RTB: " + SecondsToRTB, "CheckBINGOWarning() 6");
                        //DebugMode.Log(LogLevel.Info, "FUEL LEFT: " + Aircraft.GetFuelQuantity(), "CheckBINGOWarning() 7");
                    }
                }
            }


            if (!CheckFuelTriggered & Aircraft.GetFuelLevel() < 0.3f)
            {
                CheckFuelTriggered = true;
                Audio.AddToQueue(CFG_InstructionHazards.Get("Check Fuel").Value);
            }
            if (!FuelLowTriggered & Aircraft.GetFuelLevel() < 0.1f)
            {
                FuelLowTriggered = true;
                Audio.AddToQueue(CFG_InstructionHazards.Get("Low Fuel").Value);
            }

        }
        public void CheckAoAWarning(Aircraft Aircraft, float StallHornThreshold, float VelocityThreshold, AudioHandler Audio)
        {
            //Plugin.I.Log(LogLevel.Info,"FROMOLD:"+StallHornThreshold + ":" + VelocityThreshold);
            //AoA warning
            Vector3 vector = Aircraft.cockpit.transform.InverseTransformDirection(Aircraft.cockpit.rb.velocity);
            float num = Mathf.Atan2(vector.y, vector.z) * -57.29578f;
           // Plugin.I.Log(LogLevel.Info, "AoA VAL: " + num);
            if (Aircraft.speed > VelocityThreshold & num > StallHornThreshold * 0.85f & CheckIfAoAWarningisValidOnVTOL(Aircraft))
            {
                DangerousAoA = true;
                //Audio.AddToQueueNoDuplicatesLowPriority(CFG_InstructionHazards.Get("AoA").Value);
                if (num > StallHornThreshold)
                {
                    FatalAoA = true;
                }
                else
                {
                    FatalAoA = false;
                }
            }
            else
            {
                FatalAoA = false;
                DangerousAoA = false;
            }
        }
        private bool CheckIfAoAWarningisValidOnVTOL(Aircraft PlayerAircraft)
        {
            return !(PlayerAircraft.definition.aircraftParameters.verticalLanding & PlayerAircraft.gearDeployed);
        }
        public ConfigEntry<string> GetMissileResponseAudio(Unit unit, Aircraft PlayerAircraft)
        {
            if (CheckIfResponseIsNeeded(unit, PlayerAircraft))
            {

                float Distance = FastMath.Distance(PlayerAircraft.GlobalPosition(), unit.GlobalPosition()) / 1000;
                string EndInstruction;
                string Seeker = GetMissileSeekerType(unit);
                if (Seeker.Contains("ARH"))//if ARH or SARH
                {
                    float RelBearing = BearingAudConfig.GetRelativeBearing(PlayerAircraft, unit.GlobalPosition());
                    if (CheckIfAtValue(90, 10, RelBearing) || CheckIfAtValue(270, 10, RelBearing) || Distance < 2)
                    {
                        EndInstruction = "Jammer";
                    }
                    else
                    {
                        EndInstruction = "Notch";
                    }
                }
                else if(Seeker == "IR")//If IR
                {
                    DebugMode.Log(LogLevel.Info, "IR SIGNATURE: PlayerAircraft.GetIRSource().intensity", "GetMissileResponseAudio()");
                    if (PlayerAircraft.GetIRSource().intensity < 4 || Distance < 2)
                    {
                        EndInstruction = "Flare";
                    }
                    else
                    {
                        EndInstruction = "Decrease Throttle";
                    }
                }
                else //If anything else. (ARAD, Optical, laser)
                {
                    if (CFG_AdviseNotch.Value)
                    {
                        EndInstruction = "Notch";//Notching a Optical or laser is best proceedure. for ARADs, its turning off your radar...but there are no betty voice lines for "Kill your Radar"
                    }
                    else
                    {
                        return null;
                    }
                }
                return CFG_InstructionHazards.Get(EndInstruction);
            }
            return null;
        }
        private string GetMissileSeekerType(Unit unit)
        {
            if(unit.GetType() == typeof(Missile))
            {
                return ((Missile)unit).GetSeekerType();
            }
            else
            {
                return "";
            }
        }
        public bool CheckIfResponseIsNeeded(Unit unit, Aircraft PlayerAircraft)
        {
            return CheckIfMissileLocked(unit, PlayerAircraft) & CFG_InstructMissileCounterMeasures.Value;
        }
        private bool CheckIfAtValue(float Targetvalue, float Uncertainty, float QueryValue) => (QueryValue > Targetvalue - Uncertainty & QueryValue < Targetvalue + Uncertainty);

        public static bool CheckIfMissileLocked(Unit unit, Aircraft PlayerAircraft)
        {
            try
            {
                if (unit.definition.typeIdentity.missile >= 0.5)
                {

                    if (((Missile)unit).targetID == PlayerAircraft.persistentID)
                    {
                        return true;
                    }
                }
                return false;
            }
            catch(Exception EXP)
            {
                Plugin.I.Log(LogLevel.Fatal, EXP);
                return false;

                
            }
        }

        public void AddToCFGDictionary(ref ExternalPackHandler EPH)
        {
            foreach (ConfigEntry<string> c in CFG_InstructionHazards.Values)
            {
                EPH.AddToDictionary(c);
            }
            EPH.AddToDictionary(CFG_AudioOut);
        }

        public bool CheckIfAnInstructionComplaintShouldBeIssued()
        {
            return (DangerousGForce || DangerousAoA || FatalTrajectory);
        }
        public bool CheckIfInstructionComplaintIsValid(Unit unit, Aircraft PlayerAircraft)
        {
            if(unit == PlayerAircraft)
            {
                return CheckIfAnInstructionComplaintShouldBeIssued();
            }
            return false;
        }
        public int GetInstructionHazardPriority() => CFG_InstructionHazardPriority.Value;

        private bool OnUpdateFuelReset = false;
        public void InstructionOnUpdate(Aircraft PlayerAircraft)
        {
            if(PlayerAircraft.GetInputs().throttle < 1 & PlayerAircraft.radarAlt < 0.2 & PlayerAircraft.speed < 1)//Basically, if most likely stationary. this could be triggered in very neiche cases with the chicaine but its a risk im willing to take
            {
                ResetBINGOData();
                OnUpdateFuelReset = true;
            }
        }
        //public void CheckDamage(Aircraft PlayerAircraft)
        //{
        //    float GenHP;
        //    float AeroHP;

        //    GetAircraftHealthComponents(PlayerAircraft, out GenHP, out AeroHP);

        //    Plugin.I.Log(LogLevel.Info, "GEN:" + GenHP / MaxAircraftHealth);
        //    DebugMode.Log(LogLevel.Info, "AER:" + AeroHP / MaxAerodynamicHealth);
        //    if(GenHP/MaxAircraftHealth < 0.15 )//|| AeroHP/MaxAerodynamicHealth < 0.4)
        //    {
        //        FatalDamage = true;
        //    }
        //    else
        //    {
        //        FatalDamage = false;
        //    }
        //}

        
    }

    #endregion
}
