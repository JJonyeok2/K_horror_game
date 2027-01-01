using System;

namespace KHorrorGame.Migration
{
    public enum VanTerminalCommandType
    {
        ReviewCargo,
        SellAllCargo,
        SellSelectedCargo,
        EndDay,
        DepartOrReturn
    }

    [Serializable]
    public sealed class VanTerminalCommand
    {
        public VanTerminalCommand(
            VanTerminalCommandType type,
            string label,
            bool isEnabled,
            string disabledReason,
            int priority)
        {
            Type = type;
            Label = string.IsNullOrWhiteSpace(label) ? type.ToString() : label;
            IsEnabled = isEnabled;
            DisabledReason = isEnabled ? string.Empty : disabledReason ?? string.Empty;
            Priority = priority;
        }

        public VanTerminalCommandType Type { get; private set; }
        public string Label { get; private set; }
        public bool IsEnabled { get; private set; }
        public string DisabledReason { get; private set; }
        public int Priority { get; private set; }

        public string DisplayText()
        {
            return IsEnabled
                ? "[ ] " + Label
                : "[X] " + Label + " - " + DisabledReason;
        }
    }
}
