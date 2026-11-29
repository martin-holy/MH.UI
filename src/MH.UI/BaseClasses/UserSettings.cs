using MH.Utils;
using MH.Utils.BaseClasses;
using MH.Utils.Localization;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json.Serialization;

namespace MH.UI.BaseClasses;

public abstract class UserSettings {
  internal static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    public const string Save = "UserSettings.Save.cmd";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (Save, "Save")
      ]);
    }

    public static void Register() { }

    public static string Get(string key) =>
      LocalizationManager.Get(_assembly, key);
  }

  private void _localize() {
    SaveCommand.Text = _loc.Get(_loc.Save);
  }

  private readonly string _filePath;

  [JsonIgnore]
  public bool Modified { get; private set; }
  [JsonIgnore]
  public ListItem[] Groups { get; protected set; } = null!;
  [JsonIgnore]
  public RelayCommand SaveCommand { get; }

  protected UserSettings(string filePath) {
    _filePath = filePath;
    SaveCommand = new(Save, () => Modified, Res.IconSave, _loc.Get(_loc.Save));
    LocalizationManager.LanguageChanged += _localize;
  }

  protected void _watchForChanges() {
    foreach (var item in Groups.Select(x => x.Data).OfType<ObservableObject>())
      item.PropertyChanged += delegate { SetModified(true); };
  }

  public void Save() {
    try {
      File.WriteAllText(_filePath, Serialize());
      SetModified(false);
    }
    catch (Exception ex) {
      Log.Error(ex);
    }
  }

  protected abstract string Serialize();

  public void SetModified(bool value) {
    Modified = value;
    SaveCommand.RaiseCanExecuteChanged();
  }
}