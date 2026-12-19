using Space.Enums;

namespace YourBuddy
{
    // The three duties by index (0 oxygen, 1 fuel, 2 energy), one table for every caller. docs/resources.md
    internal static class ResourceKinds
    {
        internal const int Oxygen = 0;
        internal const int Fuel = 1;

        private static readonly (string Label, ResourceType Type)[] Kinds =
            [("oxygen", ResourceType.Oxygen), ("fuel", ResourceType.Fuel), ("energy", ResourceType.Energy)];

        internal static int Count => Kinds.Length;
        internal static string Label(int kind) => Kinds[kind].Label;
        internal static ResourceType Type(int kind) => Kinds[kind].Type;
        internal static string Article(int kind) => kind == Fuel ? "a" : "an";

        // The kind a typed label names, or -1.
        internal static int Of(string label)
        {
            string key = label.ToLowerInvariant();
            for (int kind = 0; kind < Kinds.Length; kind++)
            {
                if (Kinds[kind].Label == key) return kind;
            }
            return -1;
        }

        internal static string LabelOf(ResourceType type)
        {
            foreach (var kind in Kinds)
            {
                if (kind.Type == type) return kind.Label;
            }
            return type.ToString().ToLowerInvariant();
        }

        // The ship's capacity and charge of `kind`; false when its controller is missing.
        internal static bool Levels(SpaceShip ship, int kind, out int capacity, out int value)
        {
            capacity = value = 0;
            switch (kind)
            {
                case Oxygen:
                    if (ship.OxygenManager == null) return false;

                    capacity = ship.OxygenManager.Capacity;
                    value = ship.OxygenManager.RemainingOxygen;
                    return true;
                case Fuel:
                    if (ship.FuelManager == null) return false;

                    capacity = ship.FuelManager.Capacity;
                    value = ship.FuelManager.Fuel;
                    return true;
                default:
                    if (ship.EnergyManager == null) return false;

                    capacity = ship.EnergyManager.Capacity;
                    value = ship.EnergyManager.Energy;
                    return true;
            }
        }

        // The game's own drain, for buddy_dev drain.
        internal static bool Reduce(SpaceShip ship, int kind, int amount) => kind switch
        {
            Oxygen => ship.OxygenManager.TryReduceOxygen(amount),
            Fuel => ship.FuelManager.TryConsumeFuel(amount),
            _ => ship.EnergyManager.TryReduceEnergy(amount),
        };
    }
}
