using MH.UI.Controls;
using MH.Utils.BaseClasses;
using MH.Utils.Interfaces;
using MH.Utils.Localization;
using System.Reflection;

namespace MH.UI.Dialogs;

public class SelectFromListDialog : Dialog {
  internal new static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    private const string _prefix = "SelectFromListDialog.";
    public const string Title = _prefix + "dlg.Title";
    public const string Ok = _prefix + "dlg.btn.Ok";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (Title, "Select from list"),
        (Ok, "Ok")
      ]);
    }

    public static void Register() { }

    public static string Get(string key) =>
      LocalizationManager.Get(_assembly, key);
  }

  private IListItem? _selectedItem;

  public IListItem[] Items { get; }
  public IListItem? SelectedItem {
    get => _selectedItem;
    set {
      if (_selectedItem == value) return;
      _selectedItem = value;
      OkCommand.RaiseCanExecuteChanged();
      OnPropertyChanged();
    }
  }

  public new RelayCommand OkCommand { get; }
  public RelayCommand<IListItem> SelectCommand { get; }

  public SelectFromListDialog(IListItem[] items, string icon) : base(_loc.Get(_loc.Title), icon) {
    Items = items;
    OkCommand = new(() => SetResult(this, 1), () => SelectedItem != null, null, _loc.Get(_loc.Ok));
    SelectCommand = new(x => SelectedItem = x);
    Buttons = [
      new(OkCommand, true),
      new(CloseCommand, false, true)
    ];
  }
}