using MH.Utils.BaseClasses;
using MH.Utils.Localization;
using System.Collections.ObjectModel;
using System.Reflection;

namespace MH.UI.ViewModels;
public sealed class LogVM : ObservableObject {
  internal static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    public const string Clear = "Log.Clear.cmd";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (Clear, "Clear")
      ]);
    }

    public static void Register() { }

    public static string Get(string key) =>
      LocalizationManager.Get(_assembly, key);
  }

  private void _localize() {
    ClearCommand.Text = _loc.Get(_loc.Clear);
  }

  public ObservableCollection<LogItem> Items => MH.Utils.Log.Items;
  public RelayCommand ClearCommand { get; }

  public LogVM() {
    ClearCommand = new RelayCommand(Items.Clear, null, _loc.Get(_loc.Clear));
    LocalizationManager.LanguageChanged += _localize;
  }
}