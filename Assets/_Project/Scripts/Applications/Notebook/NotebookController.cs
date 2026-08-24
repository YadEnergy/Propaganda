using System.Collections.Generic;
using ProjectTruth.Core;
using ProjectTruth.Data;
using ProjectTruth.Gameplay;
using ProjectTruth.UI;
using UnityEngine;

namespace ProjectTruth.Applications.Notebook
{
    [DisallowMultipleComponent]
    public sealed class NotebookController : MonoBehaviour
    {
        [Header("Runtime State")]
        [SerializeField] private GameSession gameSession;
        [SerializeField] private AppWindow notebookWindow;

        [Header("Authored Notebook")]
        [SerializeField] private RectTransform narrativeContent;
        [SerializeField] private NarrativeItemView narrativeItemPrefab;
        [SerializeField] private string neutralPlaceholder = "—";

        [Header("Desktop Notification")]
        [SerializeField] private NotificationBadge notificationBadge;

        private readonly Dictionary<NarrativeDefinition, NarrativeItemView> rows =
            new Dictionary<NarrativeDefinition, NarrativeItemView>();
        private readonly Dictionary<NarrativeDefinition, int> acknowledgedDisplayStates =
            new Dictionary<NarrativeDefinition, int>();
        private bool baselineInitialized;

        private void OnEnable()
        {
            if (gameSession != null)
            {
                gameSession.NarrativeChanged += HandleNarrativeChanged;
                gameSession.DayChanged += HandleDayChanged;
            }

            if (notebookWindow != null)
            {
                notebookWindow.BroughtToFront += HandleNotebookBroughtToFront;
            }
        }

        private void Start()
        {
            InitializeNotebook(false);
        }

        private void OnDisable()
        {
            if (gameSession != null)
            {
                gameSession.NarrativeChanged -= HandleNarrativeChanged;
                gameSession.DayChanged -= HandleDayChanged;
            }

            if (notebookWindow != null)
            {
                notebookWindow.BroughtToFront -= HandleNotebookBroughtToFront;
            }
        }

        private void HandleDayChanged(DayDefinition day, int dayIndex)
        {
            if (dayIndex == 0)
            {
                baselineInitialized = false;
                acknowledgedDisplayStates.Clear();
            }

            InitializeNotebook(dayIndex == 0);
        }

        private void HandleNarrativeChanged(
            NarrativeDefinition narrative,
            int previousStrength,
            int currentStrength)
        {
            if (!InitializeNotebook(false))
            {
                return;
            }

            List<NarrativeDefinition> changedNarratives = RefreshRowsAndFindChanges();
            if (notebookWindow != null && notebookWindow.IsFrontMost)
            {
                HighlightAndAcknowledge(changedNarratives);
            }
            else
            {
                UpdateBadge(changedNarratives.Count);
            }
        }

        private void HandleNotebookBroughtToFront()
        {
            if (!InitializeNotebook(false))
            {
                return;
            }

            HighlightAndAcknowledge(RefreshRowsAndFindChanges());
        }

        private bool InitializeNotebook(bool resetBaseline)
        {
            if (
                gameSession == null ||
                gameSession.Campaign == null ||
                gameSession.NarrativeStates.Count == 0 ||
                narrativeContent == null ||
                narrativeItemPrefab == null)
            {
                return false;
            }

            SynchronizeRows();
            if (!baselineInitialized || resetBaseline)
            {
                SnapshotAcknowledgedStates();
                baselineInitialized = true;
                UpdateBadge(0);
            }
            else
            {
                UpdateBadge(RefreshRowsAndFindChanges().Count);
            }

            return true;
        }

        private void SynchronizeRows()
        {
            IReadOnlyList<NarrativeDefinition> narratives = gameSession.Campaign.Narratives;
            HashSet<NarrativeDefinition> campaignNarratives =
                new HashSet<NarrativeDefinition>(narratives);
            List<NarrativeDefinition> staleNarratives = new List<NarrativeDefinition>();
            foreach (NarrativeDefinition narrative in rows.Keys)
            {
                if (!campaignNarratives.Contains(narrative))
                {
                    staleNarratives.Add(narrative);
                }
            }

            foreach (NarrativeDefinition staleNarrative in staleNarratives)
            {
                NarrativeItemView staleRow = rows[staleNarrative];
                rows.Remove(staleNarrative);
                acknowledgedDisplayStates.Remove(staleNarrative);
                if (staleRow != null)
                {
                    staleRow.gameObject.SetActive(false);
                    Destroy(staleRow.gameObject);
                }
            }

            for (int index = 0; index < narratives.Count; index++)
            {
                NarrativeDefinition narrative = narratives[index];
                if (narrative == null)
                {
                    continue;
                }

                if (!rows.TryGetValue(narrative, out NarrativeItemView row))
                {
                    row = Instantiate(narrativeItemPrefab, narrativeContent);
                    row.name = $"Narrative_{narrative.name}";
                    rows.Add(narrative, row);
                }

                row.transform.SetSiblingIndex(index);
                DisplayCurrentState(narrative, row);

                if (baselineInitialized && !acknowledgedDisplayStates.ContainsKey(narrative))
                {
                    acknowledgedDisplayStates.Add(narrative, ResolveDisplayIdentity(narrative));
                }
            }
        }

        private List<NarrativeDefinition> RefreshRowsAndFindChanges()
        {
            SynchronizeRows();
            List<NarrativeDefinition> changedNarratives = new List<NarrativeDefinition>();
            foreach (NarrativeDefinition narrative in gameSession.Campaign.Narratives)
            {
                if (narrative == null)
                {
                    continue;
                }

                int currentIdentity = ResolveDisplayIdentity(narrative);
                if (
                    acknowledgedDisplayStates.TryGetValue(narrative, out int acknowledgedIdentity) &&
                    currentIdentity != acknowledgedIdentity)
                {
                    changedNarratives.Add(narrative);
                }
            }

            return changedNarratives;
        }

        private void HighlightAndAcknowledge(IReadOnlyList<NarrativeDefinition> changedNarratives)
        {
            foreach (NarrativeDefinition narrative in changedNarratives)
            {
                if (narrative != null && rows.TryGetValue(narrative, out NarrativeItemView row))
                {
                    row.PlayChangedHighlight();
                }
            }

            SnapshotAcknowledgedStates();
            UpdateBadge(0);
        }

        private void SnapshotAcknowledgedStates()
        {
            acknowledgedDisplayStates.Clear();
            foreach (NarrativeDefinition narrative in gameSession.Campaign.Narratives)
            {
                if (narrative != null)
                {
                    acknowledgedDisplayStates.Add(narrative, ResolveDisplayIdentity(narrative));
                }
            }
        }

        private void DisplayCurrentState(NarrativeDefinition narrative, NarrativeItemView row)
        {
            NarrativeStateResolution resolution = Resolve(narrative);
            string displayedState =
                resolution.IsUnique &&
                resolution.State != null &&
                resolution.State.VisibleInNotebook
                    ? resolution.State.DisplayText
                    : neutralPlaceholder;
            row.Display(narrative.NotebookLabel, displayedState);
        }

        private int ResolveDisplayIdentity(NarrativeDefinition narrative)
        {
            return NarrativeStateResolver.GetNotebookDisplayStateIdentity(Resolve(narrative));
        }

        private NarrativeStateResolution Resolve(NarrativeDefinition narrative)
        {
            NarrativeRuntimeState runtimeState = gameSession.FindNarrativeState(narrative);
            return NarrativeStateResolver.Resolve(
                narrative,
                runtimeState == null ? narrative.InitialStrength : runtimeState.CurrentStrength);
        }

        private void UpdateBadge(int changedCategoryCount)
        {
            if (notificationBadge == null)
            {
                return;
            }

            notificationBadge.SetCount(changedCategoryCount);
            if (changedCategoryCount > 0)
            {
                notificationBadge.Show();
            }
            else
            {
                notificationBadge.Hide();
            }
        }
    }
}
