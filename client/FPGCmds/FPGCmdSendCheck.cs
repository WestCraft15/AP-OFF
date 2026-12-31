using FangamerRPG;

namespace AP_OFF.FPGCmds;

// An FPGCommand that sends an Archipelago check when activated.
internal class FPGCmdSendCheck(long locationID) : FPGCommand
{
    public long locationID = locationID;

    public override void Activate(FPGLogicInterpreter logic)
    {
        APOff.ArchipelagoClient.CompleteLocationChecksAsync(locationID);

        APOff.Logger.LogMessage($"Sent Check: {locationID}");
    }
}
