namespace Ridas.OreMonitor
{
    // TEMPORARY owner test control, not a production feature. Deleting this file removes it completely.
    // It is the game's own cursor action: aim at the monitor and press Interact. Extract, digging, building and rotating keep their native meaning.
    public sealed partial class OreMonitorEntity
    {
        public override bool GetCursorActions(out MachineCursorAction left, out MachineCursorAction right)
        {
            left = default;
            right = new MachineCursorAction("DEMO: next state");
            return true;
        }
        public override void DoRightAction(Player player, float period) =>
            Show((OreMonitorState)(((int)State + 1) % OreMonitorSettings.States.Length));
    }
}
