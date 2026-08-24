using System.Collections.Generic;
using UnityEngine;

namespace ProjectTruth.Data
{
    [CreateAssetMenu(fileName = "ReportPool", menuName = "Project Truth/Content/Report Pool")]
    public sealed class ReportPoolDefinition : StableIdentifiedScriptableObject
    {
        [SerializeField] private string designerName;
        [SerializeField] private List<ReportData> reports = new List<ReportData>();
        public string DesignerName => designerName;
        public IReadOnlyList<ReportData> Reports => reports;

        protected override void OnValidate()
        {
            base.OnValidate();
            HashSet<ReportData> unique = new HashSet<ReportData>();
            foreach (ReportData report in reports)
            {
                if (report == null)
                    Debug.LogWarning($"Report Pool '{name}' contains a null Report.", this);
                else if (!unique.Add(report))
                    Debug.LogWarning($"Report Pool '{name}' repeats Report '{report.name}'.", this);
            }
        }
    }
}
