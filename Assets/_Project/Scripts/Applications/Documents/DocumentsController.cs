using System.Collections.Generic;
using DG.Tweening;
using ProjectTruth.Core;
using ProjectTruth.Localization;
using ProjectTruth.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectTruth.Applications.Documents
{
    [DisallowMultipleComponent]
    public sealed class DocumentsController : MonoBehaviour
    {
        private enum EditingTool
        {
            None,
            Pencil,
            Redaction,
            Revert
        }

        [Header("Runtime State")]
        [SerializeField] private GameSession gameSession;
        [SerializeField] private AppWindow documentsWindow;

        [Header("Document List")]
        [SerializeField] private GameObject listRoot;
        [SerializeField] private RectTransform cardsContent;
        [SerializeField] private DocumentSheetCardView cardPrefab;
        [SerializeField] private TMP_Text listEmptyText;

        [Header("Document Editor")]
        [SerializeField] private GameObject editorRoot;
        [SerializeField] private TMP_Text publicationText;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text metadataText;
        [SerializeField] private InteractiveDocumentTextView documentTextView;
        [SerializeField] private DocumentCursorRegion cursorRegion;
        [SerializeField] private CursorController cursorController;
        [SerializeField] private ScrollRect documentScroll;
        [SerializeField] private Button pencilButton;
        [SerializeField] private Button redactionButton;
        [SerializeField] private Button revertButton;
        [SerializeField] private Image pencilSelectedVisual;
        [SerializeField] private Image redactionSelectedVisual;
        [SerializeField] private Image revertSelectedVisual;
        [SerializeField] private Button printButton;
        [SerializeField] private Button backButton;

        [Header("Desktop Notification")]
        [SerializeField] private NotificationBadge desktopBadge;

        [Header("Presentation")]
        [SerializeField] private Color toolSelectedColor = new Color32(96, 133, 117, 255);
        [SerializeField] private Color toolUnselectedColor = new Color32(151, 158, 151, 255);
        [SerializeField, Min(0f)] private float toolFadeDuration = 0.12f;
        [SerializeField, Min(0f)] private float editFeedbackDuration = 0.12f;

        private readonly Dictionary<DocumentRuntimeState, DocumentSheetCardView> cards =
            new Dictionary<DocumentRuntimeState, DocumentSheetCardView>();
        private DocumentRuntimeState activeDocument;
        private EditingTool activeTool = EditingTool.None;
        private bool pointerInsideEditableArea;
        private Tween pencilTween;
        private Tween redactionTween;
        private Tween revertTween;
        private Tween editFeedbackTween;

        public RectTransform FirstAssignedDocumentTransform
        {
            get
            {
                if (gameSession == null)
                    return null;
                foreach (DocumentRuntimeState state in gameSession.CurrentDayDocuments)
                {
                    if (state != null && cards.TryGetValue(state, out DocumentSheetCardView card))
                        return card == null ? null : card.RectTransform;
                }
                return null;
            }
        }

        public RectTransform PencilButtonTransform => pencilButton == null
            ? null
            : pencilButton.transform as RectTransform;
        public RectTransform RedactionButtonTransform => redactionButton == null
            ? null
            : redactionButton.transform as RectTransform;
        public RectTransform RevertButtonTransform => revertButton == null
            ? null
            : revertButton.transform as RectTransform;
        public RectTransform BackButtonTransform => backButton == null
            ? null
            : backButton.transform as RectTransform;

        private void Awake()
        {
            ResolveCursorPipelineReferences();
            pencilButton?.onClick.AddListener(SelectPencil);
            redactionButton?.onClick.AddListener(SelectRedaction);
            revertButton?.onClick.AddListener(SelectRevert);
            printButton?.onClick.AddListener(PrintActiveDocument);
            backButton?.onClick.AddListener(ShowList);
            cursorRegion?.Bind(HandleCursorRegionChanged);
        }

        private void ResolveCursorPipelineReferences()
        {
            if (cursorRegion == null && documentScroll != null)
            {
                cursorRegion = documentScroll.viewport == null
                    ? documentScroll.GetComponentInChildren<DocumentCursorRegion>(true)
                    : documentScroll.viewport.GetComponent<DocumentCursorRegion>();
            }

            if (cursorController == null)
                cursorController = GetComponent<CursorController>();
        }

        private void OnEnable()
        {
            if (gameSession != null)
            {
                gameSession.CurrentDocumentsChanged += HandleCurrentDocumentsChanged;
                gameSession.DocumentStateChanged += HandleDocumentStateChanged;
                gameSession.GameOver += HandleGameOver;
                gameSession.CampaignCompleted += HandleCampaignCompleted;
            }
            if (documentsWindow != null)
            {
                documentsWindow.Opened += HandleWindowOpened;
                documentsWindow.Closed += HandleWindowClosed;
            }
            LocalizedContent.LocaleChanged += RefreshLocalizedPresentation;
        }

        private void Start()
        {
            ApplyToolPresentation(false);
            RebuildCards();
            ShowList();
        }

        private void OnDisable()
        {
            if (gameSession != null)
            {
                gameSession.CurrentDocumentsChanged -= HandleCurrentDocumentsChanged;
                gameSession.DocumentStateChanged -= HandleDocumentStateChanged;
                gameSession.GameOver -= HandleGameOver;
                gameSession.CampaignCompleted -= HandleCampaignCompleted;
            }
            if (documentsWindow != null)
            {
                documentsWindow.Opened -= HandleWindowOpened;
                documentsWindow.Closed -= HandleWindowClosed;
            }
            LocalizedContent.LocaleChanged -= RefreshLocalizedPresentation;
            ResetToolSelection(false);
            KillTweens();
        }

        private void OnDestroy()
        {
            KillTweens();
            pencilButton?.onClick.RemoveListener(SelectPencil);
            redactionButton?.onClick.RemoveListener(SelectRedaction);
            revertButton?.onClick.RemoveListener(SelectRevert);
            printButton?.onClick.RemoveListener(PrintActiveDocument);
            backButton?.onClick.RemoveListener(ShowList);
            cursorRegion?.Bind(null);
            cursorController?.RestoreDefault();
        }

        public void ResetPresentationForNewDay()
        {
            activeDocument = null;
            ResetToolSelection(false);
            RebuildCards();
            ShowList();
        }

        public bool OpenFirstAssignedDocumentForTutorial()
        {
            if (gameSession == null)
                return false;
            foreach (DocumentRuntimeState state in gameSession.CurrentDayDocuments)
            {
                if (state == null || state.Printed)
                    continue;
                OpenDocument(state);
                return activeDocument == state && editorRoot != null && editorRoot.activeSelf;
            }
            return false;
        }

        public void SelectPencilForTutorial()
        {
            SelectPencil();
        }

        public void SelectRedactionForTutorial()
        {
            SelectRedaction();
        }

        public void SelectRevertForTutorial()
        {
            SelectRevert();
        }

        public void ShowListForTutorial()
        {
            ShowList();
        }

        public void ResetTutorialPresentation()
        {
            ShowList();
        }

        private void HandleWindowOpened()
        {
            RebuildCards();
            ShowList();
        }

        private void HandleWindowClosed()
        {
            ResetToolSelection(false);
        }

        private void HandleGameOver(GameFailureReason reason)
        {
            ResetToolSelection(false);
        }

        private void HandleCampaignCompleted()
        {
            ResetToolSelection(false);
        }

        private void HandleCurrentDocumentsChanged()
        {
            ResetPresentationForNewDay();
        }

        private void HandleDocumentStateChanged(DocumentRuntimeState state)
        {
            if (state == null)
                return;
            if (
                !(state == activeDocument && state.Printed) &&
                cards.TryGetValue(state, out DocumentSheetCardView card))
                card.Refresh(true);
            if (state == activeDocument && !state.Printed)
                RefreshEditor();
            RefreshNotification();
        }

        private void RebuildCards()
        {
            if (cardsContent == null || cardPrefab == null)
                return;
            foreach (DocumentSheetCardView card in cards.Values)
                if (card != null) Destroy(card.gameObject);
            cards.Clear();

            IReadOnlyList<DocumentRuntimeState> documents = gameSession == null
                ? new List<DocumentRuntimeState>()
                : gameSession.CurrentDayDocuments;
            foreach (DocumentRuntimeState state in documents)
            {
                if (state?.Definition == null)
                    continue;
                DocumentSheetCardView card = Instantiate(cardPrefab, cardsContent);
                card.name = $"Document_{state.Definition.name}";
                card.Bind(state, OpenDocument);
                cards.Add(state, card);
            }

            if (listEmptyText != null)
            {
                listEmptyText.gameObject.SetActive(cards.Count == 0);
                listEmptyText.text = gameSession != null && gameSession.DocumentsWorkUnlocked
                    ? LocalizedContent.Get(
                        "UI", "ui.documents.no_assigned", "NO DOCUMENTS ASSIGNED.")
                    : LocalizedContent.Get(
                        "UI", "ui.notebook.documents_inactive",
                        "DOCUMENT REVIEW IS NOT ACTIVE TODAY.");
            }
            RefreshNotification();
        }

        private void OpenDocument(DocumentRuntimeState state)
        {
            if (state == null || state.Printed || gameSession == null)
                return;
            activeDocument = state;
            gameSession.MarkDocumentOpened(state);
            ResetToolSelection(false);
            listRoot?.SetActive(false);
            editorRoot?.SetActive(true);
            RefreshEditor();
        }

        private void ShowList()
        {
            ResetToolSelection(false);
            activeDocument = null;
            editorRoot?.SetActive(false);
            listRoot?.SetActive(true);
            foreach (DocumentSheetCardView card in cards.Values)
                card?.Refresh(true);
            RefreshNotification();
        }

        private void RefreshEditor()
        {
            if (activeDocument?.Definition == null)
                return;
            publicationText.text = activeDocument.Definition.PublicationName;
            titleText.text = activeDocument.Definition.Title;
            bool hasMetadata = !string.IsNullOrWhiteSpace(activeDocument.Definition.Metadata);
            metadataText.gameObject.SetActive(hasMetadata);
            metadataText.text = hasMetadata ? activeDocument.Definition.Metadata : string.Empty;
            documentTextView.Display(activeDocument, HandleSegmentClicked);
            printButton.interactable = !activeDocument.Printed;
            Canvas.ForceUpdateCanvases();
        }

        private void RefreshLocalizedPresentation()
        {
            foreach (DocumentSheetCardView card in cards.Values)
                card?.Refresh(false);
            if (activeDocument != null)
                RefreshEditor();
            if (listEmptyText != null && listEmptyText.gameObject.activeSelf)
            {
                listEmptyText.text = gameSession != null && gameSession.DocumentsWorkUnlocked
                    ? LocalizedContent.Get(
                        "UI", "ui.documents.no_assigned", "NO DOCUMENTS ASSIGNED.")
                    : LocalizedContent.Get(
                        "UI", "ui.notebook.documents_inactive",
                        "DOCUMENT REVIEW IS NOT ACTIVE TODAY.");
            }
        }

        private void HandleSegmentClicked(int segmentIndex)
        {
            if (activeDocument == null || gameSession == null)
                return;
            bool changed;
            switch (activeTool)
            {
                case EditingTool.Pencil:
                    changed = gameSession.TryEditDocument(
                        activeDocument,
                        segmentIndex,
                        DocumentSegmentEditState.Replaced);
                    break;
                case EditingTool.Redaction:
                    changed = gameSession.TryEditDocument(
                        activeDocument,
                        segmentIndex,
                        DocumentSegmentEditState.Redacted);
                    break;
                case EditingTool.Revert:
                    changed = gameSession.TryRevertDocument(activeDocument, segmentIndex);
                    break;
                default:
                    return;
            }
            if (!changed)
                return;
            switch (activeTool)
            {
                case EditingTool.Pencil:
                    GameAudioManager.Instance?.PlayPencilUse();
                    break;
                case EditingTool.Redaction:
                    GameAudioManager.Instance?.PlayRedactionUse();
                    break;
                case EditingTool.Revert:
                    GameAudioManager.Instance?.PlayRevertUse();
                    break;
            }
            RefreshEditor();
            PlayEditFeedback();
        }

        private void PrintActiveDocument()
        {
            if (activeDocument == null || gameSession == null || activeDocument.Printed)
                return;
            if (!gameSession.TryPrintDocument(activeDocument, out _, out string failureMessage))
            {
                Debug.LogWarning($"Document print failed: {failureMessage}", this);
                return;
            }
            GameAudioManager.Instance?.PlayDocumentPrint();
            if (!gameSession.IsGameOver)
                ShowList();
        }

        private void SelectPencil()
        {
            activeTool = EditingTool.Pencil;
            ApplyToolPresentation(true);
            RefreshCursor();
        }

        private void SelectRedaction()
        {
            activeTool = EditingTool.Redaction;
            ApplyToolPresentation(true);
            RefreshCursor();
        }

        private void SelectRevert()
        {
            activeTool = EditingTool.Revert;
            ApplyToolPresentation(true);
            RefreshCursor();
        }

        private void ApplyToolPresentation(bool animate)
        {
            pencilTween?.Kill();
            redactionTween?.Kill();
            revertTween?.Kill();
            Color pencilColor = activeTool == EditingTool.Pencil
                ? toolSelectedColor
                : toolUnselectedColor;
            Color redactionColor = activeTool == EditingTool.Redaction
                ? toolSelectedColor
                : toolUnselectedColor;
            Color revertColor = activeTool == EditingTool.Revert
                ? toolSelectedColor
                : toolUnselectedColor;
            if (animate && toolFadeDuration > 0f)
            {
                pencilTween = pencilSelectedVisual?.DOColor(pencilColor, toolFadeDuration)
                    .SetUpdate(true).OnComplete(() => pencilTween = null);
                redactionTween = redactionSelectedVisual?.DOColor(redactionColor, toolFadeDuration)
                    .SetUpdate(true).OnComplete(() => redactionTween = null);
                revertTween = revertSelectedVisual?.DOColor(revertColor, toolFadeDuration)
                    .SetUpdate(true).OnComplete(() => revertTween = null);
            }
            else
            {
                if (pencilSelectedVisual != null) pencilSelectedVisual.color = pencilColor;
                if (redactionSelectedVisual != null) redactionSelectedVisual.color = redactionColor;
                if (revertSelectedVisual != null) revertSelectedVisual.color = revertColor;
            }
        }

        private void HandleCursorRegionChanged(bool inside)
        {
            pointerInsideEditableArea = inside && editorRoot != null && editorRoot.activeInHierarchy;
            RefreshCursor();
        }

        private void ResetToolSelection(bool animate)
        {
            activeTool = EditingTool.None;
            pointerInsideEditableArea = false;
            ApplyToolPresentation(animate);
            cursorController?.RestoreDefault();
        }

        private void RefreshCursor()
        {
            if (cursorController == null)
                return;
            if (!pointerInsideEditableArea || activeTool == EditingTool.None)
            {
                cursorController.RestoreDefault();
                return;
            }

            switch (activeTool)
            {
                case EditingTool.Pencil:
                    cursorController.Apply(ContextCursorType.Pencil);
                    break;
                case EditingTool.Redaction:
                    cursorController.Apply(ContextCursorType.Redaction);
                    break;
                case EditingTool.Revert:
                    cursorController.Apply(ContextCursorType.Revert);
                    break;
                default:
                    cursorController.RestoreDefault();
                    break;
            }
        }

        private void PlayEditFeedback()
        {
            RectTransform rect = documentTextView?.DocumentText?.rectTransform;
            if (rect == null || editFeedbackDuration <= 0f)
                return;
            editFeedbackTween?.Kill();
            rect.localScale = Vector3.one;
            editFeedbackTween = rect
                .DOPunchScale(Vector3.one * 0.008f, editFeedbackDuration, 1, 0.2f)
                .SetUpdate(true)
                .OnComplete(() => editFeedbackTween = null);
        }

        private void RefreshNotification()
        {
            if (desktopBadge == null)
                return;
            int remaining = 0;
            if (gameSession != null)
            {
                foreach (DocumentRuntimeState document in gameSession.CurrentDayDocuments)
                    if (document != null && !document.Printed) remaining++;
            }
            desktopBadge.SetCount(remaining);
            if (remaining > 0) desktopBadge.Show(); else desktopBadge.Hide();
        }

        private void KillTweens()
        {
            pencilTween?.Kill();
            redactionTween?.Kill();
            revertTween?.Kill();
            editFeedbackTween?.Kill();
            pencilTween = null;
            redactionTween = null;
            revertTween = null;
            editFeedbackTween = null;
        }

        private void OnValidate()
        {
            toolFadeDuration = Mathf.Max(0f, toolFadeDuration);
            editFeedbackDuration = Mathf.Max(0f, editFeedbackDuration);
        }
    }
}
