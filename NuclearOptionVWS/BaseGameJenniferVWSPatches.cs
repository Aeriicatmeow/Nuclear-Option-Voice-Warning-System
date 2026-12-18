using HarmonyLib;
using NuclearOption.PhysicalHUD;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace NuclearOptionVWS
{
    //This exists to handle the newly added extension to Jennifer, Nuclear Options Base Game VWS. Added in 0.35


    //For STALL/AOA
    [HarmonyPatch(typeof(PhysicalAoADisplay), nameof(PhysicalAoADisplay.Initialize))]
    internal static class AoAPatchToSaveJennifer
    {
        static void Postfix(AudioClip ___stallVoice)
        {
            DefaultJenniferAudio.DefaultJenniferStall = ___stallVoice;
        }
    }
    [HarmonyPatch(typeof(PhysicalAoADisplay), nameof(PhysicalAoADisplay.Refresh))]
    internal static class AoAPatchToRemoveAoAJennifer
    {
        static void Prefix(ref AudioClip ___stallVoice)
        {
            ___stallVoice = Plugin.I.GetJenniferAudioClipSTALL();
        }
    }

    //For Altitide
    [HarmonyPatch(typeof(CockpitWarningLights), nameof(CockpitWarningLights.CockpitWarningLight_OnInitialize))]
    internal static class ALTPatchToSaveJennifer
    {
        static void Postfix(AudioClip ___terrainWarningClip)
        {
            DefaultJenniferAudio.DefaultJenniferAltitude = ___terrainWarningClip;
        }
    }
    [HarmonyPatch(typeof(CockpitWarningLights),"Update")]
    internal static class ALTPatchToRemoveALTJennifer
    {
        static void Prefix(ref AudioClip ___terrainWarningClip, bool ___terrainWarningActive, float ___lastAudibleTerrainWarning, TerrainWarningSystem ___terrainWarning)
        {
            ___terrainWarningClip = Plugin.I.GetJenniferAudioClipALT(___terrainWarningActive,___lastAudibleTerrainWarning,___terrainWarning.Urgency);
        }
    }

    //ForFuel
    [HarmonyPatch(typeof(PhysicalFuelGauge), nameof(PhysicalFuelGauge.Initialize))]
    internal static class FUELPatchToSaveJennifer
    {
        static void Postfix(AudioClip ___lowFuelClip)
        {
            DefaultJenniferAudio.DefaultJenniferStall = ___lowFuelClip;
        }
    }
    [HarmonyPatch(typeof(PhysicalFuelGauge), nameof(PhysicalFuelGauge.Refresh))]
    internal static class FUELPatchToRemoveALTJennifer
    {
        static void Prefix(ref AudioClip ___lowFuelClip)
        {
            ___lowFuelClip = Plugin.I.GetJenniferAudioClipFUEL();
        }
    }
}
