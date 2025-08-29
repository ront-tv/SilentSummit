using Photon.Voice.Unity;
using HarmonyLib;
using UnityEngine;

namespace SilentSummit.Patches;

[HarmonyPatch(typeof(CharacterVoiceHandler))]
public class VoicePatch
{
    public const byte ALIVE_VOICE_GROUP = 1;
    public const byte GHOST_VOICE_GROUP = 2;
    
    private static bool? previousGhostState = null;
    
    /**
     * Update patch to dynamically change voice transmission and listening groups
     */
    [HarmonyPatch("Update")]
    [HarmonyPostfix]
    public static void UpdatePatch(CharacterVoiceHandler __instance)
    {
        if (__instance.m_character == null || !__instance.m_character.IsLocal || __instance.m_character.isBot)
            return;
            
        Recorder recorder = __instance.m_Recorder;
        if (recorder == null) 
            return;
        
        bool isGhost = __instance.m_character.Ghost != null;
        
        byte targetGroup = isGhost ? GHOST_VOICE_GROUP : ALIVE_VOICE_GROUP;
        
        if (recorder.InterestGroup != targetGroup)
        {
            recorder.InterestGroup = targetGroup;
            Plugin.Log.LogInfo($"[VOICE MOD] Set voice transmission group for {__instance.m_character.characterName} to {(isGhost ? "GHOST" : "ALIVE")} (group {targetGroup})");
        }
        
        if (previousGhostState != isGhost)
        {
            previousGhostState = isGhost;
            Plugin.Log.LogInfo($"[VOICE MOD] Ghost state changed to: {(isGhost ? "GHOST" : "ALIVE")} - updating listening groups");
            UpdateLocalPlayerListeningGroups(isGhost);
        }
    }
    
    /**
     * Patch Start method to set up initial listening groups
     */
    [HarmonyPatch("Start")]
    [HarmonyPostfix] 
    public static void StartPatch(CharacterVoiceHandler __instance)
    {
        if (__instance.m_character == null || !__instance.m_character.IsLocal || __instance.m_character.isBot)
            return;
            
        Plugin.Log.LogInfo($"[VOICE MOD] Starting voice handler for local character: {__instance.m_character.characterName}");
            
        Character localCharacter = Player.localPlayer?.character;
        if (localCharacter == null) 
            return;
            
        bool isGhost = localCharacter.Ghost != null;
        Plugin.Log.LogInfo($"[VOICE MOD] Initial state - Character is: {(isGhost ? "GHOST" : "ALIVE")}");
        UpdateLocalPlayerListeningGroups(isGhost);
    }
    
    /**
     * Helper to update listening groups based on ghost state
     */
    private static void UpdateLocalPlayerListeningGroups(bool isGhost)
    {
        Plugin.Log.LogInfo($"[VOICE MOD] Attempting to update listening groups for {(isGhost ? "ghost" : "alive")} player");
        
        if (VoiceClientHandler.m_VoiceConnection?.Client?.LoadBalancingPeer != null)
        {
            byte[] listenGroups;

            if (isGhost)
            {
                listenGroups = new byte[] { ALIVE_VOICE_GROUP, GHOST_VOICE_GROUP };
                Plugin.Log.LogInfo("[VOICE MOD] Local player is now a ghost - can hear both alive and ghost voices");
            }
            else
            {
                listenGroups = new byte[] { ALIVE_VOICE_GROUP };
                Plugin.Log.LogInfo("[VOICE MOD] Local player is alive - can only hear alive voices");
            }

            Plugin.Log.LogInfo($"[VOICE MOD] Setting listening groups to: [{string.Join(", ", listenGroups)}]");

            VoiceClientHandler.m_VoiceConnection.Client.LoadBalancingPeer.OpChangeGroups(new byte[0], listenGroups);
            Plugin.Log.LogInfo("[VOICE MOD] Successfully updated listening groups");
        }
        else
        {
            Plugin.Log.LogWarning("[VOICE MOD] VoiceConnection is null or not ready");
        }
    }
}

/**
 * Patch VoiceClientHandler to handle initial group setup
 */
[HarmonyPatch(typeof(VoiceClientHandler))]
public class VoiceClientHandlerPatch
{
    [HarmonyPatch("InitNetworkVoice")]
    [HarmonyPostfix]
    public static void InitNetworkVoicePatch()
    {
        Plugin.Log.LogInfo("[VOICE MOD] InitNetworkVoice called - setting up initial listening groups");
        
        Character localCharacter = Player.localPlayer?.character;
        if (localCharacter != null)
        {
            bool localIsGhost = localCharacter.Ghost != null;
            byte[] listenGroups = localIsGhost ? 
                new byte[] { VoicePatch.ALIVE_VOICE_GROUP, VoicePatch.GHOST_VOICE_GROUP } :  // Ghosts hear both groups
                new byte[] { VoicePatch.ALIVE_VOICE_GROUP };                                 // Alive hear only alive group
                
            if (VoiceClientHandler.m_VoiceConnection?.Client?.LoadBalancingPeer != null)
            {
                VoiceClientHandler.m_VoiceConnection.Client.LoadBalancingPeer.OpChangeGroups(new byte[0], listenGroups);
                Plugin.Log.LogInfo($"[VOICE MOD] Initialized voice listening groups for {(localIsGhost ? "ghost" : "alive")} player");
            }
        }
    }
}