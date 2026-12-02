using UnityEngine;

namespace Raft
{
    // Loại việc thuyền viên làm (GDD 3, 6.2). Thứ tự = thứ tự cột ưu tiên trên giao diện.
    public enum WorkType { Build, Haul, Salvage, Fish, Cook, Gather }

    public static class WorkNames
    {
        public static string Short(WorkType w)
        {
            switch (w)
            {
                case WorkType.Build: return "Build";
                case WorkType.Haul: return "Haul";
                case WorkType.Salvage: return "Salvage";
                case WorkType.Fish: return "Fish";
                case WorkType.Cook: return "Cook";
                default: return "Gather";
            }
        }
    }

    [System.Serializable]
    public struct ItemAmount
    {
        public ItemDef item;
        public int amount;
    }

    [System.Serializable]
    public struct LootEntry
    {
        public ItemDef item;
        public int min, max;
        public float weight;
    }

    public enum BuildKind { Floor, Bed, Storage, Stove, Catcher, WaterTank }

    [System.Serializable]
    public struct StartBuilding
    {
        public BuildDef def;
        public Vector2Int cell;
    }
}
