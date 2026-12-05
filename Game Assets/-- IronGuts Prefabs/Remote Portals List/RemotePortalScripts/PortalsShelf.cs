using UdonSharp;
using UnityEngine;
using VRC.SDK3.Components;
using VRC.SDKBase;
using VRC.Udon;
using VRC.SDK3.StringLoading;
using VRC.Udon.Common.Interfaces;
using TMPro;

public class PortalsShelf : UdonSharpBehaviour
{
    [Header("Remote Portal List | Prefab by Kitto Dev and Irongut")]
    [Header("Updated 8/13/2026 | Version 1.2")]

    [Header("Remote Config")]
    [Tooltip("Raw Pastebin URL (e.g., https://pastebin.com/raw/abc123)")]
    [SerializeField] private VRCUrl portalListUrl;
    [SerializeField] private VRCUrl portalListUrlBackup;

    [Header("Portals Per Page")]
    [Tooltip("Assign portals in page order")]
    [SerializeField] private VRC_PortalMarker[] Portals;
    [SerializeField] private GameObject[] PortalShield;


    private string[] portalLines;
    private int currentPage = 0;
    private int portalsPerPage;

    void Start()
    {
        LoadList();
    }

    private void LoadList()
    {
        portalsPerPage = Portals.Length;
        VRCStringDownloader.LoadUrl(portalListUrl, (IUdonEventReceiver)this);
    }

    void OnEnable()
    {
        currentPage = 0; // Reset to first page when enabled
        UpdatePage();
    }

    public override void OnStringLoadSuccess(IVRCStringDownload result)
    {
        string raw = result.Result;
        portalLines = raw.Split(new[] { '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries);
        UpdatePage();
    }

    public override void OnStringLoadError(IVRCStringDownload result)
    {
        Debug.LogError("[portalshelf] Error loading portal list: " + result.Error);
        VRCStringDownloader.LoadUrl(portalListUrlBackup, (IUdonEventReceiver)this);
    }

    public void NextPage()
    {
        int maxPages = Mathf.CeilToInt((float)portalLines.Length / portalsPerPage);
        if (currentPage < maxPages - 1)
        {
            currentPage++;
            UpdatePage();
        }
    }

    public void PreviousPage()
    {
        if (currentPage > 0)
        {
            currentPage--;
            UpdatePage();
        }
    }

    private void UpdatePage()
    {
        int startIndex = currentPage * portalsPerPage;

        for (int i = 0; i < portalsPerPage; i++)
        {
            int index = startIndex + i;
            VRC_PortalMarker portal = Portals[i];
            GameObject portalcontainer = PortalShield[i];

            if (index < portalLines.Length)
            {
                string[] parts = portalLines[index].Split(',');
                if (parts.Length >= 3)
                {
                    string portalid = parts[0].Trim();
                    string portalname = parts[1].Trim();
                    string portalcreator = parts[2].Trim();

                    portal.roomId = portalid;
                    portal.gameObject.SetActive(true);
                    portalcontainer.gameObject.SetActive(true);

                }
                else
                {
                    portal.gameObject.SetActive(false);
                    portalcontainer.gameObject.SetActive(false);
                }
            }
            else
            {
                portal.gameObject.SetActive(false);
                portalcontainer.gameObject.SetActive(false);
            }
        }
    }
}