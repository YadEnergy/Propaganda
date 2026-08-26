using System.Collections.Generic;
using DG.Tweening;
using ProjectTruth.Core;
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
            Pencil,
            Redaction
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
        [SerializeField] private ScrollRect documentScroll;
        [SerializeField] private Button pencilButton;
        [SerializeField] private Button redactionButton;
        [SerializeField] private Image pencilSelectedVisual;
        [SerializeField] private Image redactionSelectedVisual;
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
        private EditingTool activeTool = EditingTool.Pencil;
        private Tween pencilTween;
        private Tween redactionTween;
        private Tween editFeedbackTween;

        private void Awake()
        {
            pencilButton?.onClick.AddListener(SelectPencil);
            redactionButton?.onClick.AddListener(SelectRedaction);
            printButton?.onClick.AddListener(PrintActiveDocument);
            backButton?.onClick.AddListener(ShowList);
        }

        private void OnEnable()
        {
            if (gameSession != null)
            {
                gameSession.CurrentDocumentsChanged += HandleCurrentDocumentsChanged;
                gameSession.DocumentStateChanged += HandleDocumentStateChanged;
            }
            if (documentsWindow != null)
                documentsWindow.Opened += HandleWindowOpened;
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
            }
            if (documentsWindow != null)
                documentsWindow.Opened -= HandleWindowOpened;
            KillTweens();
        }

        private void OnDestroy()
        {
            KillTweens();
            pencilButton?.onClick.RemoveListener(SelectPencil);
            redactionButton?.onClick.RemoveListener(SelectRedaction);
            printButton?.onClick.RemoveListener(PrintActiveDocument);
            backButton?.onClick.RemoveListener(ShowList);
        }

        public void ResetPresentationForNewDay()
        {
            activeDocument = null;
            activeTool = EditingTool.Pencil;
            ApplyToolPresentation(false);
            RebuildCards();
            ShowList();
        }

        private void HandleWindowOpened()
        {
            RebuildCards();
            ShowList();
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
                    ? "NO DOCUMENTS ASSIGNED."
                    : "DOCUMENT REVIEW IS NOT ACTIVE TODAY.";
            }
            RefreshNotification();
        }

        private void OpenDocument(DocumentRuntimeState state)
        {
            if (state == null || state.Printed || gameSession == null)
                return;
            activeDocument = state;
            gameSession.MarkDocumentOpened(state);
            activeTool = EditingTool.Pencil;
            ApplyToolPresentation(false);
            listRoot?.SetActive(false);
            editorRoot?.SetActive(true);
            RefreshEditor();
        }

        private void ShowList()
        {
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

        private void HandleSegmentClicked(int segmentIndex)
        {
            if (activeDocument == null || gameSession == null)
                return;
            DocumentSegmentEditState state = activeTool == EditingTool.Pencil
                ? DocumentSegmentEditState.Replaced
                : DocumentSegmentEditState.Redacted;
            if (!gameSession.TryEditDocument(activeDocument, segmentIndex, state))
                return;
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
            if (!gameSession.IsGameOver)
                ShowList();
        }

        private void SelectPencil()
        {
            activeTool = EditingTool.Pencil;
            ApplyToolPresentation(true);
        }

        private void SelectRedaction()
        {
            activeTool = EditingTool.Redaction;
            ApplyToolPresentation(true);
        }

        private void ApplyToolPresentation(bool animate)
        {
            pencilTween?.Kill();
            redactionTween?.Kill();
            Color pencilColor = activeTool == EditingTool.Pencil
                ? toolSelectedColor
                : toolUnselectedColor;
            Color redactionColor = activeTool == EditingTool.Redaction
                ? toolSelectedColor
                : toolUnselectedColor;
            if (animate && toolFadeDuration > 0f)
            {
                pencilTween = pencilSelectedVisual?.DOColor(pencilColor, toolFadeDuration)
                    .SetUpdate(true).OnComplete(() => pencilTween = null);
                redactionTween = redactionSelectedVisual?.DOColor(redactionColor, toolFadeDuration)
                    .SetUpdate(true).OnComplete(() => redactionTween = null);
            }
            else
            {
                if (pencilSelectedVisual != null) pencilSelectedVisual.color = pencilColor;
                if (redactionSelectedVisual != null) redactionSelectedVisual.color = redactionColor;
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
            editFeedbackTween?.Kill();
            pencilTween = null;
            redactionTween = null;
            editFeedbackTween = null;
        }

        private void OnValidate()
        {
            toolFadeDuration = Mathf.Max(0f, toolFadeDuration);
            editFeedbackDuration = Mathf.Max(0f, editFeedbackDuration);
        }
    }
}
