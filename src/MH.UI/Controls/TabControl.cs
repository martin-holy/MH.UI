using MH.Utils.BaseClasses;
using MH.Utils.Interfaces;
using MH.Utils.Localization;
using MH.Utils.Tree;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;

namespace MH.UI.Controls;

public class TabControl : ObservableObject {
  internal static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    public const string CloseTab = "TabControl.CloseTab.cmd";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (CloseTab, "Close")
      ]);
    }

    public static void Register() { }

    public static string Get(string key) =>
      LocalizationManager.Get(_assembly, key);
  }

  private void _localize() {
    CloseTabCommand.Text = _loc.Get(_loc.CloseTab);
  }

  private IListItem? _selected;
  private bool _canCloseTabs;
  private string _noTabsText = string.Empty;

  public ObservableCollection<IListItem> Tabs { get; } = [];
  public TabStrip TabStrip { get; set; }
  public IListItem? Selected { get => _selected; set => _setSelected(value); }
  public bool CanCloseTabs { get => _canCloseTabs; set { _canCloseTabs = value; OnPropertyChanged(); OnPropertyChanged(nameof(Selected.Data)); } }
  public string NoTabsText { get => _noTabsText; set { _noTabsText = value; OnPropertyChanged(); } }

  public RelayCommand<IListItem> SelectTabCommand { get; }
  public RelayCommand<IListItem> CloseTabCommand { get; }

  public event EventHandler<IListItem>? TabActivatedEvent;
  public event EventHandler<IListItem>? TabClosedEvent;

  public TabControl(TabStrip tabStrip) {
    TabStrip = tabStrip;
    SelectTabCommand = new(_setSelected);
    CloseTabCommand = new(Close, Res.IconXCross, _loc.Get(_loc.CloseTab));

    Tabs.CollectionChanged += (_, _) => TabStrip.UpdateMaxTabSize(Tabs.Count);
    LocalizationManager.LanguageChanged += _localize;
  }

  protected void _raiseTabActivated(IListItem tab) => TabActivatedEvent?.Invoke(this, tab);
  protected void _raiseTabClosed(IListItem tab) => TabClosedEvent?.Invoke(this, tab);

  public void Activate(object data) {
    var tab = Tabs.SingleOrDefault(x => ReferenceEquals(data, x.Data));
    if (tab != null) Selected = tab;

    _raiseTabActivated(Selected!);
  }

  public void Activate(string icon, string name, object data) {
    var tab = Tabs.SingleOrDefault(x => ReferenceEquals(data, x.Data));
    if (tab != null)
      Selected = tab;
    else
      Add(icon, name, data);

    _raiseTabActivated(Selected!);
  }

  public void Add(string icon, string name, object data) =>
    Add(new ListItem(icon, name, data));

  public void Add(IListItem tab) {
    Tabs.Add(tab);
    Selected = tab;
  }

  public void Select(object data) {
    var tab = GetTabByData(data);
    if (tab != null)
      Selected = tab;
  }

  public void Close(object data) =>
    Close(GetTabByData(data));

  public void Close(IListItem? tab) {
    if (tab == null || !CanCloseTabs) return;

    if (ReferenceEquals(Selected, tab))
      Selected = Tabs.FirstOrDefault(x => !ReferenceEquals(x, tab));

    Tabs.Remove(tab);
    _raiseTabClosed(tab);
  }

  public IListItem? GetTabByData(object? data) =>
    Tabs.FirstOrDefault(x => ReferenceEquals(x.Data, data));

  public void UpdateMaxTabSize(double? width, double? height) {
    TabStrip.UpdateMaxTabSize(width, height, Tabs.Count);
  }

  private void _setSelected(IListItem? item) {
    if (_selected != null) _selected.IsSelected = false;
    _selected = item;
    if (_selected != null) _selected.IsSelected = true;
    OnPropertyChanged(nameof(Selected));
    OnPropertyChanged(nameof(Selected.Data));
  }

  public virtual IEnumerable<ITreeItem> ItemMenuFactory(object item) =>
    [new MenuItem(CloseTabCommand, item)];
}