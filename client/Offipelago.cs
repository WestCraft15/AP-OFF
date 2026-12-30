using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.Mono;
using FangamerRPG;
using HarmonyLib;
using Offipelago.Archipelago;
using Offipelago.Utils;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;

namespace Offipelago;

[BepInPlugin(PluginGUID, PluginName, PluginVersion)]
public class Offipelago : BaseUnityPlugin
{
	public const string PluginGUID = "com.westcraft.offipelago";
	public const string PluginName = "Offipelago";
	public const string PluginVersion = "1.0.0";

	public const string ModDisplayInfo = $"{PluginName} v{PluginVersion}";
	private const string APDisplayInfo = $"Archipelago v{ArchipelagoClient.APVersion}";
	public new static ManualLogSource Logger;
	public static ArchipelagoClient ArchipelagoClient;

	private void Awake()
	{
		// Plugin startup logic
		Logger = base.Logger;
		ArchipelagoClient = new ArchipelagoClient();
		ArchipelagoConsole.Awake();

		ArchipelagoConsole.LogMessage($"{ModDisplayInfo} loaded!");
#if DEBUG
		new GameObject("Explorer", [typeof(OffExplorer)])
		{
			hideFlags = HideFlags.HideAndDontSave
		};
#endif
	}

	private void OnGUI()
	{
		// show the mod is currently loaded in the corner
		GUI.Label(new Rect(16, 16, 300, 20), ModDisplayInfo);
		ArchipelagoConsole.OnGUI();

		string statusMessage;
		// show the Archipelago Version and whether we're connected or not
		if (ArchipelagoClient.Authenticated)
		{
			// if your game doesn't usually show the cursor this line may be necessary
			// Cursor.visible = false;

			statusMessage = " Status: Connected";
			GUI.Label(new Rect(16, 50, 300, 20), APDisplayInfo + statusMessage);
		}
		else
		{
			// if your game doesn't usually show the cursor this line may be necessary
			// Cursor.visible = true;

			statusMessage = " Status: Disconnected";
			GUI.Label(new Rect(16, 50, 300, 20), APDisplayInfo + statusMessage);
			GUI.Label(new Rect(16, 70, 150, 20), "Host: ");
			GUI.Label(new Rect(16, 90, 150, 20), "Player Name: ");
			GUI.Label(new Rect(16, 110, 150, 20), "Password: ");

			ArchipelagoClient.ServerData.Uri = GUI.TextField(new Rect(150, 70, 150, 20),
				ArchipelagoClient.ServerData.Uri);
			ArchipelagoClient.ServerData.SlotName = GUI.TextField(new Rect(150, 90, 150, 20),
				ArchipelagoClient.ServerData.SlotName);
			ArchipelagoClient.ServerData.Password = GUI.TextField(new Rect(150, 110, 150, 20),
				ArchipelagoClient.ServerData.Password);

			// requires that the player at least puts *something* in the slot name
			if (GUI.Button(new Rect(16, 130, 100, 20), "Connect") &&
				!ArchipelagoClient.ServerData.SlotName.IsNullOrWhiteSpace())
			{
				ArchipelagoClient.Connect();
			}
		}
		// this is a good place to create and add a bunch of debug buttons
	}

	[HarmonyPatch(typeof(FPGOverworldMode), "ApplyMapPatch", MethodType.Enumerator)]
	public class ApplyPostPatch
	{
		public static readonly MethodInfo PatchInfo = SymbolExtensions.GetMethodInfo(() => Patch());

		// Places a call to the Patch() function inside of the FPGOverworldMode.ApplyMapPatch() function.
		// It has to be done using the transpiled code because the function is async.
		static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			var found = 0;
			foreach (var instruction in instructions)
			{
				yield return instruction;
				if (instruction.opcode == OpCodes.Brfalse)
				{
					found++;
					if (found == 5)
					{
						yield return new CodeInstruction(OpCodes.Call, PatchInfo);
					}
				}
			}
		}

		// Applies a post patch to the room, if the corresponding function is found in the Patches class.
		static void Patch()
		{
			string patch = "Post_" + FPGOverworldMode.instance.gameState.map[..3];

			MethodInfo patchMethod = typeof(Patches.Patches).GetMethod(patch);

			if (patchMethod != null)
			{
				Logger.LogDebug($"Found post patch for room {FPGOverworldMode.instance.gameState.map[..3]}");
				patchMethod.Invoke(null, []);
			}
		}
	}

	[HarmonyPatch(typeof(FPGOverworldMode), "DoMapTravel", MethodType.Enumerator)]
	public class ApplyPrePatch
	{
		public static readonly MethodInfo PatchInfo = SymbolExtensions.GetMethodInfo(() => Patch());

#if DEBUG
		// Calls OffExplorer.NewRoom() when a new room is loaded.
		static void Postfix()
		{
			if (FPGOverworldMode.instance.isReady)
			{
				OffExplorer.instance.NewRoom();
			}
		}
#endif

		// Places a call to the Patch() function inside of the FPGOverworldMode.DoMapTravel() function.
		// It has to be done using the transpiled code because the function is async.
		static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			var found = 0;
			foreach (var instruction in instructions)
			{
				yield return instruction;
				if (instruction.opcode == OpCodes.Brfalse)
				{
					found++;
					if (found == 3)
					{
						yield return new CodeInstruction(OpCodes.Call, PatchInfo);
					}
				}
			}
		}

		// Applies a pre patch to the room, if the corresponding function is found in the Patches class.
		// You'll likely never need to make a pre patch, unless the room you're patching isn't already patched by the game.
		// Confusing, huh?
		static void Patch()
		{
			string patch = "Pre_" + FPGOverworldMode.instance.gameState.map[..3];

			MethodInfo patchMethod = typeof(Patches.Patches).GetMethod(patch);

			if (patchMethod != null)
			{
				Logger.LogDebug($"Found pre patch for room {FPGOverworldMode.instance.gameState.map[..3]}");
				patchMethod.Invoke(null, []);
			}
		}
	}
}