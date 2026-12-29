using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Assertions.Must;
using BepInEx.Logging;
using UnityEngine.Playables;
using NuclearOptionVWS;
using BepInEx.Configuration;
using System.Linq;
using Unity.Audio;
using System.Collections;
using System.Net;

namespace Lock_Shoot_Tone_Ping
{
    internal class ExternalPackHandler
    {
        public const string ConfigFileName = "Configs.txt";
        public const string DefaultNotated = ":[Default]:";
        public const char PackDataSplitChar = '=';
        private string DefaultPath;

        private Plugin MainPlugin;

        private ConfigEntry<string> CFG_EncodingType;
        private ConfigEntry<string> CFG_SelectedPack;
        private ConfigEntry<bool> CFG_WipeEmptyConfigs;
        private string CurrentPack;

        private List<PackAudioHandler> AudioHandlersForDifferentPacks;
        public AudioHandler GeneralAudioHandler;

        public Dictionary<string, ConfigEntryBase> DictionaryOfAllSaveableConfigs;

        public ExternalPackHandler(string Root, GameObject Host, ConfigEntry<int> Volume, Plugin Plugin,out ConfigEntry<string> EncodingType, out AudioHandler GeneralAudioHandler)
        {
            DictionaryOfAllSaveableConfigs = new Dictionary<string, ConfigEntryBase>();

            MainPlugin = Plugin;
            string[] EncodingTypes = { "Raw", "Streamlined"};
            EncodingType = MainPlugin.Config.Bind("External Packs", "PackConfigEncoding", "Streamlined", new ConfigDescription("What Pack Encoding Type do you want to save the current configs as (change will occur when you close the game or when you change active pack)", new AcceptableValueList<string>(EncodingTypes)));
            CFG_WipeEmptyConfigs = MainPlugin.Config.Bind("External Packs", "Wipe undefined fields", false, "If selected, undefined values in a pack config will not wipe old config values");
            this.CFG_EncodingType = EncodingType;

            string FileModName = Plugin.I.GetFileModName();
            string PRoot = $"{Root}\\Packs";
            DefaultPath = Root + "\\Audio";
            GeneralAudioHandler = new AudioHandler(Host, Volume, DefaultPath);
            this.GeneralAudioHandler = GeneralAudioHandler;
            if (!Directory.Exists(PRoot))
            {
                Plugin.I.Log(BepInEx.Logging.LogLevel.Error, "External packs Folder Not Found [In External Pack Handler]. Replacement being generated");
                Directory.CreateDirectory(PRoot);
                Plugin.I.Log(LogLevel.Info, "Retrieving Example Packs");
                PopulateFolderWithExamplePacks(PRoot);
            }

            AudioHandlersForDifferentPacks = new List<PackAudioHandler>();


            
            //In reference to specifically ^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^
            //Is this a shit way of doing it?
            //Most certainly.
            //But as ive made the audio handler file mostly discrete, this is also the easiest way of doing this.
            //If the people demand more stuff to do with packs, redo this part properly please.

            foreach (string Path in Directory.GetDirectories(PRoot))
            {
                Plugin.I.Log(BepInEx.Logging.LogLevel.Info, "Analysing pack at: " + Path);
                if (!File.Exists(Path + "\\" + ConfigFileName))
                {
                    Plugin.I.Log(BepInEx.Logging.LogLevel.Error, "Config File Not Found. Pack Is not suitable for use. Rejecting Pack");
                }
                else
                {

                    AudioHandlersForDifferentPacks.Add(new PackAudioHandler(Path));
                }
            }

            //Plugin.Plugin.I.Log.LogInfo(DefaultConfigPath);
            Plugin.I.Log(LogLevel.Info, "Injecting Default Pack into Handler");
            AudioHandlersForDifferentPacks.Insert(0, PackAudioHandler.GenerateDefaultStandin(this));
            Plugin.I.Log(LogLevel.Info, "Injecting Audio into AudioHandler");
            GeneralAudioHandler.InjectAudioClips(GenerateArrayAllAudioEver());
            Plugin.I.Log(LogLevel.Info, "Generating Pack Selection Config");
            string[] NameOfAllAudioPacks = GeneratePackNamesArray();

            string DefaultChoice = NameOfAllAudioPacks.Length > 1 ? NameOfAllAudioPacks[1] : DefaultNotated;

            if (NameOfAllAudioPacks.Length > 0)
            {
                CFG_SelectedPack = MainPlugin.Config.Bind("External Packs", "Selected Pack", DefaultChoice, new ConfigDescription("What Audio pack do you want to use?", new AcceptableValueList<string>(NameOfAllAudioPacks)));
            }
            else
            {
                CFG_SelectedPack = MainPlugin.Config.Bind("External Packs", "Selected Pack", DefaultNotated, "What Audio pack do you want to use? (None found)");
            }
            Plugin.I.Log(LogLevel.Info, "External Pack Handler Generated");
        }
        private static string[] GetDefaultPackURLs()
        {
            string[] DefaultPackURLs =
                {
                    @"https://github.com/Aeriicatmeow/Nuclear-Option-Voice-Warning-System/releases/download/v1.2.5/Betty.zip",
                    @"https://github.com/Aeriicatmeow/Nuclear-Option-Voice-Warning-System/releases/download/v1.2.5/Rita.zip",
                    @"https://github.com/Aeriicatmeow/Nuclear-Option-Voice-Warning-System/releases/download/v1.2.5/Xiao906.zip"
                };
            return DefaultPackURLs;
        }
        public static string[] GetDefaultPackNames()
        {
            string[] tmp = GetDefaultPackURLs();
            string[] Names = new string[tmp.Length + 1];
            for (int i = 0; i < tmp.Length; i++)
            {
                Names[i + 1] = LastInURL.Match(tmp[i]).Groups[1].Value;
            }
            Names[0] = AudioHandler.NoAudio;
            return Names;
        }
        private static Regex LastInURL = new Regex(@"^.*[\/]([^\/]*)\..+$");
        public static void PopulateFolderWithExamplePacks(string PRoot)
        {
            Plugin.I.Log(LogLevel.Info, "Attempting to download default packs");
            try
            {
                
                WebClient Client = new WebClient();

                //string[] DefaultPackNames =
                //{
                //"Betty",
                //"Rita",
                //"Xiao906"
                //};

                string[] DefaultPackURLs = GetDefaultPackURLs();

                string[] DefaultPackNames = new string[DefaultPackURLs.Length];

                string[] DefaultPackPaths = new string[DefaultPackNames.Length];
                for (int i = 0; i < DefaultPackNames.Length; i++)
                {
                    DefaultPackNames[i] = LastInURL.Match(DefaultPackURLs[i]).Groups[1].Value;
                    DefaultPackPaths[i] = PRoot + "\\" + DefaultPackNames[i];
                }

                for (int i = 0; i < DefaultPackNames.Length; i++)
                {
                    try
                    {
                        Plugin.I.Log(LogLevel.Info, "Downloading and processing:" + DefaultPackNames[i]);
                        Client.DownloadFile(new System.Uri(DefaultPackURLs[i]), DefaultPackPaths[i] + ".zip");
                        System.IO.Compression.ZipFile.ExtractToDirectory(DefaultPackPaths[i] + ".zip", PRoot);
                    }
                    catch(Exception EXP)
                    {
                        Plugin.I.Log(LogLevel.Error,"Error downloading pack");
                        Plugin.I.Log(LogLevel.Error, EXP);
                    }
                }
                Plugin.I.Log(LogLevel.Info, "Example Packs Downloaded");
                Plugin.I.Log(LogLevel.Info, "Deleting Old Zip Files");
                foreach(string s in DefaultPackPaths)
                {
                    try
                    {
                        File.Delete(s + ".zip");
                    }
                    catch(Exception EXP)
                    {
                        Plugin.I.Log(LogLevel.Error, EXP);
                    }
                }
            }
            catch (Exception EXP)
            {
                Plugin.I.Log(LogLevel.Error, EXP);
            }
            
        }
        public string GetDefaultConfigPath() => DefaultPath+ "\\" + ConfigFileName;
        public string GetDefaultPath() => DefaultPath;
        public string[] GeneratePackNamesArray()
        {
            
            string[] Names = new string[AudioHandlersForDifferentPacks.Count];
            for(int i = 0; i < Names.Length; i++)
            {
                Names[i] = AudioHandlersForDifferentPacks[i].Name;
            }
            return Names;
        }
        public PackAudioHandler GetPackAudioHandlerFromName(string Name)
        {
            foreach(PackAudioHandler PAH in AudioHandlersForDifferentPacks)
            {
                if(PAH.Name == Name)
                {
                    return PAH;
                }
            }

            return new PackAudioHandler();
        }
        public int GetNumberOfLoadedPacks()
        {
            int i = 0;
            try
            {
                 i = AudioHandlersForDifferentPacks.Count;
            }
            catch(Exception EXP)
            {
                Plugin.I.Log(BepInEx.Logging.LogLevel.Fatal, EXP);
            }
            return i;
        }

        public AudioClip[] GenerateArrayAllAudioEver()
        {
            Plugin.I.Log(LogLevel.Info, "Number Of Packs: " + AudioHandlersForDifferentPacks.Count);
            int totalCount = 0;
            foreach(PackAudioHandler PAH in AudioHandlersForDifferentPacks)
            {
                if (!PAH.IsNull)
                {
                    totalCount += PAH.Audio.Length;
                    DebugMode.Log(LogLevel.Info, totalCount, "GenerateArrayAllAudioEver() 1");
                }
            }
            AudioClip[] ReturnArray = new AudioClip[totalCount];
            totalCount = 0;
            foreach (PackAudioHandler PAH in AudioHandlersForDifferentPacks)
            {
                if (!PAH.IsNull)
                {
                    foreach (AudioClip a in PAH.Audio)
                    {
                        DebugMode.Log(LogLevel.Info, totalCount, "GenerateArrayAllAudioEver() 2");
                        ReturnArray[totalCount] = a;
                        totalCount++;
                    }
                }
            }
            return ReturnArray;
        }

        #region Getters&Setters
        public string GetNameOfCurrentSelectedPack() => CFG_SelectedPack.Value;
        public ConfigEntry<string> CurrentSelectedPack() => CFG_SelectedPack;
        #endregion

        #region from LSTP main plugin class
        private void WriteConfigsToExternalFile(string Path, Dictionary<string,ConfigEntryBase> DictionaryOfAllSaveableConfigs)
        {
            //string text = "";
            //foreach(string s in DictionaryOfAllSaveableConfigs.Keys)
            //{
            //    text += s + "#" + DictionaryOfAllSaveableConfigs[s].BoxedValue  +"\n";
            //}
            //File.WriteAllText(Path, text);
            if (CFG_EncodingType.Value == "Streamlined")
            {
                Plugin.I.Log(LogLevel.Info,"Writing StreamLined");
                File.WriteAllLines(Path, PackAudioHandler.ConvertToStreamLined(GetCurrentConfig(DictionaryOfAllSaveableConfigs), false));
            }
            else if (CFG_EncodingType.Value == "Simplified")
            {
                Plugin.I.Log(LogLevel.Info,"Writing Simplified");
                File.WriteAllLines(Path, PackAudioHandler.ConvertToStreamLined(GetCurrentConfig(DictionaryOfAllSaveableConfigs), true));
            }
            else
            {
                Plugin.I.Log(LogLevel.Info,"Writing Raw");

                File.WriteAllLines(Path, GetCurrentConfig(DictionaryOfAllSaveableConfigs));
            }
        }
        private string[] GetCurrentConfig(Dictionary<string,ConfigEntryBase> DictionaryOfAllSaveableConfigs)
        {
            Regex RevertPrefix = new Regex(@"^\[.+\] (.+)");
            int index = 0;
            string[] CFG = new string[DictionaryOfAllSaveableConfigs.Count];
            foreach (string s in DictionaryOfAllSaveableConfigs.Keys)
            {
                object CurrentValue = DictionaryOfAllSaveableConfigs[s].BoxedValue;
                if (CurrentValue.GetType() == typeof(string))
                {
                    Match m = RevertPrefix.Match((string)CurrentValue);
                    if (m.Success & CurrentPack != ExternalPackHandler.DefaultNotated)
                    {
                        CurrentValue = m.Groups[1].Value;
                    }
                }

                CFG[index] = s + PackDataSplitChar + CurrentValue;

                index++;
            }
            return CFG;
        }
        private static void LoadConfigsFromText(PackAudioHandler PackAudioHandler, Dictionary<string, ConfigEntryBase> Dictionary, bool AudioNamePrefix = false, bool ResetUndefined = true)//this doesnt work for the arrays of configs. how odd.
        {
            if (PackAudioHandler.Name == ExternalPackHandler.DefaultNotated)
            {
                AudioNamePrefix = false;
                Plugin.I.Log(LogLevel.Info,"AudioName prefix set to false as defualt pack is being loaded ad so has no prefix");
            }

            if (ResetUndefined & PackAudioHandler.Configs.Length > 0)
            {
                foreach (string s in Dictionary.Keys)
                {
                    ConfigEntryBase CFG = Dictionary[s];
                    CFG.BoxedValue = CFG.DefaultValue;
                }
            }
            else
            {
                Plugin.I.Log(LogLevel.Info,"Refusing to wipe existing configs. (in line with configs)");
            }

            Regex ConfigComb = new Regex(@"^(.+)\" + PackDataSplitChar + "(.+)$");
            Regex NumberOnlyCheck = new Regex(@"^[\d|\.]+$");
            string[] Data;

            bool IsSimplified;

            if (PackAudioHandler.DetectEncodingType(PackAudioHandler.Configs, out IsSimplified) == 's')
            {
                Plugin.I.Log(LogLevel.Info,"Streamlined data detected. Converting to Raw");
                if (IsSimplified)
                {
                    Plugin.I.Log(LogLevel.Info,"Simplfied Streamline data detected.");
                }
                Data = PackAudioHandler.ConvertToRaw(PackAudioHandler.Configs, IsSimplified);
            }
            else
            {
                Plugin.I.Log(LogLevel.Info,"Data is already Raw");
                Data = PackAudioHandler.Configs;
            }
            bool[] HasEntry = new bool[Dictionary.Count];
            foreach (string s in Data)
            {
                if (ConfigComb.Match(s).Success)
                {
                    string[] data = s.Split(PackDataSplitChar);
                    if (Dictionary.Keys.Contains(data[0]))
                    {
                        //[0] is the config field, [1] is the value;
                        ConfigEntryBase SpecificConfig = Dictionary[data[0]];

                        DebugMode.Log(LogLevel.Info, "Processing " + SpecificConfig.Definition, "LoadConfigsFromText() 1");
                        DebugMode.Log(LogLevel.Info ,"OLD:" + SpecificConfig.BoxedValue, "LoadConfigsFromText() 2");
                        if (SpecificConfig.GetType() == typeof(ConfigEntry<bool>))
                        {
                            SpecificConfig.BoxedValue = data[1] switch
                            {
                                "True" => true,
                                "False" => false,
                                _ => false
                            };
                            DebugMode.Log(LogLevel.Info, "This is boolean", "LoadConfigsFromText() 3");
                        
                        }
                        else if (SpecificConfig.GetType() == typeof(ConfigEntry<string>))
                        {
                            if (AudioNamePrefix)
                            {
                                SpecificConfig.BoxedValue = PackAudioHandler.Prefix(data[1]);
                            }
                            else
                            {
                                SpecificConfig.BoxedValue = data[1];
                            }
                            DebugMode.Log(LogLevel.Info, "replacing " + SpecificConfig.Definition + " with " + data[1], "LoadConfigsFromText() 4");

                        }
                        else if (SpecificConfig.GetType() == typeof(ConfigEntry<int>))
                        {
                            if (NumberOnlyCheck.Match(data[1]).Success)
                            {
                                SpecificConfig.BoxedValue = System.Convert.ToInt32(data[1]);

                                DebugMode.Log(LogLevel.Info, "replacing " + SpecificConfig.Definition + " with " + data[1], "LoadConfigsFromText() 5");
                            }
                            else
                            {
                                Plugin.I.Log(LogLevel.Error, "Integer expected. value could not be parsed to integer. value: " + data[1]);
                            }
                        }
                        else if (SpecificConfig.GetType() == typeof(ConfigEntry<float>))
                        {
                            if (NumberOnlyCheck.Match(data[1]).Success)
                            {
                                SpecificConfig.BoxedValue = float.Parse(data[1]);

                                DebugMode.Log(LogLevel.Info, "replacing " + SpecificConfig.Definition + " with " + data[1], "LoadConfigsFromText() 6");
                            }
                            else
                            {
                                Plugin.I.Log(LogLevel.Error, "Float expected. value could not be parsed to Float. value: " + data[1]);
                            }
                        }
                        else
                        {
                            Plugin.I.Log(LogLevel.Error, "Unknown config. " + SpecificConfig.GetType());
                        }

                        DebugMode.Log(LogLevel.Info, "NEW:" + SpecificConfig.BoxedValue, "LoadConfigsFromText() 7");

                    }
                }

            }

        }
        #endregion

        #region Config Handling
        public void AddToDictionary(ConfigEntryBase Config)
        {
            DictionaryOfAllSaveableConfigs.Add(Config.Definition.ToString(), Config);
        }

        private string[] GetCurrentConfig()
        {
            Regex RevertPrefix = new Regex(@"^\[.+\] (.+)");
            int index = 0;
            string[] CFG = new string[DictionaryOfAllSaveableConfigs.Count];
            foreach (string s in DictionaryOfAllSaveableConfigs.Keys)
            {
                object CurrentValue = DictionaryOfAllSaveableConfigs[s].BoxedValue;
                if (CurrentValue.GetType() == typeof(string))
                {
                    Match m = RevertPrefix.Match((string)CurrentValue);
                    if (m.Success & CurrentPack != ExternalPackHandler.DefaultNotated)
                    {
                        CurrentValue = m.Groups[1].Value;
                    }
                }

                CFG[index] = s + PackDataSplitChar + CurrentValue;

                index++;
            }
            return CFG;
        }
        private void WriteConfigsToExternalFile(string Path)
        {
            //string text = "";
            //foreach(string s in DictionaryOfAllSaveableConfigs.Keys)
            //{
            //    text += s + "#" + DictionaryOfAllSaveableConfigs[s].BoxedValue  +"\n";
            //}
            //File.WriteAllText(Path, text);
            if (CFG_EncodingType.Value == "Streamlined")
            {
                Plugin.I.Log(LogLevel.Info,"Writing StreamLined");
                File.WriteAllLines(Path, PackAudioHandler.ConvertToStreamLined(GetCurrentConfig(), false));
            }
            else if (CFG_EncodingType.Value == "Simplified")
            {
                Plugin.I.Log(LogLevel.Info,"Writing Simplified");
                File.WriteAllLines(Path, PackAudioHandler.ConvertToStreamLined(GetCurrentConfig(), true));
            }
            else
            {
                Plugin.I.Log(LogLevel.Info,"Writing Raw");

                File.WriteAllLines(Path, GetCurrentConfig());
            }
        }

        public void SaveConfig(PackAudioHandler CurrentPack)
        {
            CurrentPack.Configs = GetCurrentConfig();
            try
            {
                WriteConfigsToExternalFile(CurrentPack.GetConfigPath());
            }
            catch (Exception EXP)
            {
                Plugin.I.Log(LogLevel.Fatal,EXP);
            }

        }
        public void SaveCurrentSelectedConfig()
        {
            SaveConfig(GetPackAudioHandlerFromName(CFG_SelectedPack.Value));
        }
        public void UpdateActivePack(bool AlwaysWriteToDefault = false)
        {
            if (CurrentPack != CFG_SelectedPack.Value)
            {
                PackAudioHandler CurrentAudioPack = GetPackAudioHandlerFromName(CurrentPack);
                if (!CurrentAudioPack.IsNull)
                {
                    Plugin.I.Log(LogLevel.Info, "Saving Current PackConfig");
                    Plugin.I.Log(LogLevel.Info, "Writing to " + CurrentAudioPack.GetConfigPath());
                    SaveConfig(CurrentAudioPack);


                }
                else
                {
                    Plugin.I.Log(LogLevel.Error, "Current Pack could not be saved .Pack is not defined. If this is triggered during mod load up, disregard.");
                    //if (AlwaysWriteToDefault)
                    //{
                    //    Plugin.I.Log(LogLevel.Info, "In order to preserve current configs, searching for config again");
                    //    WriteConfigsToExternalFile(PackHandler.GetPackAudioHandlerFromName(CFG_SelectedPack.Value).GetConfigPath());
                    //}
                }
                Plugin.I.Log(LogLevel.Info, "Loading Pack" + CFG_SelectedPack.Value);
                CurrentAudioPack = GetPackAudioHandlerFromName(CFG_SelectedPack.Value);
                if (!CurrentAudioPack.IsNull)
                {
                    Plugin.I.Log(LogLevel.Info, "Loading " + CFG_SelectedPack.Value);
                    try
                    {
                        CurrentPack = CFG_SelectedPack.Value;//This must go here to stop infitite recursion.

                        //Audiohandler.clear queue


                        LoadConfigsFromText(CurrentAudioPack, DictionaryOfAllSaveableConfigs, true, CFG_WipeEmptyConfigs.Value);
                        Plugin.I.Log(LogLevel.Info, "Pack Loaded");

                        DebugMode.Log(LogLevel.Info, "Reloading Mod (includes clearing config", "UpdateActivePack()");


                        //initialiseAllConfigsOnly();


                    }
                    catch (Exception EXP)
                    {
                        Plugin.I.Log(LogLevel.Fatal,EXP);
                    }

                }
                else
                {
                    Plugin.I.Log(LogLevel.Error,"Could not Load Pack. Pack is not defined.");
                }

            }

        }
        #endregion
    }

    internal class PackAudioHandler
    {
        public AudioClip[] Audio;
        public string Name;
        public string[] Configs;
        public string Path;
        public bool IsNull;

        private const char PackSplitChar = '=';

        private static Regex LastInPath = new Regex(@"^.*[\\]([^\\]*$)");
        public PackAudioHandler(AudioClip[] Audio, string PackName, string[] PackConfigs, string Path)
        {
            this.Audio = Audio;
            Name = PackName;
            Configs = PackConfigs;
            this.Path = Path;
            IsNull = false;
        }
        public PackAudioHandler(string Path)
        {
            this.Path = Path;
            if (File.Exists(GetConfigPath()))
            {
                Plugin.I.Log(LogLevel.Info, "fetching Audio");
                Audio = AudioHandler.LoadAudioFromFolder(Path);
                Plugin.I.Log(LogLevel.Info, "fetching Config");
                Configs = File.ReadAllLines(GetConfigPath());
                Plugin.I.Log(LogLevel.Info, "Defining commonly used variables");
                Name = LastInPath.Match(Path).Groups[1].Value;
                IsNull = false;

                foreach(AudioClip a in Audio)
                {
                    a.name = Prefix(a.name);
                }
                Plugin.I.Log(LogLevel.Info, Name + " Is fetched!");
            }
            else
            {
                Plugin.I.Log(LogLevel.Error, "Config not found in: " + Path + ". Refusing to generate pack. Marked as Null");
                IsNull = true;
            }

        }
        public PackAudioHandler()
        {
            IsNull = true;
        }
        public static PackAudioHandler GenerateDefaultStandin(ExternalPackHandler PackHandler)
        {
            PackAudioHandler PAH;
            if (File.Exists(PackHandler.GetDefaultConfigPath()))
            {
                 PAH = new PackAudioHandler(new AudioClip[0], ExternalPackHandler.DefaultNotated, File.ReadAllLines(PackHandler.GetDefaultConfigPath()), PackHandler.GetDefaultPath());
            }
            else
            {
                PAH = new PackAudioHandler(new AudioClip[0], ExternalPackHandler.DefaultNotated, new string[0], PackHandler.GetDefaultPath());
                File.WriteAllText(PackHandler.GetDefaultConfigPath(), "");
            }
            return PAH;
        }
        public string GetConfigPath() => Path + "\\" + ExternalPackHandler.ConfigFileName;
        public string GetAudioNamePrefix() => "[" + Name + "] ";
        public string Prefix(string Base) => GetAudioNamePrefix() + Base;
        public static char DetectEncodingType(string[] Data, out bool IsSimplified)
        {
            IsSimplified = true;
            Regex Comb = new Regex(@"^(.+)\" + PackSplitChar + "(.+)$");
            Regex IsSimplifiedComb = new Regex(@"Set \d Sounds");
            foreach (string s in Data)
            {
                DebugMode.Log(LogLevel.Info, s, "DetectEncodingType() 1");

                if (IsSimplifiedComb.Match(s).Success)
                {
                    IsSimplified = false;
                }

            }
            foreach (string s in Data)
            {
                DebugMode.Log(LogLevel.Info, s, "DetectEncodingType() 2");

                if (!Comb.Match(s).Success)
                {
                    return 's';
                }
               // Plugin.I.Log(LogLevel.Info, s);
                
            }
            IsSimplified = false;
            return 'r';
        }
        public static string[] ConvertToStreamLined(string[] Raw, bool IsSimplified = false)
        {
            int Count = 0;
            List<StreamLinedCategory> Categories = new List<StreamLinedCategory>();
            foreach(string s in Raw)
            {
                
                string[] dat = s.Split('.');
                StreamLinedCategory tmp = StreamLinedCategory.SearchByName(dat[0], Categories);
                if (tmp == null)
                {
                    DebugMode.Log(LogLevel.Info, "Category Doesnt Already Exist, Creating New", "ConvertToStreamLined()");
                    tmp = new StreamLinedCategory(dat[0]);
                    Categories.Add(tmp);
                    Count+=2;
                }
                tmp.Data.Add(dat[1]);
                Count++;
            }

            if (IsSimplified)
            {

                Plugin.I.Log(LogLevel.Info, "All Categories:");
                foreach(StreamLinedCategory SLC in Categories)
                {
                    Plugin.I.Log(LogLevel.Info,SLC.Header);
                }

                Regex WeaponSetMarker = new Regex(@".+_Set$");
                string PrevWeaponSet = "";
                foreach(string s in Raw)
                {
                    string[] dat = s.Split('.');
                    string[] dat2 = dat[1].Split(PackSplitChar);
                    if (WeaponSetMarker.Match(dat2[0]).Success)
                    {
                        string WeaponSpecific = dat2[0];
                        StreamLinedCategory CurrentEntry = StreamLinedCategory.SearchByName(dat[0], Categories);
                        if (WeaponSpecific != PrevWeaponSet)
                        {
                            CurrentEntry.RemoveDataWith(WeaponSpecific);
                            PrevWeaponSet = WeaponSpecific;
                            CurrentEntry.Data.Add("-" + WeaponSpecific);
                            //Count Neutral.
                            Plugin.I.Log(LogLevel.Info, "New SubCategory: " + WeaponSpecific);
                        }

                        CurrentEntry.CombineData(
                            StreamLinedCategory.SearchByName("Set " + dat2[1] + " Sounds", Categories)
                            );
                        Count -= 2;
                    }
                }
            }

            string[] ReturnFile = new string[Count];
            Count = 0;

            Plugin.I.Log(LogLevel.Info, "Final Approach");
            Regex SetDetector = new Regex(@"Set (\d+) Sounds");
            foreach (StreamLinedCategory s in Categories)
            {
                if (!SetDetector.Match(s.Header).Success || !IsSimplified)
                {
                    Count++;
                    ReturnFile[Count] = "[" + s.Header + "]";
                    Count++;
                    foreach (string d in s.Data)
                    {
                        if (d[0] != '-')
                        {
                            
                            string[] dat = d.Split(PackSplitChar);
                            ReturnFile[Count] = dat[0] + PackSplitChar + dat[1];
                            
                        }
                        else
                        {
                            
                            ReturnFile[Count] = d;
                        }
                        Count++;
                    }
                }
            }
            return ReturnFile;
            
        }
        public static string[] ConvertToRaw(string[] StreamLined, bool IsSimplified = false)
        {
            Plugin.I.Log(LogLevel.Info, "Converting to Raw");

            //foreach(string s in StreamLined)
            //{
            //    Plugin.I.Log(LogLevel.Info, s);
            //}

            string ReturnString = "";

            Regex CategoryComb = new Regex(@"^\[(.+)\]$");
            Regex FieldComb = new Regex(@"^(.+)\"+PackSplitChar+"(.+)$");
            Regex SimplifiedCategoryComb = new Regex(@"-(.+)");
            string Category = "";
            Plugin.I.Log(LogLevel.Info, "First Part Of Converter");
            foreach(string s in StreamLined)
            {
                Match m = CategoryComb.Match(s);
                if (m.Success)
                {
                    Category = m.Groups[1].Value;
                }
                else if (SimplifiedCategoryComb.Match(s).Success & IsSimplified)
                {
                    Category = SimplifiedCategoryComb.Match(s).Groups[1].Value;
                }
                else
                {
                    m = FieldComb.Match(s);
                    if (m.Success)
                    {
                        ReturnString += Category+"."+ m.Groups[1].Value + PackSplitChar + m.Groups[2].Value + "\n";
                    }
                }
            }


            if (IsSimplified)
            {
                Plugin.I.Log(LogLevel.Info, "Second part (due to simplified format)");
                DebugMode.Log(LogLevel.Info, ReturnString, "ConvertToRaw() 1");
                StreamLined = ReturnString.Split("\n");
                ReturnString = "";
                int InternalCounter = -1;
                string OldPrefix = "";
                string LastArchset = "";
                Regex SoundSetComb = new Regex(@"^\d\)\s");//new Regex(@".*\d\)\s(Nez|Shoot|Locking)Sound$");
                foreach (string s in StreamLined)
                {
                    if (s.Length > 0)
                    {
                        Plugin.I.Log(LogLevel.Info, s);
                        string[] dat = s.Split('.');
                        string dat2 = dat[1].Split(PackSplitChar)[0];
                        if (SoundSetComb.Match(dat2).Success)
                        {
                            if (OldPrefix != dat[0])
                            {
                                OldPrefix = dat[0];

                                InternalCounter++;
                                Plugin.I.Log(LogLevel.Info, dat[0]);

                                ReturnString += LastArchset+"."+dat[0] + PackSplitChar.ToString() + InternalCounter.ToString() + "\n";



                            }
                            ReturnString += "Set " + InternalCounter + " Sounds." + dat[1] + "\n";
                        }
                        else
                        {
                            LastArchset = dat[0];
                            ReturnString += s + "\n";
                        }

                    }
                }
               
            }

            DebugMode.Log(LogLevel.Info,"RAW INFERRED:", "ConvertToRaw() 2");
            DebugMode.Log(LogLevel.Info, ReturnString, "ConvertToRaw() 3");
            return ReturnString.Split("\n");
        }
        internal class StreamLinedCategory
        {
            public string Header;
            public List<string> Data;
            public StreamLinedCategory(string Header)
            {
                this.Header = Header;
                Data = new List<string>();
            }
            public static bool ContainsName(string Name, List<StreamLinedCategory> List)
            {
                foreach(StreamLinedCategory s in List)
                {
                    if (s.Header == Name)
                    {
                        return true;
                    }
                }
                return false;
            }
            public static StreamLinedCategory SearchByName(string Name, List<StreamLinedCategory> List)
            {
                foreach (StreamLinedCategory s in List)
                {
                    if (s.Header == Name)
                    {
                        return s;
                    }
                }
                DebugMode.Log(LogLevel.Error, "Category Not Found " + Name, "SearchByName()");
                return null;
            }

            public static bool CheckIfSameData(StreamLinedCategory S1, StreamLinedCategory S2)
            {
                bool ReturnValue = true;
                if(S1.Data.Count == S2.Data.Count)
                {
                    foreach(string s in S1.Data)
                    {
                        if (!S2.Data.Contains(s))
                        {
                            ReturnValue = false;
                        }
                    }
                }
                else
                {
                    ReturnValue = false;
                }
                return ReturnValue;
            }
            public void CombineData(StreamLinedCategory OtherCategory, string PrependIdentifyer = "")
            {
                foreach(string s in OtherCategory.Data)
                {
                    this.Data.Add(PrependIdentifyer+s);
                }
            }
            public void RemoveDataWith(string String)
            {
                Regex R = new Regex(String);
                for(int i = 0; i < Data.Count; i++)
                {
                    if (R.Match(Data[i]).Success)
                    {
                        Data.RemoveAt(i);
                        i--;
                        if (i >= Data.Count)
                        {
                            break;
                        }
                    }


                }
            }
        }



    }
}
