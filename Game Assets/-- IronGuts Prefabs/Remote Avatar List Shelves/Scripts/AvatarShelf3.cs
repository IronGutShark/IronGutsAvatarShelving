using UdonSharp;
using UnityEngine;
using VRC.SDK3.Components;
using VRC.SDKBase;
using VRC.Udon;
using VRC.SDK3.StringLoading;
using VRC.Udon.Common.Interfaces;
using TMPro;
using UnityEngine.UI;


[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class AvatarShelf3 : UdonSharpBehaviour
{
    [Space(-8)]
    [Header("Remote Avatar List | Prefab by Kitto Dev and IronGut")]
    [Space(-8)]
    [Header("Updated 12/01/2026 | Version 3.00")]

    [Space(8)]
    [Header("Main Config\n-------------------")]
    [Tooltip("An array of Raw Pastebin URLs to download and combine into one list.")]
    [SerializeField] private VRCUrl[] avatarListUrls;
    [SerializeField] private VRCUrl avatarListUrlBackup;

    [Tooltip("Assign the GameObject containing all the avatar pedestal objects to automatically grab all VRC_AvatarPedestal components from.")]
    [SerializeField] private GameObject pedestalParent;
    [Tooltip("Assign TextMeshPro element to display the loading status of lists and page number (if more than 1 page).")]
    [SerializeField] private TextMeshPro currentStatusText;
    [Tooltip("If true, the pedestals will be aligned to the center of the grid if there is only a single page of avatars in the list.")]
    [SerializeField] private bool centerPedestalsIfOnePage = false;
    private VRC_AvatarPedestal[] pedestals;
    private TextMeshPro[] pedestalLabels;

    [Tooltip("If true, each pedestal fetches a random unique avatar instead of pulling lines sequentially.")]
    [SerializeField] private bool shuffleEachPedestal = false;


    [Space(20)]
    [Header("Grid Layout Settings\n-------------------------")]
    [Tooltip("Number of rows in the grid.")]
    [SerializeField] private int numberOfRows = 3;
    [Tooltip("Number of columns in the grid.")]
    [SerializeField] private int numberOfColumns = 7;
    [Tooltip("Distance between columns on the Secondary (Horizontal) axis.")]
    [SerializeField] private float spaceBetweenColumns = 0.7f;
    [Tooltip("Distance between objects on the Primary (Vertical) axis.")]
    [SerializeField] private float spaceBetweenRows = 1.0f;
    [Tooltip("If true, leaves the first grid slot empty and shifts all pedestals forward by 1 slot.  This leaves room for the control panel within the grid.")]
    [SerializeField] private bool offsetGridByOneSlot = false;
    [Tooltip("If true, lines will grow the opposite direction from normal")]
    [SerializeField] private bool reverseLayoutDirection = false;
    [Tooltip("An incremental offset added per column to diagonalize the grid (applied along the vertical axis).")]
    [SerializeField] private float rowPaddingOffset = 0f;


    [Space(20)]
    [Header("Decoration\n-------------------------")]
    [Tooltip("Optional background object that dynamically scales and centers behind the finished grid.  This object will also be where the shelves are held.")]
    [SerializeField] private GameObject decorationsContainer;
    [Tooltip("Enable the background wall behind the avatar grid")]
    [SerializeField] private bool decorationBackgroundEnabled = true;
    [Tooltip("Enable the shelves between rows.")]
    [SerializeField] private bool decorationShelvesEnabled = true;
    [Tooltip("Assign TextMeshPro components here to display the first line of your remote list if it's not an avatar ID.")]
    [SerializeField] private TextMeshPro[] listNameLabels;
    [Tooltip("Separator string used when a single page displays avatars from multiple titled lists.")]
    [SerializeField] private string multiListTitleSeparator = " / ";


    [Space(20)]
    [Header("Page Navigation Controls\n-------------------------")]
    [Tooltip("Next page of avatars buttons, their order in the list does not matter.")]
    [SerializeField] private GameObject[] nextPageButtons;
    [Tooltip("Previous page of avatars buttons, their order in the list does not matter.")]
    [SerializeField] private GameObject[] previousPageButtons;
    [Tooltip("Random page of avatars buttons, their order in the list does not matter.")]
    [SerializeField] private GameObject[] randomPageButtons;

    [Space(10)]
    [Header("Automatic Page Navigation Controls\n----------------------------")]
    [Tooltip("AutoScrolling Enabled/Disabled upon start.")]
    [SerializeField] private bool autoScrollEnabled = false;
    [Tooltip("Auto Randomized Page Enabled/Disabled upon start.")]
    [SerializeField] private bool autoRandomEnabled = false;
    [Tooltip("How many seconds between automatically going to the next page when enabled.")]
    [SerializeField] private int autoScrollTime = 10;
    [Tooltip("AutoScroll Toggle Buttons go here, their order in the list does not matter.")]
    [SerializeField] private Toggle[] autoScrollButtons;
    [Tooltip("Randomized AutoScroll Toggle Buttons go here, their order in the list does not matter.")]
    [SerializeField] private Toggle[] autoRandomButtons;


    [Space(20)]
    [Header("Eye Height Tracking\n--------------------")]
    [Tooltip("Enable or Disable Eye Height Matching.  When enabled the avatars pedestals will match the players eye level in game.")]
    [SerializeField] private bool eyeHeightMatchingEnabled = true;
    [Tooltip("Offset in meters. Positive numbers move it up, negative move it down.")]
    [SerializeField] public float heightOffset = 0f;
    [Tooltip("The lowest absolute world Y coordinate this object is allowed to reach.")]
    [SerializeField] public float minHeight = 0f;


    [Space(20)]
    [Header("Optional Special Formatting\n----------------------------")]
    [Tooltip("This formats a creator's name in a special color, useful for highlighting your own creations.")]
    [SerializeField] private string creatorName = "IronGut";
    [Tooltip("Hex color code for creator name label (e.g. #C40DF8)")]
    [SerializeField] private string creatorHexColor = "#FF9900";
    [Tooltip("If true, all labels will be hidden regardless of creator")]
    [SerializeField] private bool hideLabels = false;

    [Space(20)]
    [Tooltip("Object to turn on when on last page of list.  Leave empty if you don't want anything.")]
    [SerializeField] private GameObject activateUponLastPage;



    private VRCPlayerApi localPlayer;
    private string[] avatarLines;
    private string[] avatarListTitles;
    private string fallbackListTitle = "";
    private int currentPage = 0;
    private int avatarsPerPage;
    private int maxPages;
    private bool autoScrollInProgress;
    private float currentGridVerticalCenterOffset = 0f;

    // Trackers for sequential multi-string loading
    private int currentUrlIndex = 0;
    private string[] loadedRawStrings;





    void Start()
    {
        localPlayer = Networking.LocalPlayer;
        SetTogglesIsOnWithoutNotify(autoScrollButtons, autoScrollEnabled);
        SetTogglesIsOnWithoutNotify(autoRandomButtons, autoRandomEnabled);

        CaptureFallbackListTitle();

        if (pedestalParent != null)
        {
            pedestals = pedestalParent.GetComponentsInChildren<VRC_AvatarPedestal>(true);

            pedestalLabels = new TextMeshPro[pedestals.Length];
            for (int i = 0; i < pedestals.Length; i++)
            {
                if (pedestals[i] != null)
                {
                    pedestalLabels[i] = pedestals[i].GetComponentInChildren<TextMeshPro>(true);
                }
            }
        }

        LoadList();
    }

    private void CaptureFallbackListTitle()
    {
        fallbackListTitle = "";
        if (listNameLabels == null) return;

        bool foundActive = false;
        string candidateTitle = "";

        for (int i = 0; i < listNameLabels.Length; i++)
        {
            if (listNameLabels[i] != null && listNameLabels[i].gameObject.activeInHierarchy)
            {
                string currentText = listNameLabels[i].text != null ? listNameLabels[i].text : "";
                if (!foundActive)
                {
                    foundActive = true;
                    candidateTitle = currentText;
                }
                else if (candidateTitle != currentText)
                {
                    // Conflict between active label texts; fallback to blank
                    fallbackListTitle = "";
                    return;
                }
            }
        }

        if (foundActive)
        {
            fallbackListTitle = candidateTitle;
        }
    }





// ##################################################
//     LIST HANDLING FUNCTIONS
// ##################################################

    private void LoadList()
    {
        if (numberOfRows <= 0) numberOfRows = 1;
        if (numberOfColumns <= 0) numberOfColumns = 1;

        int slotOffset = offsetGridByOneSlot ? 1 : 0;
        int calculatedCapacity = Mathf.Max(1, (numberOfRows * numberOfColumns) - slotOffset);

        avatarsPerPage = pedestals != null ? Mathf.Min(pedestals.Length, calculatedCapacity) : 0;

        ArrangeGrid();

        // Disable any pedestals beyond the computed page capacity
        if (pedestals != null)
        {
            for (int i = avatarsPerPage; i < pedestals.Length; i++)
            {
                if (pedestals[i] != null)
                {
                    pedestals[i].gameObject.SetActive(false);
                }
                if (pedestalLabels != null && i < pedestalLabels.Length && pedestalLabels[i] != null)
                {
                    pedestalLabels[i].text = "";
                }
            }
        }

        currentUrlIndex = 0;
        loadedRawStrings = avatarListUrls != null ? new string[avatarListUrls.Length] : new string[0];
        RequestNextUrl();
    }

    private void RequestNextUrl()
    {
        if (avatarListUrls != null && currentUrlIndex < avatarListUrls.Length)
        {
            if (avatarListUrls[currentUrlIndex] != null && !string.IsNullOrEmpty(avatarListUrls[currentUrlIndex].Get()))
            {
                VRCStringDownloader.LoadUrl(avatarListUrls[currentUrlIndex], (IUdonEventReceiver)this);
            }
            else
            {
                currentUrlIndex++;
                RequestNextUrl();
            }
            SetSoloTextToString(currentStatusText, $"Loading List {currentUrlIndex + 1}/{avatarListUrls.Length}");
        }
        else
        {
            ProcessCombinedList();
        }
    }

    public override void OnStringLoadSuccess(IVRCStringDownload result)
    {
        if (loadedRawStrings != null && currentUrlIndex < loadedRawStrings.Length)
        {
            loadedRawStrings[currentUrlIndex] = result.Result;
        }
        currentUrlIndex++;
        RequestNextUrl();
    }

    private void ProcessCombinedList()
    {
        int totalEstimatedLines = 0;
        if (loadedRawStrings != null)
        {
            for (int u = 0; u < loadedRawStrings.Length; u++)
            {
                if (!string.IsNullOrEmpty(loadedRawStrings[u]))
                {
                    string[] lines = loadedRawStrings[u].Split(new[] { '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries);
                    totalEstimatedLines += lines.Length;
                }
            }
        }

        if (totalEstimatedLines > 0)
        {
            // --- DUPLICATE FILTERING & PER-LIST TITLE MAPPING ---
            string[] uniqueLinesTemp = new string[totalEstimatedLines];
            string[] uniqueTitlesTemp = new string[totalEstimatedLines];
            string[] seenIds = new string[totalEstimatedLines];
            int uniqueCount = 0;

            for (int u = 0; u < loadedRawStrings.Length; u++)
            {
                if (string.IsNullOrEmpty(loadedRawStrings[u])) continue;

                string[] allLines = loadedRawStrings[u].Split(new[] { '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (allLines.Length == 0) continue;

                string firstLine = allLines[0].Trim();
                int startLineIndex = 0;
                string listTitle = "";

                // Check if the first line of this list starts with "avtr" (case-insensitive bypass check)
                if (!firstLine.ToLower().StartsWith("avtr"))
                {
                    listTitle = firstLine;
                    startLineIndex = 1;
                }

                for (int i = startLineIndex; i < allLines.Length; i++)
                {
                    string line = allLines[i];
                    string[] parts = line.Split(',');

                    if (parts.Length >= 1)
                    {
                        string id = parts[0].Trim();
                        bool isDuplicate = false;

                        // Walk through already recorded IDs to search for duplicates
                        for (int j = 0; j < uniqueCount; j++)
                        {
                            if (seenIds[j] == id)
                            {
                                isDuplicate = true;
                                break;
                            }
                        }

                        if (!isDuplicate)
                        {
                            seenIds[uniqueCount] = id;
                            uniqueLinesTemp[uniqueCount] = line;
                            uniqueTitlesTemp[uniqueCount] = listTitle;
                            uniqueCount++;
                        }
                    }
                }
            }

            // Resize down to the absolute total count of clean unique elements
            avatarLines = new string[uniqueCount];
            avatarListTitles = new string[uniqueCount];
            System.Array.Copy(uniqueLinesTemp, 0, avatarLines, 0, uniqueCount);
            System.Array.Copy(uniqueTitlesTemp, 0, avatarListTitles, 0, uniqueCount);
            // ----------------------------------------------------
        }
        else
        {
            avatarLines = new string[0];
            avatarListTitles = new string[0];
            SetTextsToString(listNameLabels, fallbackListTitle);
        }

        maxPages = avatarsPerPage > 0 ? Mathf.CeilToInt((float)avatarLines.Length / avatarsPerPage) : 0;
        currentPage = 0; 
        UpdatePage();
    }

    public override void OnStringLoadError(IVRCStringDownload result)
    {
        Debug.LogError("[AvatarShelf] Error loading avatar list element at index " + currentUrlIndex + ": " + result.Error);
        SetSoloTextToString(currentStatusText, "Loading Error on one or more lists");
        
        if (avatarListUrlBackup != null && !string.IsNullOrEmpty(avatarListUrlBackup.Get()))
        {
            VRCStringDownloader.LoadUrl(avatarListUrlBackup, (IUdonEventReceiver)this);
            avatarListUrlBackup = null; 
        }
        else
        {
            currentUrlIndex++;
            RequestNextUrl();
        }

    }






// ##################################################
//     NEXT/PREVIOUS PAGE CONTROL FUNCTIONS
// ##################################################

    public void NextPage()
    {        
        // If shuffling is enabled, next page re-rolls layout while tracking page shifts for UI representation
        if (shuffleEachPedestal)
        {
            currentPage = 0;
            UpdatePage();
            return;
        }
        else
        {
            if (currentPage < maxPages - 1)
            {
                currentPage++;
            }
            else
            {
                currentPage = 0;
            }
            UpdatePage();
        }
    }

    public void PreviousPage()
    {
        // If shuffling is enabled, previous page re-rolls layout while tracking page shifts for UI representation
        if (shuffleEachPedestal)
        {
            currentPage--;
            if (currentPage < 0)
            {
                currentPage = maxPages - 1;
                if (currentPage < 0) currentPage = 0;
            }
            UpdatePage();
            return;
        }
        else
        {
            if (currentPage > 0)
            {
                currentPage--;
            }
            else
            {
                currentPage = 0;
            }
            UpdatePage();
        }
    }


// ##################################################
//     PAGE RANDOMIZATION CONTROL FUNCTIONS
// ##################################################

    public void RandomPage()   // Runs when Random Page Button is Clicked
    {
        int randomAvatarInteger;

        randomAvatarInteger = Random.Range(0, maxPages);
        currentPage = randomAvatarInteger;
        UpdatePage();
    }

    public void ToggleAutoRandom()
    {
        if (autoRandomEnabled)
        {
            autoRandomEnabled = false;
        }
        else
        {
            autoRandomEnabled = true;
            if (!autoScrollInProgress)
            {
                SendCustomEventDelayedSeconds(nameof(NextPageAuto), autoScrollTime);
                autoScrollInProgress = true;
            }
        }
    }



// ##################################################
//     AUTOSCROLLING PAGE FUNCTIONS
// ##################################################

    public void NextPageAuto()
    {
        autoScrollInProgress = false;

        if (autoScrollEnabled)
        {
            if (autoRandomEnabled)
            {
                RandomPage();
            }
            else
            {
                NextPage();
            }
        }
    }

    public void AutoScrollOff()
    {
        if (autoScrollEnabled)
        {
            SetTogglesIsOnWithoutNotify(autoScrollButtons, false);
            SetTogglesIsOnWithoutNotify(autoRandomButtons, false);
            autoScrollEnabled = false;
            autoRandomEnabled = false;
        }
    }

    public void ToggleAutoScroll()
    {
        if (autoScrollEnabled)
        {
            autoScrollEnabled = false;
        }
        else
        {
            autoScrollEnabled = true;
            if (!autoScrollInProgress)
            {
                SendCustomEventDelayedSeconds(nameof(NextPageAuto), autoScrollTime);
                autoScrollInProgress = true;
            }
        }
    }



// ##################################################
//     TOGGLER/HELPER FUNCTIONS WITH NULL CHECKS
// ##################################################

    private void SetObjectsActive(GameObject[] objectstotoggle, bool state)
    {
        if (objectstotoggle == null) return;
        for (int i = 0; i < objectstotoggle.Length; i++)
        {
            if (objectstotoggle[i] != null)
            {
                objectstotoggle[i].gameObject.SetActive(state);
            }
        }
    }

    private void SetSoloObjectActive(GameObject objecttotoggle, bool state)
    {
        if (objecttotoggle == null) return;
        if (objecttotoggle != null)
        {
            objecttotoggle.gameObject.SetActive(state);
        }
    }

    private void SetTogglesIsOnWithoutNotify(Toggle[] syncButtonstotoggle, bool state)
    {
        if (syncButtonstotoggle == null) return;
        for (int i = 0; i < syncButtonstotoggle.Length; i++)
        {
            if (syncButtonstotoggle[i] != null)
            {
                syncButtonstotoggle[i].SetIsOnWithoutNotify(state);
            }
        }
    }

    private void SetToggleButtonsActive(Toggle[] togglebuttons, bool state)
    {
        if (togglebuttons == null) return;
        for (int i = 0; i < togglebuttons.Length; i++)
        {
            if (togglebuttons[i] != null)
            {
                togglebuttons[i].gameObject.SetActive(state);
            }
        }
    }

    private void SetTextsToString(TextMeshPro[] texttochange, string newText)
    {
        if (texttochange == null || newText == null) return;
        for (int i = 0; i < texttochange.Length; i++)
        {
            if (texttochange[i] != null && newText != null)
            {
                texttochange[i].text = newText;
            }
        }
    }

    private void SetSoloTextToString(TextMeshPro texttochange, string newText)
    {
        if (texttochange == null || newText == null) return;
        if (texttochange != null && newText != null)
        {
            texttochange.text = newText;
        }
    }





// ##################################################
//     PAGE UPDATE FUNCTION
// ##################################################

    private void UpdatePage()
    {
        int startIndex = currentPage * avatarsPerPage;

        // Collect distinct non-empty list titles displayed on the current page
        string[] pageTitles = new string[avatarsPerPage];
        int pageTitleCount = 0;

        // Tracks used item line indices for duplicate checks when shuffling
        int[] chosenIndices = new int[avatarsPerPage];
        for (int c = 0; c < chosenIndices.Length; c++) chosenIndices[c] = -1;

        for (int i = 0; i < avatarsPerPage; i++)
        {
            VRC_AvatarPedestal pedestal = pedestals[i];
            TextMeshPro label = (pedestalLabels != null && i < pedestalLabels.Length) ? pedestalLabels[i] : null;

            int targetLineIndex = -1;

            if (avatarLines != null && avatarLines.Length > 0)
            {
                if (shuffleEachPedestal)
                {
                    // If your list has fewer unique items than pedestals, allow fallback duplicates 
                    bool allowDuplicateIndex = (avatarLines.Length <= avatarsPerPage);
                    int attempts = 0;

                    while (attempts < 50)
                    {
                        int testIndex = Random.Range(0, avatarLines.Length);
                        bool isDuplicate = false;

                        if (!allowDuplicateIndex)
                        {
                            for (int k = 0; k < i; k++)
                            {
                                if (chosenIndices[k] == testIndex)
                                {
                                    isDuplicate = true;
                                    break;
                                }
                            }
                        }

                        if (!isDuplicate)
                        {
                            targetLineIndex = testIndex;
                            break;
                        }
                        attempts++;
                    }

                    // Strict backup logic if loop boundaries max out
                    if (targetLineIndex == -1) targetLineIndex = Random.Range(0, avatarLines.Length);
                    chosenIndices[i] = targetLineIndex;
                }
                else
                {
                    // Sequential processing logic
                    int sequentialIndex = startIndex + i;
                    if (sequentialIndex < avatarLines.Length)
                    {
                        targetLineIndex = sequentialIndex;
                    }
                }
            }

            if (targetLineIndex != -1)
            {
                // Track unique non-empty titles for this page
                if (avatarListTitles != null && targetLineIndex < avatarListTitles.Length)
                {
                    string itemTitle = avatarListTitles[targetLineIndex];
                    if (!string.IsNullOrEmpty(itemTitle))
                    {
                        bool alreadyAdded = false;
                        for (int t = 0; t < pageTitleCount; t++)
                        {
                            if (pageTitles[t] == itemTitle)
                            {
                                alreadyAdded = true;
                                break;
                            }
                        }
                        if (!alreadyAdded)
                        {
                            pageTitles[pageTitleCount] = itemTitle;
                            pageTitleCount++;
                        }
                    }
                }

                string[] parts = avatarLines[targetLineIndex].Split(',');
                if (parts.Length >= 3)
                {
                    string id = parts[0].Trim();
                    string name = parts[1].Trim();
                    string creator = parts[2].Trim();

                    pedestal.blueprintId = id;
                    pedestal.gameObject.SetActive(true);

                    if (label != null)
                    {
                        if (hideLabels)
                        {
                            label.text = "";
                        }
                        else if (creator == creatorName)
                        {
                            label.text = $"<color={creatorHexColor}>{name} by {creator}</color>";
                        }
                        else
                        {
                            label.text = $"{name} by {creator}";
                        }
                    }
                }
                else
                {
                    pedestal.gameObject.SetActive(false);
                    if (label != null) label.text = "";
                }
            }
            else
            {
                pedestal.gameObject.SetActive(false);
                if (label != null) label.text = "";
            }
        }

        // Combine all distinct titles on this page, or fall back to captured active label text
        if (pageTitleCount > 0)
        {
            string combinedTitle = pageTitles[0];
            for (int t = 1; t < pageTitleCount; t++)
            {
                combinedTitle += multiListTitleSeparator + pageTitles[t];
            }
            SetTextsToString(listNameLabels, combinedTitle);
        }
        else
        {
            SetTextsToString(listNameLabels, fallbackListTitle);
        }
        
        // ==========================================================
        //     CONTROL PANEL ELEMENTS ON/OFF LOGIC
        // ==========================================================

        if (maxPages < 2)
        {
            if (!shuffleEachPedestal)
            {
                SetObjectsActive(nextPageButtons, false);
                SetObjectsActive(previousPageButtons, false);
                SetSoloTextToString(currentStatusText, "");
            }
            else
            {
                // When shuffling is active, navigation buttons always remain usable to re-roll
                SetObjectsActive(nextPageButtons, true);
                SetObjectsActive(previousPageButtons, false);
                SetSoloTextToString(currentStatusText, "Randomized");
            }

            SetToggleButtonsActive(autoScrollButtons, false);
            SetObjectsActive(randomPageButtons, false);
            SetSoloObjectActive(activateUponLastPage, true);

        }
        else
        {
            if (shuffleEachPedestal)
            {
                // In shuffle mode, buttons don't lock at first/last page boundaries
                SetObjectsActive(nextPageButtons, true);
                SetObjectsActive(previousPageButtons, false);
                SetSoloObjectActive(activateUponLastPage, false);
                SetSoloTextToString(currentStatusText, "Randomized");
            }
            else
            {
                if (currentPage < 1)
                {
                    SetObjectsActive(nextPageButtons, true);
                    SetObjectsActive(previousPageButtons, false);
                    SetSoloObjectActive(activateUponLastPage, false);
                }
                else if (currentPage > maxPages - 2)
                {
                    SetObjectsActive(nextPageButtons, false);
                    SetObjectsActive(previousPageButtons, true);
                    SetSoloObjectActive(activateUponLastPage, true);
                }
                else
                {
                    SetObjectsActive(nextPageButtons, true);
                    SetObjectsActive(previousPageButtons, true);
                    SetSoloObjectActive(activateUponLastPage, false);
                }

                SetToggleButtonsActive(autoScrollButtons, true);
                SetObjectsActive(randomPageButtons, true);
                SetSoloTextToString(currentStatusText, $"Page: {currentPage + 1}/{maxPages}");

            }
        }

        ArrangeGrid();


        // ==========================================================
        //     AUTOSCROLLING PAGE LOOPER
        // ==========================================================

        if (autoScrollEnabled)
        {
            if (!autoScrollInProgress)
            {
                SendCustomEventDelayedSeconds(nameof(NextPageAuto), autoScrollTime);
                autoScrollInProgress = true;
            }
        }

    }






// ##################################################
//     FINAL GRID ARRNAGEMENT FUNCTION
// ##################################################

    public void ArrangeGrid()
    {
        if (pedestalParent == null) return;
        int rawChildCount = pedestalParent.transform.childCount;
        if (rawChildCount == 0) return;

        if (numberOfRows <= 0) numberOfRows = 1;
        if (numberOfColumns <= 0) numberOfColumns = 1;

        int slotOffset = offsetGridByOneSlot ? 1 : 0;
        int maxGridSlots = numberOfRows * numberOfColumns;
        int pageCapacity = Mathf.Max(1, maxGridSlots - slotOffset);
        int pageLimit = avatarsPerPage > 0 ? Mathf.Min(rawChildCount, avatarsPerPage) : Mathf.Min(rawChildCount, pageCapacity);

        // Step 1: Collect page children into a clean array and count visible pedestals
        Transform[] pageObjects = new Transform[pageLimit];
        int visibleCount = 0;

        for (int i = 0; i < pageLimit; i++)
        {
            Transform child = pedestalParent.transform.GetChild(i);
            pageObjects[i] = child;
            if (child.gameObject.activeSelf)
            {
                visibleCount++;
            }
        }

        // Calculate world-space vertical midpoint offset from the bottom-left origin of the full grid
        Vector3 rootScale = transform.lossyScale;
        float totalGridHeight = numberOfRows * spaceBetweenRows;
        float diagonalTiltCenterOffset = ((numberOfColumns - 1) * rowPaddingOffset) * 0.5f;
        currentGridVerticalCenterOffset = ((totalGridHeight * 0.5f) + diagonalTiltCenterOffset) * rootScale.y;

        // Check if single-page centering should apply
        bool isSinglePageList = (avatarLines != null && avatarLines.Length > 0 && maxPages == 1);
        bool shouldCenter = centerPedestalsIfOnePage && isSinglePageList && visibleCount > 0 && visibleCount < pageCapacity;

        int activeSlots = shouldCenter ? (visibleCount + slotOffset) : maxGridSlots;
        int activeColumns = Mathf.CeilToInt((float)activeSlots / numberOfRows);
        int activeRows = Mathf.Min(activeSlots, numberOfRows);

        // Calculate centering offsets to position the smaller block in the middle of the full grid
        float centerOffsetX = 0f;
        float centerOffsetY = 0f;
        if (shouldCenter)
        {
            float unusedColumns = numberOfColumns - activeColumns;
            float colShift = (unusedColumns * spaceBetweenColumns) * 0.5f;
            centerOffsetX = reverseLayoutDirection ? -colShift : colShift;

            float unusedRows = numberOfRows - activeRows;
            centerOffsetY = (unusedRows * spaceBetweenRows) * 0.5f;

            SetObjectsActive(randomPageButtons, false);
            SetToggleButtonsActive(autoScrollButtons, false);
        }

        // Step 2: Position each item in root local space so TransformPoint automatically accounts for root scale & rotation
        for (int i = 0; i < pageLimit; i++)
        {
            Transform child = pageObjects[i];

            int slotIndex = i + slotOffset;
            int colIndex = slotIndex / numberOfRows;
            int rowIndex = slotIndex % numberOfRows;

            float localY = (rowIndex * spaceBetweenRows) + centerOffsetY;

            // Apply incremental padding offset to step item position out per column index
            localY += colIndex * rowPaddingOffset;

            float localX = 0f;
            // Defaults to expanding right (+X). Toggling reverseLayoutDirection expands left (-X).
            if (reverseLayoutDirection)
            {
                localX = (-colIndex * spaceBetweenColumns) + centerOffsetX;
            }
            else
            {
                localX = (colIndex * spaceBetweenColumns) + centerOffsetX;
            }

            // Step 3: Map local 2D grid coordinates to Horizontal Columns (Horizontal: X, Vertical: Y)
            Vector3 finalOffset = new Vector3(localX, localY, 0f);
            finalOffset.x += (spaceBetweenColumns * 0.5f);

            // TransformPoint factors root position, rotation, and lossyScale
            child.position = transform.TransformPoint(finalOffset);
        }

        // Step 4: Handle background calculation, scaling, and centering at full grid size
        if (decorationsContainer != null)
        {
            bool anyDecorationsEnabled = decorationBackgroundEnabled || decorationShelvesEnabled;
            decorationsContainer.SetActive(anyDecorationsEnabled);
            if (anyDecorationsEnabled)
            {
                UpdateBackgroundLayout(numberOfColumns, numberOfRows);
            }
        }
    }

    // ==========================================================
    //     BACKGROUND POSITIONING AND SIZE LOGIC
    // ==========================================================

    private void UpdateBackgroundLayout(int columnCount, int rowCount)
    {
        // 1. Calculate raw scale based on full horizontal column count and vertical row count
        float sizeX = columnCount * spaceBetweenColumns;
        float sizeY = rowCount * spaceBetweenRows;

        // 2. Calculate full grid bounds in root local space
        float halfCol = spaceBetweenColumns * 0.5f;
        float minX = halfCol;
        float maxX = halfCol;

        if (columnCount > 1)
        {
            float spanX = (columnCount - 1) * spaceBetweenColumns;
            if (reverseLayoutDirection)
            {
                minX = halfCol - spanX;
            }
            else
            {
                maxX = halfCol + spanX;
            }
        }

        float minY = 0f;
        float maxY = ((rowCount - 1) * spaceBetweenRows) + ((columnCount - 1) * rowPaddingOffset);

        // Midpoint calculation from the full grid extremities
        // Add half a row height to Y because pedestal origins are at the bottom of their vertical slot
        float trueCenterX = (minX + maxX) / 2f;
        float trueCenterY = ((minY + maxY) / 2f) + (spaceBetweenRows * 0.5f);

        // 3. Set scale changes and position offsets matching target alignment axes
        Transform bgTransform = decorationsContainer.transform;
        bgTransform.localScale = new Vector3(sizeX, sizeY, bgTransform.localScale.z);
        bgTransform.localPosition = new Vector3(trueCenterX, trueCenterY, bgTransform.localPosition.z);

        int childCount = bgTransform.childCount;
        int shelvesActivated = 0;

        for (int i = 0; i < childCount; i++)
        {
            Transform childTransform = bgTransform.GetChild(i);
            GameObject childObj = childTransform.gameObject;
            string childName = childObj.name;
            bool shouldBeActive = false;

            if (decorationShelvesEnabled && childName.ToLower().Contains("shelf"))
            {
                if (shelvesActivated < rowCount)
                {
                    shouldBeActive = true;

                    // Base of the row in root local Y is (rowIndex * spaceBetweenRows)
                    float rowBaseRootY = shelvesActivated * spaceBetweenRows;
                    // Convert root local Y into decorationsContainer local Y (accounting for bgTransform position & scale)
                    float shelfLocalY = sizeY != 0f ? (rowBaseRootY - trueCenterY) / sizeY : 0f;

                    Vector3 shelfPos = childTransform.localPosition;
                    shelfPos.y = shelfLocalY;
                    childTransform.localPosition = shelfPos;

                    shelvesActivated++;
                }
            }

            if (decorationBackgroundEnabled && childName.Contains("Back"))
            {
                shouldBeActive = true;
            }

            childObj.SetActive(shouldBeActive);
        }
    }



// ##################################################
//     EYE HEIGHT MATCHING FUNCTION
// ##################################################

    public override void OnAvatarEyeHeightChanged(VRCPlayerApi player, float prevEyeHeightAsMeters)
    {
        if (eyeHeightMatchingEnabled && player != null && player.isLocal)
        {
            Vector3 headPos = localPlayer.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;
            Vector3 currentPos = transform.position;
            float targetY = headPos.y - currentGridVerticalCenterOffset + heightOffset;

            if (targetY < minHeight)
            {
                targetY = minHeight;
            }

            currentPos.y = targetY;
            transform.position = currentPos;
        }
    }

}
