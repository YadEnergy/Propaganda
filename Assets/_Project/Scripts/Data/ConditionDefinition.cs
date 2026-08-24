using UnityEngine;

namespace ProjectTruth.Data
{
    [CreateAssetMenu(fileName = "Condition", menuName = "Project Truth/Content/Condition")]
    public sealed class ConditionDefinition : StableIdentifiedScriptableObject
    {
        [SerializeField] private string designerName;

        public string DesignerName => designerName;
    }
}
