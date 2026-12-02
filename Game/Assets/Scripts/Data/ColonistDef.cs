using System.Collections.Generic;
using UnityEngine;

namespace Raft
{
    // Một thuyền viên (GDD 6): hình, ưu điểm, nhược điểm, đặc điểm.
    [CreateAssetMenu(menuName = "Raft/Colonist", fileName = "Colonist")]
    public class ColonistDef : ScriptableObject
    {
        public string displayName = "Crew";
        public Sprite idle, walk1, walk2, work, swim1, swim2, sit;
        public List<WorkType> strengths = new List<WorkType>();
        public List<WorkType> weaknesses = new List<WorkType>();
        public List<TraitDef> traits = new List<TraitDef>();
    }
}
