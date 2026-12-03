using System.Globalization;
using SyxLibEd.Next.Api;
using SyxLibEd.Next.Authentication;
using SyxLibEd.Next.Ui.Controls;
using SyxLibEd.Next.Ui.Theme;

namespace SyxLibEd.Next.Ui;

/// <summary>
/// Top part of the window: search for devices in the catalog, list of their public SysEx
/// files (or of the user's own files) and download of the chosen file into the outgoing pane.
/// </summary>
public sealed class CatalogPanel : UserControl
{
    private const string DateFormat = "yyyy-MM-dd";
    private const int SearchBoxWidth = 260;
    private const int DeviceListWidth = 360;
    private const int NarrowColumnWidth = 80;
    private const int NumberColumnWidth = 100;
    private const int NameColumnWidth = 130;
    private const int SysexDescriptionColumnIndex = 3;
    private const int DeviceNameColumnIndex = 0;
    private const int ListsGap = 8;

    private readonly SysexDbApiClient apiClient;
    private readonly UserSession userSession;
    private readonly TextBox searchTextBox = new()
    {
        PlaceholderText = "Device or manufacturer, e.g. dx7",
        BorderStyle = BorderStyle.None,
        BackColor = ThemeColors.Display,
        ForeColor = ThemeColors.Text,
        Font = ThemeFonts.Body,
    };

    private readonly ThemedListView deviceListView = new("Search for a device to see it here.");
    private readonly ThemedListView sysexListView = new("Select a device, or click My SysEx.");

    public CatalogPanel(SysexDbApiClient apiClient, UserSession userSession)
    {
        this.apiClient = apiClient;
        this.userSession = userSession;
        AddColumns();
        var section = new SectionPanel("SysexDB catalog") { Dock = DockStyle.Fill };

        // With docking, the control added last ends up on top.
        section.Controls.Add(CreateLists());
        section.Controls.Add(CreateToolbar());
        Controls.Add(section);
        deviceListView.SelectedIndexChanged += OnDeviceSelectionChanged;
        sysexListView.ItemActivate += OnDownloadClicked;
    }

    public event EventHandler<string>? StatusReported;

    /// <summary>The bytes of a SysEx file downloaded from the site.</summary>
    public event EventHandler<byte[]>? SysexDownloaded;

    /// <summary>The window uses it as AcceptButton, so that Enter in the search box starts the search.</summary>
    public Button SearchButton { get; } = new PadButton(PadButtonKind.Primary) { Text = "Search" };

    private async void OnSearchClicked(object? sender, EventArgs eventArgs)
    {
        await UserActionRunner.RunAsync(SearchDevicesAsync, ReportStatus);
    }

    private async void OnMySysexClicked(object? sender, EventArgs eventArgs)
    {
        await UserActionRunner.RunAsync(ShowMySysexAsync, ReportStatus);
    }

    private async void OnDeviceSelectionChanged(object? sender, EventArgs eventArgs)
    {
        if (GetSelectedTag<DeviceResponse>(deviceListView) is not DeviceResponse device)
        {
            return;
        }

        await UserActionRunner.RunAsync(() => ShowDeviceSysexAsync(device), ReportStatus);
    }

    private async void OnDownloadClicked(object? sender, EventArgs eventArgs)
    {
        await UserActionRunner.RunAsync(DownloadSelectedSysexAsync, ReportStatus);
    }

    private async Task SearchDevicesAsync()
    {
        string searchText = searchTextBox.Text.Trim();
        if (searchText.Length == 0)
        {
            ReportStatus("Type part of a device or manufacturer name, then click Search.");
            return;
        }

        PageResponse<DeviceResponse> page = await apiClient.SearchDevicesAsync(searchText, CancellationToken.None);
        sysexListView.ReplaceItems([]);
        deviceListView.ReplaceItems(page.Items.Select(CreateDeviceItem));
        ReportStatus(DescribeCount(page, "device"));
    }

    private async Task ShowDeviceSysexAsync(DeviceResponse device)
    {
        PageResponse<SysexMessageResponse> page = await apiClient.GetDeviceSysexAsync(device.Id, CancellationToken.None);
        sysexListView.ReplaceItems(page.Items.Select(CreateSysexItem));
        ReportStatus($"{device.Manufacturer.Name} {device.Name}: {DescribeCount(page, "public SysEx file")}");
    }

    private async Task ShowMySysexAsync()
    {
        if (!userSession.IsSignedIn)
        {
            ReportStatus("Sign in to see your own SysEx files.");
            return;
        }

        PageResponse<SysexMessageResponse> page = await apiClient.GetMySysexAsync(CancellationToken.None);
        deviceListView.SelectedItems.Clear();
        sysexListView.ReplaceItems(page.Items.Select(CreateSysexItem));
        ReportStatus($"My SysEx: {DescribeCount(page, "file")}");
    }

    private async Task DownloadSelectedSysexAsync()
    {
        if (GetSelectedTag<SysexMessageResponse>(sysexListView) is not SysexMessageResponse sysexMessage)
        {
            ReportStatus("Select a SysEx file in the list first.");
            return;
        }

        // The real check is done by the site (401 without sign-in); this only avoids a useless call.
        if (!userSession.IsSignedIn)
        {
            ReportStatus("Sign in to download SysEx files.");
            return;
        }

        byte[] content = await apiClient.DownloadSysexContentAsync(sysexMessage.Id, CancellationToken.None);
        SysexDownloaded?.Invoke(this, content);
        ReportStatus($"Downloaded SysEx {sysexMessage.Id} ({content.Length} bytes) into the outgoing pane.");
    }

    private static string DescribeCount<TItem>(PageResponse<TItem> page, string itemName)
    {
        string description = $"{page.TotalCount} {itemName}(s) found";
        bool hasMoreThanOnePage = page.TotalCount > page.Items.Count;
        return hasMoreThanOnePage ? $"{description}, showing the first {page.Items.Count}." : description + ".";
    }

    private static ListViewItem CreateDeviceItem(DeviceResponse device)
    {
        var item = new ListViewItem(device.Name) { Tag = device };
        item.SubItems.Add(device.Manufacturer.Name);
        item.SubItems.Add(device.PublicSysexCount.ToString(CultureInfo.InvariantCulture));
        return item;
    }

    private static ListViewItem CreateSysexItem(SysexMessageResponse sysexMessage)
    {
        var item = new ListViewItem(sysexMessage.Id.ToString(CultureInfo.InvariantCulture)) { Tag = sysexMessage };
        item.SubItems.Add($"{sysexMessage.Device.Manufacturer} {sysexMessage.Device.Name}");
        item.SubItems.Add(sysexMessage.Type?.Name ?? string.Empty);
        item.SubItems.Add(sysexMessage.Description ?? string.Empty);
        item.SubItems.Add(sysexMessage.UploadedOn?.ToString(DateFormat, CultureInfo.InvariantCulture) ?? string.Empty);
        item.SubItems.Add(sysexMessage.DownloadCount.ToString(CultureInfo.InvariantCulture));
        item.SubItems.Add(sysexMessage.IsPrivate ? "Yes" : string.Empty);
        return item;
    }

    private static TTag? GetSelectedTag<TTag>(ListView listView)
        where TTag : class
    {
        return listView.SelectedItems.Count == 0 ? null : listView.SelectedItems[0].Tag as TTag;
    }

    private void ReportStatus(string message)
    {
        StatusReported?.Invoke(this, message);
    }

    private void AddColumns()
    {
        AddColumn(deviceListView, "Device", NameColumnWidth);
        AddColumn(deviceListView, "Manufacturer", NameColumnWidth);
        AddColumn(deviceListView, "SysEx", NarrowColumnWidth);
        AddColumn(sysexListView, "Id", NarrowColumnWidth);
        AddColumn(sysexListView, "Device", NameColumnWidth);
        AddColumn(sysexListView, "Type", NameColumnWidth);
        AddColumn(sysexListView, "Description", NameColumnWidth);
        AddColumn(sysexListView, "Uploaded", NumberColumnWidth);
        AddColumn(sysexListView, "Downloads", NumberColumnWidth);
        AddColumn(sysexListView, "Private", NarrowColumnWidth);
        deviceListView.FillRemainingWidthWithColumn(DeviceNameColumnIndex);
        sysexListView.FillRemainingWidthWithColumn(SysexDescriptionColumnIndex);
    }

    /// <summary>The widths are meant for a screen at 100%: on denser screens they grow in proportion.</summary>
    private void AddColumn(ListView listView, string title, int width)
    {
        listView.Columns.Add(title, LogicalToDeviceUnits(width));
    }

    private FlowLayoutPanel CreateToolbar()
    {
        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            WrapContents = false,
            Padding = new Padding(0, 0, 0, ThemeSpacing.Medium),
        };
        var mySysexButton = new PadButton { Text = "My SysEx" };
        var downloadButton = new PadButton { Text = "Download to outgoing" };
        SearchButton.Click += OnSearchClicked;
        mySysexButton.Click += OnMySysexClicked;
        downloadButton.Click += OnDownloadClicked;
        DisplayFrame searchFrame = DisplayFrame.CreateForSingleLine(searchTextBox, SearchBoxWidth);
        toolbar.Controls.AddRange([searchFrame, SearchButton, mySysexButton, downloadButton]);
        return toolbar;
    }

    private SplitContainer CreateLists()
    {
        var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical, SplitterWidth = ListsGap, TabStop = false };
        split.Panel1.Controls.Add(new DisplayFrame(deviceListView, contentPadding: 0) { Dock = DockStyle.Fill });
        split.Panel2.Controls.Add(new DisplayFrame(sysexListView, contentPadding: 0) { Dock = DockStyle.Fill });
        split.HandleCreated += (sender, eventArgs) => split.SplitterDistance = LogicalToDeviceUnits(DeviceListWidth);
        return split;
    }
}
