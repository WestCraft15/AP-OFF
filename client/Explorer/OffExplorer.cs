using AP_OFF.Utils;
using BepInEx.Logging;
using FangamerRPG;
using HarmonyLib;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace AP_OFF.Explorer;

public class OffExplorer : MonoBehaviour
{
	private int current_actor = 1;

	private static readonly Dictionary<string, string> action_mappings = new() {
		{"next_room", "p"},
		{"prev_room", "o"},
		{"toggle_alpha", "1"},
		{"toggle_omega", "2"},
		{"toggle_epsilon", "3"},
		{"level_alpha", "7"},
		{"level_omega", "8"},
		{"level_epsilon", "9"},
		{"toggle_noclip", "n"},
		{"up", "i"},
		{"down", "k"},
		{"accept", "l"},
		{"list", "j"},
	};

	private readonly Dictionary<string, InputAction> actions = [];

	public static OffExplorer instance;

	private static readonly ManualLogSource logger = BepInEx.Logging.Logger.CreateLogSource("OffExplorer");

	public bool noclip = false;

	struct Message(string message)
	{
		public string message = message;
		public double time = 3;
	}

	private static readonly List<Message> messages = [];

	// Runs once when the instance is created.
	void Start()
	{
		logger.LogInfo("Started OFF Explorer v1.0");

		foreach (var action in action_mappings)
		{
			InputAction inputAction = new(binding: $"/Keyboard/{action.Value}");
			actions.Add(action.Key, inputAction);
			inputAction.Enable();
		}

		instance = this;
	}

	bool Pressed(string action) => actions[action].WasPressedThisFrame();

	// Runs on every frame.
	// Handles keybinds, as well as updating the message display.
	void Update()
	{
		if (FPGOverworldMode.instance is null)
			return;

		if (Pressed("toggle_noclip"))
		{
			ArchipelagoConsole.LogMessage(noclip ? "Noclip deactivated" : "Noclip activated");
			noclip = !noclip;
		}

		if (Pressed("next_room"))
		{
			ArchipelagoConsole.LogMessage("Loading next scene");
			FPGOverworldMode.instance.PrepareMapTravel(System.IO.Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(SceneManager.GetActiveScene().buildIndex + 1)), new Vector2Int(0, 0), GridDirection.North);
		}

		if (Pressed("prev_room"))
		{
			ArchipelagoConsole.LogMessage("Loading previous scene");
			FPGOverworldMode.instance.PrepareMapTravel(System.IO.Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(SceneManager.GetActiveScene().buildIndex - 1)), new Vector2Int(0, 0), GridDirection.North);
		}

		if (Pressed("toggle_alpha"))
		{
			var enabled = FPGOverworldMode.instance.gameState.GetActivePartyMembers().Any((m) => m.characterID == 2);
			if (enabled)
				FPGOverworldMode.instance.RemoveFromParty(2);
			else
				FPGOverworldMode.instance.AddToParty(2);
			ArchipelagoConsole.LogMessage(enabled ? "Alpha disabled" : "Alpha enabled");
		}

		if (Pressed("toggle_omega"))
		{
			var enabled = FPGOverworldMode.instance.gameState.GetActivePartyMembers().Any((m) => m.characterID == 3);
			if (enabled)
				FPGOverworldMode.instance.RemoveFromParty(3);
			else
				FPGOverworldMode.instance.AddToParty(3);
			ArchipelagoConsole.LogMessage(enabled ? "Omega disabled" : "Omega enabled");
		}

		if (Pressed("toggle_epsilon"))
		{
			var enabled = FPGOverworldMode.instance.gameState.GetActivePartyMembers().Any((m) => m.characterID == 4);
			if (enabled)
				FPGOverworldMode.instance.RemoveFromParty(4);
			else
				FPGOverworldMode.instance.AddToParty(4);
			ArchipelagoConsole.LogMessage(enabled ? "Epsilon disabled" : "Epsilon enabled");
		}

		if (Pressed("level_alpha"))
		{
			FPGOverworldMode.instance.gameState.partyMemberStates[3].LevelUp(1);
			ArchipelagoConsole.LogMessage("Alpha leveled up");
		}

		if (Pressed("level_omega"))
		{
			FPGOverworldMode.instance.gameState.partyMemberStates[4].LevelUp(1);
			ArchipelagoConsole.LogMessage("Omega leveled up");
		}

		if (Pressed("level_epsilon"))
		{
			FPGOverworldMode.instance.gameState.partyMemberStates[5].LevelUp(1);
			ArchipelagoConsole.LogMessage("Epsilon leveled up");
		}

		if (Pressed("up"))
		{
			current_actor++;
			var actor = GetActor(current_actor);
			if (actor is null)
				ArchipelagoConsole.LogMessage($"No actor with id {current_actor}");
			else
				ArchipelagoConsole.LogMessage($"Selected actor {current_actor} ({actor.name})");
		}

		if (Pressed("down"))
		{
			current_actor--;
			var actor = GetActor(current_actor);
			if (actor is null)
				ArchipelagoConsole.LogMessage($"No actor with id {current_actor}");
			else
				ArchipelagoConsole.LogMessage($"Selected actor {current_actor} ({actor.name})");
		}

		if (Pressed("accept"))
		{
			var actor = GetActor(current_actor);
			if (actor is null)
				return;
			string states = "";
			for (var i = 0; i < actor.states.Count; i++)
			{
				states += $"    {i}:\n";
				for (var j = 0; j < actor.states[i].commands.Count; j++)
				{
					var desc = CommandDescription(actor.states[i].commands[j]);
					states += $"{Indent(actor.states[i].commands[j])}      {j}: {desc}\n";
				}
			}
			logger.LogInfo($"\nInfo for actor {current_actor} ({actor.name}):\n  Position: {actor.GetTruePosition()}\n  States:\n{states}");
			ArchipelagoConsole.LogMessage($"Actor info printed to console");
		}

		if (Pressed("list"))
		{
			ScanRoom();
		}
	}

	// Runs after a room is loaded.
	public void NewRoom()
	{
		//ScanRoom(); // not super useful right now
		current_actor = 1;
	}

	// Scans all actors in a room and logs any that are of note.
	public void ScanRoom()
	{
		ArchipelagoConsole.LogMessage($"Important actors for room {FPGOverworldMode.instance.GetCurrentMapComponent().GetMapName()[..3]} printed to console");

		var actors = (FPGOverworldMode.instance.GetCurrentMapComponent()?.GetLogicActors()) ?? [];

		logger.LogInfo($"Important actors for room {FPGOverworldMode.instance.GetCurrentMapComponent().GetMapName()[..3]}:");

		foreach (var actor in actors)
		{
			bool hasText = false;
			bool isChest = false;
			for (var i = 0; i < actor.states.Count; i++)
			{
				for (var j = 0; j < actor.states[i].commands.Count; j++)
				{
					if (!hasText && actor.states[i].commands[j].GetType().Name.Contains("Text"))
					{
						logger.LogInfo($"Actor {actor.eventID} ({actor.name}) contains text");
						hasText = true;
					}
					if (!isChest && actor.states[i].commands[j].GetType() == typeof(FPGCmdChangeInventory))
					{
						logger.LogInfo($"Actor {actor.eventID} ({actor.name}) is possibly a check");
						isChest = true;
					}
				}
			}
		}
	}

	/// <summary>
	/// Gets an actor by it's <paramref name="eventID"/>.
	/// </summary>
	/// <param name="eventID">The id of the actor to find.</param>
	/// <returns>The actor, if one was found. Null otherwise.</returns>
	private static FPGLogicActor GetActor(int eventID)
	{
		return FindObjectsByType<FPGLogicActor>(FindObjectsSortMode.None).FirstOrDefault(actor => actor.eventID == eventID);
	}

	// Gets a string representation of an FPGCommand.
	private static string CommandDescription(FPGCommand command)
	{
		switch (command.GetType().Name)
		{
			case "FPGCmdShowChoices":
				return "ShowChoices";

			case "FPGCmdIfChoice":
				return $"If (Choice == \"{((FPGCmdIfChoice)command).choice}\")";

			case "FPGCmdIf":
				return $"If ({FormatIfConditions(((FPGCmdIf)command).conditions)})";

			case "FPGCmdElse":
				return "Else";

			case "FPGCmdEndIf":
				return "EndIf";

			case "FPGCmdEndChoices":
				return "EndChoices";

			case "FPGCmdGoto":
				return $"Goto {((FPGCmdGoto)command).label}";

			case "FPGCmdLabel":
				return $"Label {((FPGCmdLabel)command).name}:";

			case "FPGCmdShowTextUntranslated":
			case "FPGCmdShowText":
				return $"ShowText {((FPGCmdShowText)command).text.Replace("\n", "\\n")}";

			case "FPGCmdChangeInventory":
				return $"{(((FPGCmdChangeInventory)command).operation == FPGCmdChangeInventory.OpType.Increase ? "Increase" : "Decrease")} {((FPGCmdChangeInventory)command).item.itemInfo.GetLocalizedName()} by {(((FPGCmdChangeInventory)command).valueType == FPGCmdChangeInventory.ValueType.Constant ? ((FPGCmdChangeInventory)command).valueConstant : $"variable {((FPGCmdChangeInventory)command).valueVariable}")}";

			default:
				return command.GetType().Name;
		}
	}

	// Separate function specifically to format the conditions in an FPGCmdIf.
	private static string FormatIfConditions(List<FPGCondition> conditions)
	{
		string cond = "";

		for (var i = 0; i < conditions.Count; i++)
		{
			if (i > 0) { cond += " && "; }
			cond += "";
			cond += conditions[i].GetType().Name switch
			{
				"FPGCondSwitch" => $"{(((FPGCondSwitch)conditions[i]).value ? "" : "!")}Switch{((FPGCondSwitch)conditions[i]).variable}",
				"FPGCondVariable" => $"Variable{((FPGCondVariable)conditions[i]).variable} {FormatOperandType(((FPGCondVariable)conditions[i]).operation)} {(((FPGCondVariable)conditions[i]).valueType == FPGCondVariable.ValueType.Constant ? $"{((FPGCondVariable)conditions[i]).valueConstant}" : $"Variable{((FPGCondVariable)conditions[i]).valueVariable}")}",
				_ => conditions[i].GetType().Name,
			};
		}

		return cond;
	}

	// Converts FPGCondVariable.OpType into a more standard notation.
	private static string FormatOperandType(FPGCondVariable.OpType opType) => opType switch
	{
		FPGCondVariable.OpType.Equals => "==",
		FPGCondVariable.OpType.NotEquals => "!=",
		FPGCondVariable.OpType.EqOrMore => ">=",
		FPGCondVariable.OpType.EqOrLess => "<=",
		FPGCondVariable.OpType.More => ">",
		FPGCondVariable.OpType.Less => "<",
		_ => "?",
	};

	// Returns a string of spaces for indentation.
	private static string Indent(FPGCommand command)
	{
		string str = "";
		for (var i = 0; i < command.indent; i++)
		{
			str += "  ";
		}
		return str;
	}

	// Activates noclip by simply telling the game that all movement is valid.
	[HarmonyPatch(typeof(FPGLogicActor), "ValidateMove")]
	public class NoClipPatch
	{
		static void Postfix(ref FPGLogicActor __instance, ref GridMoveInfo __result)
		{
			if (__instance is FPGOverworldPawn && instance.noclip)
			{
				__result.actorMoveValid = true;
				__result.boatMoveValid = true;
			}
		}
	}
}
