# WPF Premium

WPF Premium là thư viện điều khiển giao diện cho WPF trên .NET 10, gồm các kiểu dùng lại được và điều khiển tùy chỉnh cho lịch, lựa chọn có tìm kiếm, biểu đồ, bảng, bố cục docking và hộp thoại.
Thư viện dùng biểu tượng Material từ `MahApps.Metro.IconPacks`; gói phụ thuộc này được khai báo sẵn. AvalonDock được cung cấp bởi `Dirkster.AvalonDock` và có giao diện WPF Premium đi kèm.

Cài gói NuGet `WPF_Premium` (hoặc thêm tham chiếu dự án), sau đó gộp từ điển giao diện một lần trong ứng dụng sử dụng thư viện:

```powershell
dotnet add package WPF_Premium --version 1.0.0
```

## Giao diện và tùy biến

`WpfPremium.xaml` là giao diện sáng mặc định; `WpfPremiumDark.xaml` cung cấp bảng màu tối. Cả hai dùng các tài nguyên động, nên khi đổi giao diện thì những điều khiển đang hiển thị cũng được cập nhật. Dùng `ThemeManager` để đổi giao diện lúc chạy:

```csharp
using WPF_Premium.Themes;

ThemeManager.SetTheme(Application.Current!, WpfPremiumTheme.Dark);
ThemeManager.SetTheme(Application.Current!, WpfPremiumTheme.Light);
```

Phong cách điều khiển được chọn độc lập với chế độ sáng/tối. Mỗi phong cách thay đổi bộ màu sáng/tối, bề mặt, viền, trạng thái tương tác, kiểu chữ và hình dáng dùng chung cho control. Thư viện có `Default` (phong cách hiện tại), `Modern` (chàm/cyan, bo tròn và thoáng), `Simple` (teal/trung tính, gọn và vuông) và `Classic` (màu giấy/navy, viền đậm và góc nhẹ). Chọn phong cách trong `AppearanceSettingsControl` hoặc gọi API:

```csharp
ThemeStyleManager.SetStyle(Application.Current!, WpfPremiumStyle.Modern);
```

`ThemeStyleManager.GetCurrent` trả về phong cách hiện tại; `ThemeStyleManager.StyleChanged` phát thông báo khi phong cách thay đổi. Phong cách và kích thước thành phần có thể được đặt cùng lúc qua `AppearanceSettingsManager`.

Để cố định giao diện, gộp từ điển mong muốn một lần trong `App.xaml`:

```xml
<Application.Resources>
    <ResourceDictionary>
        <ResourceDictionary.MergedDictionaries>
            <ResourceDictionary Source="/WPF_Premium;component/Themes/WpfPremiumDark.xaml" />
        </ResourceDictionary.MergedDictionaries>
    </ResourceDictionary>
</Application.Resources>
```

Thay bằng `WpfPremium.xaml` để bắt đầu với giao diện sáng. Ứng dụng minh họa khởi chạy ở chế độ sáng và có nút đổi giao diện trên thanh đầu trang.

Có thể tùy biến màu bằng cách khai báo lại các khóa tài nguyên động như `BackgroundBrush`, `ForegroundBrush`, `PrimaryBrush`, `BorderBrush` và `FocusBrush` trong từ điển tài nguyên của ứng dụng. Khai báo từ điển tùy biến sau từ điển WPF Premium để giá trị của ứng dụng được ưu tiên.

Default styles apply to `Button`, `TextBox`, `CheckBox`, `TabControl`, `TabItem`, `Label`, `ContextMenu`, `Menu`, `ProgressBar`, and `ToolTip`. Calendar, combobox, and table use WPF Premium controls rather than the stock WPF visuals.

### Cài đặt kiểu chữ, kích thước và phong cách

Thêm `AppearanceSettingsControl` vào thanh công cụ hoặc trang cài đặt. Dialog cho phép đổi phong cách, phông chữ, cỡ chữ từ 9 đến 32 pt và kích thước thành phần `sm`, `md`, `lg`; các kiểu dùng tài nguyên động sẽ cập nhật ngay sau khi áp dụng.

```xml
<controls:AppearanceSettingsControl />
```

Ứng dụng có thể áp dụng cấu hình từ mã và đọc lại cấu hình đang dùng:

```csharp
AppearanceSettingsManager.Apply(
    Application.Current!,
    new AppearanceSettings("Segoe UI", 15, ComponentSize.Large, WpfPremiumStyle.Modern));

var current = AppearanceSettingsManager.GetCurrent(Application.Current!);
```

Các ứng dụng dùng control cần tham chiếu thư viện và gộp `WpfPremium.xaml` hoặc `WpfPremiumDark.xaml` như phần trên. `AppearanceSettingsManager.SettingsChanged` phát thông báo sau mỗi lần áp dụng cấu hình.

## Danh mục thành phần

| Component | WPF type / resource |
| --- | --- |
| Accordion, Collapsible | `Expander`, styles `Accordion`, `Collapsible` |
| Appearance settings | `controls:AppearanceSettingsControl`; runtime API `AppearanceSettingsManager` và `ThemeStyleManager` với các phong cách `Default`, `Modern`, `Simple`, `Classic` |
| Alert | `ContentControl`, styles `Alert`, `AlertDestructive` |
| Alert dialog, Dialog | `DialogService.ShowAlertDialog`, `DialogService.ShowChoiceDialog`, and `DialogService.ShowDialog` |
| Docking | `controls:PremiumDockingManager`, AvalonDock-compatible manager with WPF Premium theme and localized pane/document menus |
| Attachment | `controls:AttachmentControl`, style `Attachment` |
| Badge | `controls:Badge`, style `Badge`; variants `Primary`, `Secondary`, `Success`, `Warning`, `Destructive`, and `Outline` |
| Button | `Button` default style; keys `Button`, `ButtonPrimary`, `ButtonSecondary`, `ButtonOutline`, `ButtonGhost`, `ButtonDestructive`, `ButtonLink` |
| Button group | `StackPanel`, style `ButtonGroup` |
| Split button | `controls:SplitButton`, style `SplitButton`; supports `Command`, `CommandParameter`, `Click`, `ContextMenu`, and a configurable `ButtonStyle` |
| Toolbar | `controls:Toolbar`, style `Toolbar`; arrange reusable controls in horizontal `ToolbarGroup`s separated by `ToolbarSeparator` |
| Calendar | `controls:CalendarControl`, style `Calendar` |
| Charts | `controls:ChartControl`, backed by LiveCharts2 |
| DateTimeCalendar | `controls:DateTimeCalendar` |
| DateTimeRangeCalendar | `controls:DateTimeRangeCalendar`; `DatTimeRangeCalendar` is also accepted as a style-key alias |
| Checkbox | `CheckBox` default style; key `Checkbox` |
| Combobox | `controls:ComboBoxControl`, style `Combobox` |
| Multi-select | `controls:MultiSelectControl`, style `MultiSelect`; supports search, display templates, and bindable `SelectedItems` |
| Command | `ListBox`, style `Command` |
| Context menu, Dropdown menu | `ContextMenu`, styles `ContextMenu`, `DropdownMenu` |
| Divider | `controls:Divider`, style `Divider`; supports horizontal and vertical orientation |
| Drawer, Sheet | `DialogService.ShowDrawer` and `DialogService.ShowSheet` |
| Empty | `ContentControl`, style `Empty` |
| Field validation | `controls:Field` wraps any input or input group and displays invalid state with a red frame and legend |
| File preview | `controls:FilePreviewControl`; embeds PDF viewing and visual previews for Office/OpenDocument files |
| Input | `TextBox` default style; key `Input` |
| Input group | `DockPanel`, style `InputGroup` |
| Formatted input | `controls:FormattedInputControl` with a mask and placeholder |
| Item | `ContentControl`, style `Item` |
| Kbd | `ContentControl`, style `Kbd` |
| Label | `Label`, style `Label` |
| Marker | `Separator`, style `Marker` |
| Menubar | `Menu`, style `Menubar` |
| Pagination | `controls:Pagination` with `CurrentPage`, `PageCount`, `PageChanged`, and an optional `PageChangedCommand` |
| Popover | `Popup`, style `Popover` |
| Progress | `ProgressBar`, style `Progress` |
| Radio group | `StackPanel`, style `RadioGroup` |
| Skeleton | `Border`, style `Skeleton` |
| Slider | `Slider`, style `Slider` |
| StepBar | `controls:StepBar`; set `CurrentStep` to a zero-based step index |
| Switch | `ToggleButton`, style `Switch` |
| Table | `controls:Table`, style `Table` |
| Data table | `controls:DataTableControl`; ADO.NET paging, sorting, and parameterized search |
| Search box | `controls:SearchBox`; framed search icon, bindable `Text`, clear action, placeholder, and `FocusInput()` |
| Stat card | `controls:StatCard`; title, value, description, trend, and trend color |
| Rating | `controls:RatingControl`; bindable value, maximum, read-only mode, and `ValueChanged` |
| Tabs | `TabControl`, style `Tabs` |
| Textarea | `TextBox`, style `Textarea` |
| Toast | `ToastService` and the `Toast` border style |
| Tree view | `TreeView` and `TreeViewItem`, styles `TreeViewStyle` and `TreeViewItemStyle`; expandable rows use Material icons, and headers can include `PackIconMaterial` icons |
| Toggle, Toggle group | `ToggleButton` style `Toggle`; `UniformGrid` style `ToggleGroup` |
| Tooltip | `ToolTip` default style; style key `Tooltip` |
| Trace | `ItemsControl`, style `Trace`, with `TraceEntry` items |
| Typography | `TextBlock` styles `Typography`, `TypographyH1`, `TypographyH2`, `TypographyH3`, `TypographyMuted` |
| Waterfall panel | `controls:WaterfallPanel`; set `ColumnCount`, `HorizontalSpacing`, and `VerticalSpacing` |

Other components compose WPF primitives with the library's shared compact styles and resource tokens.

### Large and server-side tables

`Table` supports two data-loading paths. Bind `ItemsSource` for externally managed collections, or set `ServerDataSource` to an `ITableDataSource` implementation; do not set both. The provider receives an asynchronous `TableDataQuery` containing offset, page size, search text, searchable columns, sort descriptors, query parameters, and an optional continuation token, and returns a `TableDataPage`. Providers can use the offset or return opaque continuation tokens for cursor/keyset queries. Filtering, sorting, and paging remain provider responsibilities, so database-backed providers can process those operations in the database and avoid materializing the full result set in the UI.

```csharp
public sealed class OrdersDataSource : ITableDataSource
{
    private readonly IOrdersRepository _repository;

    public OrdersDataSource(IOrdersRepository repository) =>
        _repository = repository;

    public Task<TableDataPage> LoadPageAsync(
        TableDataQuery query,
        CancellationToken cancellationToken)
    {
        return _repository.LoadPageAsync(
            query.Offset,
            query.PageSize,
            query.SearchText,
            query.SearchableColumns,
            query.Sorts,
            query.Filters,
            query.ContinuationToken,
            cancellationToken);
    }
}
```

```xml
<controls:Table PageSize="200"
                SearchText="{Binding SearchText}"
                ServerDataSource="{Binding OrdersDataSource}">
    <!-- Configure columns as for a regular DataGrid. -->
</controls:Table>
```

The control prefetches when roughly one viewport remains, cancels superseded or unloaded requests, and uses row virtualization with recycling. Each server page is appended with a single collection reset notification, so the bound view refreshes once per batch rather than once per row. The provider should use cancellable async I/O and stable ordering, and should report `HasMore` accurately; `TotalCount` is optional. Loaded batches are retained for scroll-back, so applications should choose a sensible `PageSize` and avoid eagerly materializing the full source. `DataTableControl.DataSource` enables the same provider mode and hides its page navigator. Its existing `Query`/ADO.NET pagination mode remains available when no provider is assigned. For applications that already own an incremental collection, `Table.IncrementalLoadHandler` lets the control manage the near-bottom request while the application continues to own the collection and query state.

## Điều khiển tùy chỉnh

Khai báo không gian tên thư viện trong XAML:

```xml
xmlns:controls="clr-namespace:WPF_Premium.Controls;assembly=WPF_Premium"
```

Dùng trực tiếp bộ biểu tượng Material trong XAML:

```xml
xmlns:iconPacks="http://metro.mahapps.com/winfx/xaml/iconpacks"
<iconPacks:PackIconMaterial Kind="Calendar" />
```

Sử dụng docking manager của WPF Premium cùng các layout AvalonDock hiện có:

```xml
xmlns:premium="clr-namespace:WPF_Premium.Controls;assembly=WPF_Premium"
xmlns:avalonDockLayout="clr-namespace:AvalonDock.Layout;assembly=AvalonDock"
<premium:PremiumDockingManager>
    <avalonDockLayout:LayoutRoot>
        <!-- Khai báo các panel, ngăn và tài liệu. -->
    </avalonDockLayout:LayoutRoot>
</premium:PremiumDockingManager>
```

`PremiumDockingManager` giữ nguyên API layout, kéo-thả, float, auto-hide và đóng/mở pane của AvalonDock; WPF_Premium cung cấp control/API và theme nhất quán ở lớp ứng dụng. `Themes/WpfPremiumAvalonDock.xaml` áp dụng bảng màu và menu ngữ cảnh có thể bản địa hóa. Thêm từ điển ngôn ngữ vào tài nguyên ứng dụng sau giao diện WPF Premium:

```xml
<ResourceDictionary Source="/WPF_Premium;component/Resources/AvalonDock.vi.xaml" />
```

`Resources/AvalonDock.vi.xaml` cung cấp các khóa `AvalonDock.*`; menu ngữ cảnh của tài liệu và các ngăn có thể ghim dùng các khóa này qua tài nguyên động. Các menu dùng style `DropdownMenu` để đồng bộ màu sắc, viền và trạng thái rê chuột với giao diện dự án.

`CalendarControl` tự vẽ lịch tháng và hỗ trợ chọn ngày đơn hoặc khoảng ngày qua các thuộc tính `SelectionMode`, `SelectedDate`, `RangeStartDate` và `RangeEndDate`. `DateTimeCalendar` là trường chọn ngày giờ gọn, mở lịch và bộ chọn giờ tùy chỉnh, đồng thời cung cấp thuộc tính `SelectedDateTime` hỗ trợ liên kết hai chiều. `DateTimeRangeCalendar` mở bộ chọn khoảng ngày hai tháng, có mốc chọn nhanh, giờ bắt đầu/kết thúc và thao tác Áp dụng/Hủy/Xóa. Hai thuộc tính `StartDateTime` và `EndDateTime` được cập nhật khi nhấn Áp dụng.

`ComboBoxControl` là hộp chọn dạng bật lên có tìm kiếm, với các thuộc tính `ItemsSource`, `SelectedItem`, `DisplayMemberPath`, `ItemTemplate`, `Placeholder` và `SearchEnabled`. Điều khiển hỗ trợ danh sách có thể quan sát và liên kết lựa chọn hai chiều.

`MultiSelectControl` dùng danh sách bật lên có tìm kiếm và cho phép chọn nhiều mục mà không đóng danh sách. Liên kết `SelectedItems` với `IList` có thể thay đổi như `ObservableCollection<T>`; phần tóm tắt hiển thị tên mục hoặc số mục đã chọn.

```xml
<controls:MultiSelectControl ItemsSource="{Binding FrameworkOptions}"
                             SelectedItems="{Binding SelectedFrameworks, Mode=TwoWay}"
                             DisplayMemberPath="Name"
                             Placeholder="Select frameworks"
                             Style="{StaticResource MultiSelect}" />
```

`SplitButton` runs its main action through `Command` or `Click` and opens its `ContextMenu` from the arrow. Use `ButtonStyle` to choose an existing button variant.

```xml
<controls:SplitButton Content="Publish"
                      Style="{StaticResource SplitButton}"
                      ButtonStyle="{StaticResource ButtonOutline}"
                      Command="{Binding PublishCommand}">
    <controls:SplitButton.ContextMenu>
        <ContextMenu Style="{StaticResource DropdownMenu}"
                     DataContext="{Binding PlacementTarget.DataContext, RelativeSource={RelativeSource Self}}">
            <MenuItem Header="Publish and notify" Command="{Binding PublishAndNotifyCommand}" />
            <MenuItem Header="Schedule publish" Command="{Binding SchedulePublishCommand}" />
        </ContextMenu>
    </controls:SplitButton.ContextMenu>
</controls:SplitButton>
```

`Toolbar` is a horizontally scrollable container for composing buttons, selectors, split buttons, and other controls into grouped tool sections.

```xml
<controls:Toolbar Style="{StaticResource Toolbar}">
    <StackPanel Style="{StaticResource ToolbarGroup}">
        <Button Content="Bold" Style="{StaticResource ToolbarIconButton}" />
        <Button Content="Italic" Style="{StaticResource ToolbarIconButton}" />
    </StackPanel>
    <Separator Style="{StaticResource ToolbarSeparator}" />
    <StackPanel Style="{StaticResource ToolbarGroup}">
        <Button Content="Find" Style="{StaticResource ToolbarButton}" />
    </StackPanel>
</controls:Toolbar>
```

`Table` derives from `DataGrid` for standard column binding and selection behavior, with library-owned compact row, header, and cell styles. Declare columns explicitly using `controls:Table.Columns`.

`DataTableControl` runs server-side search, sorting, and pagination through ADO.NET `DbConnection`; it does not depend on a specific provider. Configure a connection factory that returns a new connection, a base `SELECT` query without `ORDER BY`/pagination, searchable output columns, and an allow-list of sortable output columns. The control builds parameterized search and page queries, quotes column identifiers for the selected `DataTableSqlDialect`, and disposes each connection after loading. It supports SQL Server, SQLite, PostgreSQL, and MySQL paging syntax.

```xml
<controls:DataTableControl x:Name="Products" PageSize="10"
                           SqlDialect="Sqlite">
    <controls:DataTableControl.Columns>
        <DataGridTextColumn Header="Product" Binding="{Binding Name}"
                            SortMemberPath="Name" Width="*" />
        <DataGridTextColumn Header="Category" Binding="{Binding Category}"
                            SortMemberPath="Category" Width="*" />
    </controls:DataTableControl.Columns>
</controls:DataTableControl>
```

```csharp
Products.ConnectionFactory = () => new SqliteConnection(connectionString);
Products.Query = "SELECT Id, Name, Category FROM Products";
Products.SearchableColumns.Add("Name");
Products.SearchableColumns.Add("Category");
Products.SortableColumns.Add("Name");
Products.SortableColumns.Add("Category");
Products.QueryParameters["tenantId"] = currentTenantId;
await Products.RefreshAsync();
```

`Microsoft.Data.Sqlite` (or another provider) is an application dependency, not a dependency of WPF Premium. Searchable and sortable column names must be actual output columns; only add trusted names to these allow-lists. Query parameters are added to both the page and count commands. For complex queries, `CountQuery` can provide a separate base count statement; it must not include a `WHERE` clause for the control's search filter. `LoadFailed` reports errors, and the control also displays the error beside the table.

`ChartControl` supports line, area, column, horizontal bar, stacked column/bar, step line, scatter, pie, and doughnut charts. Set `Kind`, `Series`, and optional category `Labels`; pie and doughnut data uses one non-negative value per named series. Observable series and label collections refresh the chart, and LiveCharts observes mutable value collections for Cartesian series. Chart colors refresh when `ThemeManager` switches between light and dark.

```xml
<controls:ChartControl Kind="Line"
                       Title="Monthly revenue"
                       Labels="{Binding Months}"
                       Series="{Binding RevenueSeries}"
                       Height="300" />
```

`ChartSeries` is constructed from a display name and an `IReadOnlyList<double>`. Scatter series optionally accept a matching X-value list; if omitted, point indexes are used. The theme provides five chart colors (`ChartColor1Brush` through `ChartColor5Brush`) and uses the active theme's foreground, border, and surface colors for axes, legends, and tooltips. LiveCharts2 requires Windows 10 version 2004 (build 19041) or later.

`DialogService.ShowDialog`, `ShowAlertDialog`, `ShowChoiceDialog`, `ShowDrawer`, and `ShowSheet` create owner-modal overlays with close and Escape handling. `ShowChoiceDialog` accepts two or more uniquely identified choices and returns the selected ID, or `null` if the dialog is dismissed. Drawer and sheet edges can be selected with `OverlayDirection.Left`, `Top`, `Right`, or `Bottom`; the defaults are right for a drawer and bottom for a sheet. The alert dialog returns `true` for confirmation and `false` for cancellation; other overlays return `null` when closed.

```csharp
DialogService.ShowDrawer(owner, "Details", content, OverlayDirection.Left);
DialogService.ShowSheet(owner, "Filters", content, OverlayDirection.Top);
```

`Field` is a `ContentControl` that can wrap any input or group of inputs, including text, numeric text, checkbox, radio, combo, date/time, and attachment controls. Its `Error` property can be set directly or bound to a view-model error; a non-empty error displays in the frame legend and turns the frame red. `IsRequired` only marks the field visually; validation rules remain owned by the application.

```xml
<controls:Field Label="Project name"
                IsRequired="True"
                Error="{Binding ProjectNameError}">
    <TextBox Text="{Binding ProjectName, UpdateSourceTrigger=PropertyChanged}" />
</controls:Field>
```

WPF binding validation errors can also drive the field automatically. Enable `NotifyOnValidationError` on the child bindings so the field can observe bubbled validation events:

```xml
<controls:Field Label="Retry count" IsRequired="True">
    <TextBox Text="{Binding RetryCount,
                            ValidatesOnDataErrors=True,
                            NotifyOnValidationError=True}" />
</controls:Field>
```

Cùng thành phần `Field` có thể bao quanh nhóm hộp kiểm, nhóm nút chọn hoặc nhiều điều khiển. Khi có lỗi liên kết, lỗi đầu tiên được hiển thị; thuộc tính `Description` dùng làm dòng hướng dẫn khi trường hợp lệ.

`Pagination` keeps `CurrentPage` within `1..PageCount`, provides previous/next and a bounded set of page buttons, and raises the bubbling `PageChanged` routed event. Bind `CurrentPage` two-way for MVVM use, or bind `PageChangedCommand` when changing the page must invoke an asynchronous view-model command without treating external page updates as user input.

`StepBar.CurrentStep` is zero-based; completed, current, and upcoming steps receive distinct theme-aware markers. `WaterfallPanel` assigns each visible child to the currently shortest column and lays out children without requiring fixed heights.

`AttachmentControl.Files` is an `ObservableCollection<string>` of selected local file paths. The control opens the system file picker and supports removing a selected path; it does not copy, upload, or delete files.

`FilePreviewControl` opens PDF files in the embedded WebView2 PDF viewer and renders DOC/DOCX, XLS/XLSX, PPT/PPTX, and ODT/ODS/ODP locally as pagelike documents, spreadsheet tables, or slides. Preview generation does not upload documents or require a network connection. WebView2 Runtime must be installed; Office layout is an approximation and advanced features such as spreadsheet recalculation, animations, and some embedded objects may differ from Microsoft Office or WPS.

`ToastService.Show(owner, message, kind, duration)` displays a non-modal toast and returns its `Window`. `kind` can be `ToastKind.Default`, `ToastKind.Success`, or `ToastKind.Destructive`; duration must be positive.

`Trace` renders a compact, expandable activity timeline for in-progress AI work. `TraceEntryKind` covers thought, plan, queue, reasoning, sources, stack trace, subagent, task, terminal, test results, tool, chain-of-thought, and error patterns. Entries can include duration, active state, added/removed line counts, command/output blocks, child steps, linked sources, status, details, and optional navigation/action commands:

```xml
<ItemsControl Style="{StaticResource Trace}" ItemsSource="{Binding TraceItems}">
    <controls:TraceEntry Kind="Tool"
                         Title="Ran pnpm --version"
                         Icon="WrenchOutline"
                         Command="pnpm --version"
                         Output="9.12.0"
                         IsExpanded="True" />
</ItemsControl>
```

## Theme tokens

Colors are exposed as dynamic resources, including `BackgroundBrush`, `ForegroundBrush`, `CardBrush`, `MutedBrush`, `MutedForegroundBrush`, `BorderBrush`, `PrimaryBrush`, `SecondaryBrush`, `DestructiveBrush`, `SuccessBrush`, `WarningBrush`, `TraceActiveBrush`, and `ChartColor1Brush` through `ChartColor5Brush`. Override a token in application resources to customize the theme.

## Bản đồ ngoại tuyến

`OfflineMapControl` có sẵn bản đồ thế giới ngoại tuyến từ dữ liệu địa lý tích hợp; không cần cung cấp tệp bản đồ hoặc kết nối mạng. Ứng dụng chỉ cần truyền danh sách vị trí WGS84 (vĩ độ, kinh độ):

```xml
<controls:OfflineMapControl x:Name="MapView" Height="420" />
```

```csharp
MapView.Locations = new[]
{
    new OfflineMapLocation(21.0285, 105.8542, "Hồ Gươm", "ho-guom"),
    new OfflineMapLocation(21.0368, 105.8342, "Lăng Chủ tịch Hồ Chí Minh")
};
```

Có thể gán một `ObservableCollection<OfflineMapLocation>` để tự cập nhật các điểm khi danh sách thay đổi. Tọa độ sai phạm vi được bỏ qua. Điều khiển có nút phóng to, thu nhỏ và đưa tất cả vị trí vào khung nhìn. Nếu cần, `MapFilePath` có thể trỏ đến MBTiles cục bộ; cách hiển thị nhãn/biểu tượng đã được kết xuất sẵn trong MBTiles sẽ giữ nguyên.

Nhãn trên bản đồ tích hợp được phân cấp theo mức thu phóng: bản đồ tổng quan ưu tiên địa danh lớn, còn tên tỉnh, thành phố, đảo và địa hình biển lần lượt xuất hiện khi phóng gần để giảm chồng lấp.

Bản đồ tích hợp dùng dữ liệu [Natural Earth 1:10m](https://www.naturalearthdata.com/downloads/), gồm đường bờ, quốc gia, hơn 4.500 vùng hành chính cấp 1, địa danh, đảo nhỏ, các vùng biển, rạn san hô/đảo san hô và các dải địa hình đáy biển từ 0 đến 10.000 m. Khi phóng to, đường bờ đảo nhỏ được vẽ chi tiết hơn và có thêm nhãn đảo, đá, rạn, bãi cạn/bãi ngầm từ [GeoNames](https://www.geonames.org/), theo giấy phép [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). GeoNames ghi công dữ liệu gốc như sau: “This work is based on data from GeoNames.org.” Dữ liệu đảo và tên địa danh được cung cấp nguyên trạng, có thể chưa đầy đủ hoặc có sai số. Lớp đáy biển là các đường đẳng sâu khái quát tạo từ SRTM Plus; lớp rạn san hô Natural Earth chỉ gồm các rạn lớn từ WDB2. Các lớp này giúp định hướng trực quan ở quy mô bản đồ thế giới, không thể hiện đầy đủ mọi rạn, bãi cạn, điểm đo độ sâu hay chướng ngại hàng hải, và không phải hải đồ hàng hải chính thức. Không dùng để điều hướng hoặc đánh giá an toàn hàng hải. Dữ liệu Natural Earth thuộc phạm vi công cộng. Các vùng biển và biên giới hiển thị chỉ mang tính tham khảo, không phải ranh giới chủ quyền, EEZ hay dữ liệu pháp lý.

## Hiệu ứng chuyển động

Các trạng thái tương tác dùng chuyển động ngắn trên opacity hoặc render transform để tạo phản hồi khi rê chuột, nhấn, focus, chọn mục hoặc cập nhật dữ liệu. Trang demo cũng chuyển cảnh nhẹ; các hiệu ứng tránh thay đổi bố cục trong lúc chạy và không dùng vòng lặp animation liên tục.
