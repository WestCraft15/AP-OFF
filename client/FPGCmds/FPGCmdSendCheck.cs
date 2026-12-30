using FangamerRPG;

namespace Offipelago.FPGCmds;

// An FPGCommand that sends an Archipelago check when activated.
internal class FPGCmdSendCheck(long locationID) : FPGCommand
{
    public long locationID = locationID;

    public override void Activate(FPGLogicInterpreter logic)
    {
        Offipelago.ArchipelagoClient.session.Locations.CompleteLocationChecksAsync(locationID);

        Offipelago.Logger.LogMessage($"Sent Check: {locationID}");
    }
}
