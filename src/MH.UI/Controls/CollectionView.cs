using MH.UI.Dialogs;
using MH.UI.Interfaces;
using MH.Utils;
using MH.Utils.BaseClasses;
using MH.Utils.EventsArgs;
using MH.Utils.Extensions;
using MH.Utils.Interfaces;
using MH.Utils.Localization;
using MH.Utils.Tree;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

namespace MH.UI.Controls;

public interface ICollectionViewHost : ITreeViewHost;

public abstract class CollectionView : TreeView {
  internal static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    private const string _prefix = "CollectionView.";
    public const string Shuffle = _prefix + "Shuffle.cmd";
    public const string SortOrderAscending = _prefix + "SortOrder.Ascending";
    public const string SortOrderDescending = _prefix + "SortOrder.Descending";
    public const string TxtSortBy = _prefix + "txt.SortBy";
    public const string SortAscending = _prefix + "SortAscending.cmd";
    public const string SortDescending = _prefix + "SortDescending.cmd";
    public const string Sort = _prefix + "Sort.cmd";
    public const string TxtViewMode = _prefix + "txt.ViewMode";
    public const string ViewModeContent = _prefix + "ViewMode.Content";
    public const string ViewModeDetails = _prefix + "ViewMode.Details";
    public const string ViewModeList = _prefix + "ViewMode.List";
    public const string ViewModeThumbBig = _prefix + "ViewMode.ThumbBig";
    public const string ViewModeThumbMedium = _prefix + "ViewMode.ThumbMedium";
    public const string ViewModeThumbSmall = _prefix + "ViewMode.ThumbSmall";
    public const string ViewModeTiles = _prefix + "ViewMode.Tiles";
    public const string OpenGroupByDialog = _prefix + "OpenGroupByDialog.cmd";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (Shuffle, "Shuffle"),
        (SortOrderAscending, "Ascending"),
        (SortOrderDescending, "Descending"),
        (TxtSortBy, "Sort by"),
        (SortAscending, "Ascending"),
        (SortDescending, "Descending"),
        (Sort, "Sort"),
        (TxtViewMode, "View"),
        (ViewModeContent, "Content"),
        (ViewModeDetails, "Details"),
        (ViewModeList, "List"),
        (ViewModeThumbBig, "Thumb big"),
        (ViewModeThumbMedium, "Thumb medium"),
        (ViewModeThumbSmall, "Thumb small"),
        (ViewModeTiles, "Tiles"),
        (OpenGroupByDialog, "Group by")
      ]);
    }

    public static void Register() { }

    public static string Get(string key) =>
      LocalizationManager.Get(_assembly, key);
  }

  private static void _localizeStatic() {
    SortOrderTextMap[0] = new(SortOrder.Ascending, _loc.Get(_loc.SortOrderAscending));
    SortOrderTextMap[1] = new(SortOrder.Descending, _loc.Get(_loc.SortOrderDescending));

    _viewModeTextMap[ViewMode.Content] = _loc.Get(_loc.ViewModeContent);
    _viewModeTextMap[ViewMode.Details] = _loc.Get(_loc.ViewModeDetails);
    _viewModeTextMap[ViewMode.List] = _loc.Get(_loc.ViewModeList);
    _viewModeTextMap[ViewMode.ThumbBig] = _loc.Get(_loc.ViewModeThumbBig);
    _viewModeTextMap[ViewMode.ThumbMedium] = _loc.Get(_loc.ViewModeThumbMedium);
    _viewModeTextMap[ViewMode.ThumbSmall] = _loc.Get(_loc.ViewModeThumbSmall);
    _viewModeTextMap[ViewMode.Tiles] = _loc.Get(_loc.ViewModeTiles);
  }

  public enum SortOrder { Ascending, Descending }
  public enum ViewMode { Content, Details, List, ThumbBig, ThumbMedium, ThumbSmall, Tiles }

  protected bool _layoutDirty;
  private int _selectedCount;

  public class SortField<T>(string name, string title, Func<T, IComparable> selector, IComparer? comparer = null) : ObservableObject {
    private string _title = title;

    public string Name { get; } = name;
    public string Title { get => _title; set { _title = value; OnPropertyChanged(); } }
    public Func<T, IComparable> Selector { get; } = selector;
    public IComparer? Comparer { get; } = comparer;

    public SortField(string name, Func<T, IComparable> selector, IComparer? comparer = null)
      : this(name, name, selector, comparer) { }
  }

  protected ViewMode[] ViewModes { get; }

  public new ICollectionViewHost? Host { get; set; }
  public bool AddInOrder { get; set; } = true;
  public bool CanOpen { get; set; } = true;
  public bool CanSelect { get; set; } = true;
  public bool IsMultiSelect { get; set; } = true;
  public int GroupContentOffset { get; set; } = 0;
  public string Icon { get; set; }
  public string Name { get; set; }
  public static int ItemBorderSize { get; set; } = 2;
  public int SelectedCount { get => _selectedCount; set { _selectedCount = value; OnPropertyChanged(); } }

  public static KeyValuePair<SortOrder, string>[] SortOrderTextMap { get; } = [
    new (SortOrder.Ascending, _loc.Get(_loc.SortOrderAscending)),
    new (SortOrder.Descending, _loc.Get(_loc.SortOrderDescending))
  ];

  protected static readonly Dictionary<ViewMode, string> _viewModeTextMap = new() {
    { ViewMode.Content, _loc.Get(_loc.ViewModeContent) },
    { ViewMode.Details, _loc.Get(_loc.ViewModeDetails) },
    { ViewMode.List, _loc.Get(_loc.ViewModeList) },
    { ViewMode.ThumbBig, _loc.Get(_loc.ViewModeThumbBig) },
    { ViewMode.ThumbMedium, _loc.Get(_loc.ViewModeThumbMedium) },
    { ViewMode.ThumbSmall, _loc.Get(_loc.ViewModeThumbSmall) },
    { ViewMode.Tiles, _loc.Get(_loc.ViewModeTiles) }
  };

  static CollectionView() {
    LocalizationManager.LanguageChanged += _localizeStatic;
  }

  protected CollectionView(string icon, string name, ViewMode[] viewModes) {
    Icon = icon;
    Name = name;

    if (viewModes.Length == 0)
      throw new ArgumentException("At least one ViewMode must be specified");

    ViewModes = viewModes;
  }

  public virtual void OpenItem(object? item) { }
  public virtual void SelectItem(object row, object item, bool isCtrlOn, bool isShiftOn) { }
  public virtual void SetExpanded(object group) { }
  public virtual IEnumerable<ITreeItem> GetMenu(object item) => [];

  internal abstract void _clearLastSelected();

  protected override void _onWidthChanged() {
    if (IsVisible) {
      _applyLayout();
      ScrollToTopItem();
    }
    else
      _layoutDirty = true;
  }

  protected void _applyLayout() {
    if (RootHolder is [ICollectionViewGroup group])
      group.Width = Width;
  }
}

public abstract class CollectionView<T> : CollectionView where T : class, ISelectable {
  private void _localize() {
    OpenGroupByDialogCommand.Text = _loc.Get(_loc.OpenGroupByDialog);
    ShuffleCommand.Text = _loc.Get(_loc.Shuffle);
    SortCommand.Text = _loc.Get(_loc.Sort);
    SortAscendingCommand.Text = _loc.Get(_loc.SortAscending);
    SortDescendingCommand.Text = _loc.Get(_loc.SortDescending);
  }

  private readonly HashSet<CollectionViewGroup<T>> _groupByItemsRoots = [];
  private readonly GroupByDialog _groupByDialog = new();
  private readonly HashSet<T> _pendingRemove = [];
  private readonly HashSet<T> _pendingUpdate = [];
  private List<T>? _unfilteredSource;
  private ICollectionViewFilter<T>? _filter;
  private bool _filterIsChanging;

  public CollectionViewGroup<T> Root { get; set; }
  public T? TopItem { get; set; }
  public T? LastSelectedItem { get; protected set; }
  public CollectionViewGroup<T>? TopGroup { get; set; }
  public CollectionViewRow<T>? LastSelectedRow { get; protected set; }
  public SortField<T>? DefaultSortField { get; set; }
  public SortOrder DefaultSortOrder { get; set; } = SortOrder.Ascending;
  public string PositionSlashCount => _getPositionSlashCount(LastSelectedRow?.Parent as CollectionViewGroup<T>, LastSelectedItem);

  public AsyncRelayCommand<CollectionViewGroup<T>> OpenGroupByDialogCommand { get; }
  public RelayCommand<CollectionViewGroup<T>> ShuffleCommand { get; }
  public RelayCommand<CollectionViewGroup<T>> SortCommand { get; }
  public RelayCommand<CollectionViewGroup<T>> SortAscendingCommand { get; }
  public RelayCommand<CollectionViewGroup<T>> SortDescendingCommand { get; }

  public event EventHandler<T>? ItemOpenedEvent;
  public new event EventHandler<SelectionEventArgs<T>>? ItemSelectedEvent;
  public event EventHandler? FilterAppliedEvent;

  protected CollectionView(string icon, string name, ViewMode[] viewModes) : base(icon, name, viewModes) {
    Root = new(this, [], null);
    OpenGroupByDialogCommand = new(_openGroupByDialog, Res.IconGroup, _loc.Get(_loc.OpenGroupByDialog));
    ShuffleCommand = new(_shuffle, Res.IconRandom, _loc.Get(_loc.Shuffle));
    SortCommand = new(_sort, Res.IconSort, _loc.Get(_loc.Sort));
    SortAscendingCommand = new(g => _sortBy(g!, g!.CurrentSortField, SortOrder.Ascending), g => g != null, null, _loc.Get(_loc.SortAscending));
    SortDescendingCommand = new(g => _sortBy(g!, g!.CurrentSortField, SortOrder.Descending), g => g != null, null, _loc.Get(_loc.SortDescending));

    LocalizationManager.LanguageChanged += _localize;
  }

  protected void _raiseItemOpened(T item) => ItemOpenedEvent?.Invoke(this, item);
  protected void _raiseItemSelected(SelectionEventArgs<T> args) => ItemSelectedEvent?.Invoke(this, args);
  protected void _raiseFilterApplied() => FilterAppliedEvent?.Invoke(this, EventArgs.Empty);

  public abstract int GetItemSize(ViewMode viewMode, T item, bool getWidth);
  public abstract IEnumerable<GroupByItem<T>> GetGroupByItems(IEnumerable<T> source);
  public abstract int SortCompare(T itemA, T itemB);
  protected virtual void _onItemOpened(T item) { }
  protected virtual void _onItemSelected(SelectionEventArgs<T> args) { }
  public virtual string GetItemTemplateName(ViewMode viewMode) => string.Empty;
  public abstract IEnumerable<SortField<T>> GetSortFields();

  public override void ScrollToTopItem() =>
    ScrollTo(TopGroup, TopItem);

  public override bool IsHitTestItem(ITreeItem item) =>
    item is CollectionViewRow<T> or CollectionViewGroup<T>;

  public override void OpenItem(object? item) {
    if (item is not T i) return;
    _raiseItemOpened(i);
    _onItemOpened(i);
  }

  public override void SelectItem(object row, object item, bool isCtrlOn, bool isShiftOn) {
    if (row is not CollectionViewRow<T> r || item is not T i) return;
    if (!IsMultiSelect) { isCtrlOn = false; isShiftOn = false; }
    LastSelectedItem = i;
    LastSelectedRow = r;
    var args = new SelectionEventArgs<T>(((CollectionViewGroup<T>)r.Parent!).Source, i, isCtrlOn, isShiftOn);
    _raiseItemSelected(args);
    _onItemSelected(args);
    OnPropertyChanged(nameof(PositionSlashCount));
  }

  public void Reload(List<T> source, GroupMode groupMode, GroupByItem<T>[]? groupByItems, bool expandAll, bool sortSource) {
    if (sortSource) Sort(source);

    if (_filter != null) {
      _unfilteredSource = [.. source];
      source = [.. source.Where(_filter.Filter)];
    }

    var root = new CollectionViewGroup<T>(this, source, new(new ListItem(Icon, Name, this), null)) {
      ViewMode = ViewModes[0],
      IsGroupingRoot = true,
      IsGroupBy = groupMode is GroupMode.GroupBy or GroupMode.GroupByRecursive,
      IsThenBy = groupMode is GroupMode.ThenBy or GroupMode.ThenByRecursive,
      IsRecursive = groupMode is GroupMode.GroupByRecursive or GroupMode.ThenByRecursive,
      GroupByItems = groupByItems?.Length == 0 ? null : groupByItems,
      Width = Width,
      CurrentSortField = sortSource ? DefaultSortField : null,
      CurrentSortOrder = DefaultSortOrder
    };

    _pendingRemove.Clear();
    _pendingUpdate.Clear();
    TopGroup = null;
    TopItem = default;
    Host?.ScrollToTop();
    _updateRoot(root, _ => {
      Root = root;
      Root.GroupIt();
      CollectionViewGroup<T>.RemoveEmptyGroups(Root, null, null);
      if (expandAll) Root.SetExpanded<CollectionViewGroup<T>>(true);
      CollectionViewGroup<T>.ReWrapAll(Root);
    });

    _groupByItemsRoots.Clear();
    _groupByItemsRoots.Add(Root);
    _clearLastSelected();
  }

  public void ReWrapAll() {
    _updateRoot(Root, _ => CollectionViewGroup<T>.ReWrapAll(Root));
    ScrollTo(TopGroup, TopItem);
  }

  public void ReWrapAll(IEnumerable<T> items) {
    if (Root.Source.Intersect(items).Any()) ReWrapAll();
  }

  public void Insert(T item) =>
    Insert([item]);

  public void Insert(T[] items) =>
    _reGroupItems(items, false, false);

  public void Update(T item) =>
    Update([item]);

  public void Update(T[] items) =>
    _reGroupItems(items, false, true);

  public void Remove(T item) =>
    Remove([item]);

  public void Remove(T[] items) =>
    _reGroupItems(items, true, true);

  protected bool _reGroupPendingItems() {
    if (_pendingRemove.Count == 0 && _pendingUpdate.Count == 0) return false;
    _reGroupItems([.. _pendingRemove], true, false);
    _reGroupItems([.. _pendingUpdate.Except(_pendingRemove)], false, false);
    _pendingRemove.Clear();
    _pendingUpdate.Clear();
    _layoutDirty = true;
    return true;
  }

  private void _reGroupItems(T[]? items, bool remove, bool ifContains) {
    if (items == null || items.Length == 0) return;

    if (!IsVisible && remove) {
      items.ForEach(x => _pendingRemove.Add(x));
      return;
    }

    if (ifContains) items = [.. Root.Source.Intersect(items)];
    if (items.Length == 0) return;

    if (!IsVisible && !remove) {
      items.ForEach(x => _pendingUpdate.Add(x));
      return;
    }

    if (!_filterIsChanging)
      _updateUnfilteredSource(items, remove);

    var toReWrap = new HashSet<CollectionViewGroup<T>>();

    if (remove) {
      if (items.Contains(TopItem))
        TopItem = TopGroup?.Source.GetNextOrPreviousItem(items);

      foreach (var item in items)
        Root.RemoveItem(item, toReWrap);
    }
    else {
      foreach (var gbiRoot in _groupByItemsRoots)
        gbiRoot.UpdateGroupByItems([.. GetGroupByItems(items)]);

      var toInsert = _filter == null
        ? items
        : [.. items.Where(_filter.Filter)];

      foreach (var item in toInsert)
        Root.InsertItem(item, toReWrap);
    }

    _clearLastSelected();
    RemoveEmptyGroups(Root, toReWrap);
  }

  private void _updateUnfilteredSource(T[] items, bool remove) {
    if (_unfilteredSource == null) return;

    if (remove) {
      foreach (var item in items)
        _unfilteredSource.Remove(item);

      return;
    }

    var toInsert = items.Except(_unfilteredSource).ToArray();
    foreach (var item in toInsert) {
      if (AddInOrder)
        _unfilteredSource.AddInOrder(item, SortCompare);
      else
        _unfilteredSource.Add(item);
    }
  }

  public void RemoveEmptyGroups(CollectionViewGroup<T> group, ISet<CollectionViewGroup<T>>? toReWrap) {
    var removedGroups = new List<CollectionViewGroup<T>>();
    toReWrap ??= new HashSet<CollectionViewGroup<T>>();
    CollectionViewGroup<T>.RemoveEmptyGroups(group, toReWrap, removedGroups);
    if (TopGroup != null && removedGroups.Contains(TopGroup))
      TopGroup = _getGroupParentNotIn(TopGroup, removedGroups);
    if (toReWrap.Count == 0) return;
    foreach (var g in toReWrap) g.ReWrap();
    if (toReWrap.Any(x => x.IsFullyExpanded()))
      ScrollTo(TopGroup ?? Root, TopItem);
  }

  private static CollectionViewGroup<T>? _getGroupParentNotIn(CollectionViewGroup<T>? group, List<CollectionViewGroup<T>> groups) {
    while (group?.Parent is CollectionViewGroup<T> parentGroup && groups.Contains(parentGroup))
      group = parentGroup;

    return group;
  }

  protected override void _onIsVisibleChanged() {
    if (!IsVisible) return;

    var changed = _reGroupPendingItems();

    if (_layoutDirty || changed) {
      _applyLayout();
      _layoutDirty = false;
      ScrollToTopItem();
    }
  }

  public override void SetExpanded(object group) {
    if (group is not CollectionViewGroup<T> g) return;

    _updateRoot(Root, _ => g.SetExpanded<CollectionViewGroup<T>>(g.IsExpanded));
    TopItem = default;
    TopGroup = g;
    ScrollTo(TopGroup, TopItem);
  }

  private async Task _openGroupByDialog(CollectionViewGroup<T>? group, CancellationToken token) {
    if (group != null && await _groupByDialog.Open(group, GetGroupByItems(group.Source)) is { } selectedItems) {
      group.ReGroup(selectedItems);
      _groupByItemsRoots.Add(group);
    }
  }

  internal override void _clearLastSelected() {
    LastSelectedRow = null;
    LastSelectedItem = null;
    OnPropertyChanged(nameof(PositionSlashCount));
  }

  private void _shuffle(CollectionViewGroup<T>? group) {
    group?.Shuffle(Keyboard.IsShiftOn());
    _clearLastSelected();
  }

  private void _sort(CollectionViewGroup<T>? group) {
    group?.Sort(Keyboard.IsShiftOn());
    _clearLastSelected();
  }

  protected override void _onTopTreeItemChanged() {
    base._onTopTreeItemChanged();

    TopItem = default;
    TopGroup = null;

    if (TopTreeItem is CollectionViewGroup<T> group)
      TopGroup = group;
    else if (TopTreeItem is CollectionViewRow<T> row) {
      TopGroup = (CollectionViewGroup<T>)row.Parent!;
      if (row.Leaves.Count > 0)
        TopItem = row.Leaves[0];
    }

    ScrollToolTipContent = _getPositionSlashCount(TopGroup, TopItem);
  }

  private string _getPositionSlashCount(CollectionViewGroup<T>? group, T? item) {
    var totalCount = Root.Source.Count;
    var groupCount = group?.Source.Count ?? 0;
    var position = item == null ? 0 : group?.Source.IndexOf(item) + 1 ?? 0;

    if (position == 0) return totalCount.ToString();
    return totalCount == groupCount
      ? $"{position}/{groupCount}"
      : $"{position}/{groupCount}/{totalCount}";
  }

  public void ScrollTo(CollectionViewGroup<T>? group, T? item, bool exactly = true) {
    if (group == null && item == null) return;

    CollectionViewRow<T>? row = default;

    if (item != null)
      CollectionViewGroup<T>.FindItem(group ?? Root, item, ref group, ref row);

    TopGroup = group;
    TopItem = item;
    ScrollTo(row != null ? row : group ?? Root, exactly);
  }

  public T? SelectFirstItem() {
    if ((Root.GetNextBranchEndOfType() ?? Root) is not { } group) return default;
    if (group.GetItemByIndex(0) is not { } item) return default;
    if (group.GetRowWithItem(item) is not { } row) return default;
    SelectItem(row, item, false, false);
    return item;
  }

  public T? SelectNextItem(bool inGroup, bool first) {
    if (first || LastSelectedItem == null || LastSelectedRow == null) return SelectFirstItem();
    if (LastSelectedRow.Parent is not CollectionViewGroup<T> group) return default;
    var index = group.Source.IndexOf(LastSelectedItem);
    var item = group.GetItemByIndex(index + 1);
    var itemGroup = group;

    if (item == null)
      if (inGroup) item = group.Source[0];
      else {
        itemGroup = group.GetNextBranchEndOfType();
        if (itemGroup != null)
          item = itemGroup.GetItemByIndex(0);
      }

    if (item == null || itemGroup?.GetRowWithItem(item) is not { } row) return default;
    SelectItem(row, item, false, false);
    return item;
  }

  public void SelectNextOrFirstItem(bool inGroup, bool first) {
    var item = SelectNextItem(inGroup, first);
    if (item == null) SelectNextItem(inGroup, true);
  }

  public void SetFilter(ICollectionViewFilter<T>? filter) {
    if (_filter != null)
      _filter.FilterChangedEvent -= _onFilterChanged;

    _filter = filter;

    if (_filter == null) {
      if (_unfilteredSource == null) return;
      Insert([.. _unfilteredSource.Except(Root.Source)]);
      _unfilteredSource = null;
      return;
    }

    _unfilteredSource = [.. Root.Source];
    _filter.FilterChangedEvent += _onFilterChanged;
  }

  private void _onFilterChanged(object? sender, EventArgs e) {
    var filtered = _unfilteredSource!.Where(_filter!.Filter).ToArray();
    var toInsert = filtered.Except(Root.Source).ToArray();
    var toRemove = Root.Source.Except(filtered).ToArray();
    _filterIsChanging = true;
    Insert(toInsert);
    Remove(toRemove);
    _filterIsChanging = false;
    _raiseFilterApplied();
  }

  public IReadOnlyCollection<T> GetUnfilteredItems() =>
    _unfilteredSource ?? Root.Source;

  public override IEnumerable<ITreeItem> GetMenu(object item) {
    if (item is not CollectionViewGroup<T> group) return [];

    var items = new List<ITreeItem>() {
      new MenuItem(OpenGroupByDialogCommand, group),
      new MenuItem(ShuffleCommand, group)
    };

    var sortMenu = new MenuItem(Res.IconSort, _loc.Get(_loc.TxtSortBy));

    foreach (var field in GetSortFields()) {
      var cmd = new RelayCommand<CollectionViewGroup<T>>(
        g => _sortBy(g!, field, g!.CurrentSortOrder),
        g => g != null,
        group.CurrentSortField?.Name == field.Name ? Res.IconSmallDot : null,
        field.Name);

      sortMenu.Add(new MenuItem(cmd, group));
    }

    var sortAscIcon = group.CurrentSortOrder == SortOrder.Ascending ? Res.IconSmallDot : null;
    var sortDescIcon = group.CurrentSortOrder == SortOrder.Descending ? Res.IconSmallDot : null;
    sortMenu.Add(new MenuItemSeparator());
    sortMenu.Add(new MenuItem(SortAscendingCommand, item, sortAscIcon));
    sortMenu.Add(new MenuItem(SortDescendingCommand, item, sortDescIcon));
    items.Add(sortMenu);

    if (ViewModes.Length > 1)
      items.Add(new MenuItem(null, _loc.Get(_loc.TxtViewMode),
        ViewModes.Select(vm => new MenuItem(
          new RelayCommand<ICollectionViewGroup>(g => g?.SetViewMode(vm), g => g != null, null, _viewModeTextMap[vm]), item))));

    return items;
  }

  private void _sortBy(CollectionViewGroup<T> group, SortField<T>? field, SortOrder order) {
    group.SortBy(field, order, Keyboard.IsShiftOn());
    _clearLastSelected();
  }

  public List<T> Sort(List<T> source, SortField<T>? field = null, SortOrder? order = null) {
    field ??= DefaultSortField;
    if (field == null) return source;
    order ??= DefaultSortOrder;

    var cmp = field.Comparer;

    source.Sort((a, b) => {
      var va = field.Selector(a);
      var vb = field.Selector(b);
      int result = cmp != null ? cmp.Compare(va, vb) : va.CompareTo(vb);
      return order == SortOrder.Descending ? -result : result;
    });

    return source;
  }
}