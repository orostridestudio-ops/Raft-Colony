using System.Collections.Generic;
using UnityEngine;

namespace Raft
{
    // Một tab ở thanh xây: tên, icon, các công trình trong tab. Danh sách tab nằm trong GameConfig.
    [CreateAssetMenu(menuName = "Raft/Build Category", fileName = "BuildCategory")]
    public class BuildCategory : ScriptableObject
    {
        public string displayName = "Tab";
        public Sprite icon;
        public List<BuildDef> builds = new List<BuildDef>();
    }
}
