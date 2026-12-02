using MH.UI.BaseClasses;
using MH.UI.Controls;
using MH.UI.Dialogs;

namespace MH.UI.Localization;

public static class Registration {
  public static void RegisterAll() {
    CollectionView._loc.Register();
    Dialog._loc.Register();
    GroupByDialog._loc.Register();
    InputDialog._loc.Register();
    MediaPlayer._loc.Register();
    SelectFromListDialog._loc.Register();
    SlidePanel._loc.Register();
    TabControl._loc.Register();
    Tree.TreeCategory._loc.Register();
    UserSettings._loc.Register();
    ViewModels.LogVM._loc.Register();
  }
}