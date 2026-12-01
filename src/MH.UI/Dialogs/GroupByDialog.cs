using MH.UI.Controls;
using MH.UI.Interfaces;
using MH.Utils.Localization;
using MH.Utils.Tree;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;

namespace MH.UI.Dialogs;

public class GroupByDialog : Dialog {
  internal new static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    private const string _prefix = "GroupByDialog.dlg.";
    public const string Title = _prefix + "Title";
    public const string TxtIsGroupBy = _prefix + "txt.IsGroupBy";
    public const string TxtIsThenBy = _prefix + "txt.IsThenBy";
    public const string TxtIsRecursive = _prefix + "txt.IsRecursive";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (Title, "Chose items for grouping"),
        (TxtIsGroupBy, "Is Group By"),
        (TxtIsThenBy, "Group by - Then by"),
        (TxtIsRecursive, "Group recursive")
      ]);
    }

    public static void Register() { }

    public static string Get(string key) =>
      LocalizationManager.Get(_assembly, key);
  }

  private bool _isRecursive;
  private bool _isGroupBy = true;
  private bool _isThenBy;
  private GroupMode _groupMode;

  public TreeView TreeView { get; } = new() { ShowTreeItemSelection = true, MultiSelect = true };
  public bool IsRecursive { get => _isRecursive; set { _isRecursive = value; OnPropertyChanged(); } }
  public bool IsGroupBy { get => _isGroupBy; set { _isGroupBy = value; OnPropertyChanged(); } }
  public bool IsThenBy { get => _isThenBy; set { _isThenBy = value; OnPropertyChanged(); } }
  public GroupMode GroupMode { get => _groupMode; set { _groupMode = value; OnPropertyChanged(); } }

  public string TxtIsGroupBy => _loc.Get(_loc.TxtIsGroupBy);
  public string TxtIsThenBy => _loc.Get(_loc.TxtIsThenBy);
  public string TxtIsRecursive => _loc.Get(_loc.TxtIsRecursive);

  public GroupByDialog() : base(_loc.Get(_loc.Title), Res.IconGroup) {
    Buttons = [
      new(OkCommand, true),
      new(CancelCommand, false, true)
    ];
  }

  public async Task<ICollection<ITreeItem>?> Open(ICollectionViewGroup group, IEnumerable<ITreeItem> items) {
    IsRecursive = group.IsRecursive;
    IsGroupBy = group.IsGroupBy;
    IsThenBy = group.IsThenBy;
    GroupMode = group.IsGroupBy ? GroupMode.GroupBy : GroupMode.ThenBy;
    TreeView.RootHolder.Clear();
    TreeView.SelectedTreeItems.DeselectAll();

    foreach (var item in items)
      TreeView.RootHolder.Add(item);

    if (await ShowAsync(this) != 1) return null;

    if (TreeView.SelectedTreeItems.Items.Count > 0) {
      group.IsRecursive = IsRecursive;

      // TODO use GroupMode prop for WPF as well
      if (System.OperatingSystem.IsAndroid()) {
        group.IsGroupBy = GroupMode is GroupMode.GroupBy or GroupMode.GroupByRecursive;
        group.IsThenBy = GroupMode is GroupMode.ThenBy or GroupMode.ThenByRecursive;
      }
      else {
        group.IsGroupBy = IsGroupBy;
        group.IsThenBy = IsThenBy;
      }
    }

    return TreeView.SelectedTreeItems.Items;
  }
}