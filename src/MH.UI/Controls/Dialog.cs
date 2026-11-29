using MH.Utils;
using MH.Utils.BaseClasses;
using MH.Utils.Localization;
using System;
using System.Reflection;
using System.Threading.Tasks;

namespace MH.UI.Controls;

public class Dialog(string title, string icon) : ObservableObject {
  internal static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    private const string _prefix = "Dialog.";
    public const string Cancel = _prefix + "Cancel.cmd";
    public const string Close = _prefix + "Close.cmd";
    public const string No = _prefix + "No.cmd";
    public const string Ok = _prefix + "Ok.cmd";
    public const string Yes = _prefix + "Yes.cmd";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (Cancel, "Cancel"),
        (Close, "Close"),
        (No, "No"),
        (Ok, "Ok"),
        (Yes, "Yes")
      ]);
    }

    public static void Register() { }

    public static string Get(string key) =>
      LocalizationManager.Get(_assembly, key);
  }

  private static void _localizeStatic() {
    CancelCommand.Text = _loc.Get(_loc.Cancel);
    CloseCommand.Text = _loc.Get(_loc.Close);
    NoCommand.Text = _loc.Get(_loc.No);
    OkCommand.Text = _loc.Get(_loc.Ok);
    YesCommand.Text = _loc.Get(_loc.Yes);
  }

  private string _title = title;
  private string _icon = icon;
  private int _result = -1;
  private DialogButton[] _buttons = [];
  private static Func<Dialog, int>? _show;
  private static Func<Dialog, Task<int>>? _showAsync;

  public string Title { get => _title; set { _title = value; OnPropertyChanged(); } }
  public string Icon { get => _icon; set { _icon = value; OnPropertyChanged(); } }
  public DialogButton[] Buttons { get => _buttons; set { _buttons = value; OnPropertyChanged(); } }
  public TaskCompletionSource<int> TaskCompletionSource { get; private set; } = null!;

  public int Result {
    get => _result;
    set {
      if (_result == value) return;
      _result = value;
      _ = _handleResultAsync(value).ConfigureAwait(false);
    }
  }

  public static RelayCommand<Dialog> CancelCommand { get; } = new(x => SetResult(x, 0), null, _loc.Get(_loc.Cancel));
  public static RelayCommand<Dialog> CloseCommand { get; } = new(x => SetResult(x, 0), null, _loc.Get(_loc.Close));
  public static RelayCommand<Dialog> NoCommand { get; } = new(x => SetResult(x, 0), null, _loc.Get(_loc.No));
  public static RelayCommand<Dialog> OkCommand { get; } = new(x => SetResult(x, 1), null, _loc.Get(_loc.Ok));
  public static RelayCommand<Dialog> YesCommand { get; } = new(x => SetResult(x, 1), null, _loc.Get(_loc.Yes));

  static Dialog() {
    LocalizationManager.LanguageChanged += _localizeStatic;
  }

  public static void SetResult(Dialog? dialog, int result) {
    if (dialog != null) dialog.Result = result;
  }

  public RelayCommand SetResult(int result, string? icon, string? text) =>
    new(() => Result = result, icon, text);

  protected virtual Task _onResultChanged(int result) => Task.CompletedTask;

  public static int Show(Dialog dialog) {
    if (_show == null) throw new NotImplementedException(nameof(_show));
    dialog._prepare();
    dialog._onBeforeShow();
    return _show(dialog);
  }

  public static void SetShowImplementation(Func<Dialog, int> func) =>
    _show = func;

  public static Task<int> ShowAsync(Dialog dialog) {
    if (_showAsync == null) throw new NotImplementedException(nameof(_showAsync));
    dialog._prepare();
    dialog._onBeforeShow();
    return _showAsync(dialog);
  }

  public static void SetShowAsyncImplementation(Func<Dialog, Task<int>> func) =>
    _showAsync = func;

  protected void _prepare() {
    TaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    _result = -1;
  }

  protected virtual void _onBeforeShow() { }

  private async Task _handleResultAsync(int result) {
    try {
      await _onResultChanged(result);
      TaskCompletionSource.TrySetResult(result);
      await Tasks.RunOnUiThread(() => OnPropertyChanged(nameof(Result)));
    }
    catch (Exception ex) {
      TaskCompletionSource.TrySetException(ex);
      Log.Error(ex);
    }
  }
}