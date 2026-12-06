using MH.UI.Interfaces;
using MH.Utils;
using MH.Utils.BaseClasses;
using MH.Utils.EventsArgs;
using MH.Utils.Localization;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Timer = System.Timers.Timer;

namespace MH.UI.Controls;

public sealed class MediaPlayer : ObservableObject {
  internal static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    private const string _prefix = "MediaPlayer.";
    public const string PlayTypeVideo = _prefix + "PlayType.Video";
    public const string PlayTypeClip = _prefix + "PlayType.Clip";
    public const string PlayTypeClips = _prefix + "PlayType.Clips";
    public const string PlayTypeGroup = _prefix + "PlayType.Group";
    public const string Delete = _prefix + "Delete.cmd";
    public const string Pause = _prefix + "Pause.cmd";
    public const string Play = _prefix + "Play.cmd";
    public const string SeekToEnd = _prefix + "SeekToEnd.cmd";
    public const string SeekToStart = _prefix + "SeekToStart.cmd";
    public const string SetEndMarker = _prefix + "SetEndMarker.cmd";
    public const string SetNewClip = _prefix + "SetNewClip.cmd";
    public const string SetNewImage = _prefix + "SetNewImage.cmd";
    public const string SetStartMarker = _prefix + "SetStartMarker.cmd";
    public const string HintSpeed = _prefix + "Speed.hint";
    public const string HintRepeatForSeconds = _prefix + "RepeatForSeconds.hint";
    public const string HintVolume = _prefix + "Volume.hint";
    public const string HintMute = _prefix + "Mute.hint";
    public const string HintAutoPlay = _prefix + "AutoPlay.hint";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (PlayTypeVideo, "Video"),
        (PlayTypeClip, "Clip"),
        (PlayTypeClips, "Clips"),
        (PlayTypeGroup, "Group"),
        (Delete, "Delete"),
        (Pause, "Pause"),
        (Play, "Play"),
        (SeekToEnd, "Seek to end"),
        (SeekToStart, "Seek to start"),
        (SetEndMarker, "Set end"),
        (SetNewClip, "Create new or close video clip"),
        (SetNewImage, "Create new video image"),
        (SetStartMarker, "Set start"),
        (HintSpeed, "Speed"),
        (HintRepeatForSeconds, "Time in seconds the video clip is repeated for"),
        (HintVolume, "Volume"),
        (HintMute, "Mute"),
        (HintAutoPlay, "Auto play")
      ]) ;
    }

    public static void Register() { }

    public static string Get(string key) =>
      LocalizationManager.Get(_assembly, key);
  }

  private void _localize() {
    PlayTypes = _getPlayTypes();

    DeleteItemCommand.Text = _loc.Get(_loc.Delete);
    PauseCommand.Text = _loc.Get(_loc.Pause);
    PlayCommand.Text = _loc.Get(_loc.Play);
    SeekToEndCommand.Text = _loc.Get(_loc.SeekToEnd);
    SeekToStartCommand.Text = _loc.Get(_loc.SeekToStart);
    SetEndMarkerCommand.Text = _loc.Get(_loc.SetEndMarker);
    SetNewClipCommand.Text = _loc.Get(_loc.SetNewClip);
    SetNewImageCommand.Text = _loc.Get(_loc.SetNewImage);
    SetStartMarkerCommand.Text = _loc.Get(_loc.SetStartMarker);

    OnPropertyChanged(nameof(HintSpeed));
    OnPropertyChanged(nameof(HintRepeatForSeconds));
    OnPropertyChanged(nameof(HintVolume));
    OnPropertyChanged(nameof(HintMute));
    OnPropertyChanged(nameof(HintAutoPlay));
  }

  public enum MediaPlayType { Video, Clip, Clips, Group }
  public enum TimelineShift { Beginning, LargeBack, SmallBack, SmallForward, LargeForward, End }

  private const string _zeroTime = "00:00:00";

  private IUiMediaPlayer? _uiPlayer;
  private readonly Timer _clipTimer;
  private readonly Timer _timelineTimer;
  private KeyValuePair<MediaPlayType, string>[] _playTypes;
  private IVideoItem? _currentItem;
  private MediaPlayType _playType = MediaPlayType.Video;
  private bool _autoPlay = true;
  private bool _isMuted;
  private bool _isPlaying;
  private bool _isTimelineTimerExecuting;
  private bool _wasPlaying;
  private int _clipTimeStart;
  private int _clipTimeEnd;
  private int _repeatCount;
  private int _repeatForSeconds = 3; // 0 => infinity
  private double _speed = 1;
  private double _timelinePosition;
  private double _timelineMaximum;
  private double _timelineSmallChange = 33;
  private double _timelineLargeChange = 1000;
  private double _volume = 0.5;
  private string _source = string.Empty;

  public KeyValuePair<MediaPlayType, string>[] PlayTypes { get => _playTypes; private set { _playTypes = value; OnPropertyChanged(); } }
  public IVideoItem? CurrentItem { get => _currentItem; private set { _currentItem = value; OnPropertyChanged(); } }
  public bool AutoPlay { get => _autoPlay; set { _autoPlay = value; OnPropertyChanged(); } }
  public int RepeatForSeconds { get => _repeatForSeconds; set { _repeatForSeconds = value; OnPropertyChanged(); } }
  public double TimelineSmallChange { get => _timelineSmallChange; set { _timelineSmallChange = value; OnPropertyChanged(); } }
  public double TimelineLargeChange { get => _timelineLargeChange; set { _timelineLargeChange = value; OnPropertyChanged(); } }

  public double Volume {
    get => _volume;
    set {
      _volume = value;
      if (_uiPlayer != null) _uiPlayer.Volume = value;
      OnPropertyChanged();
    }
  }

  public bool IsMuted {
    get => _isMuted;
    set {
      _isMuted = value;
      if (_uiPlayer != null) _uiPlayer.IsMuted = value;
      OnPropertyChanged();
    }
  }

  public string PositionSlashDuration =>
    $"{(string.IsNullOrEmpty(Source)
      ? _zeroTime
      : FormatPosition((int)TimelinePosition))} / {FormatPosition((int)TimelineMaximum)}";

  public double TimelinePosition {
    get => _timelinePosition;
    set {
      _timelinePosition = value;

      if (!_isTimelineTimerExecuting && _uiPlayer != null)
        _uiPlayer.Position = TimeSpan.FromMilliseconds((int)value);

      OnPropertyChanged();
      OnPropertyChanged(nameof(PositionSlashDuration));
    }
  }

  public double TimelineMaximum {
    get => _timelineMaximum;
    private set {
      _timelineMaximum = value;
      OnPropertyChanged();
      OnPropertyChanged(nameof(PositionSlashDuration));
    }
  }

  public string Source {
    get => _source;
    set {
      if (!_setIfVary(ref _source, value)) return;

      IsPlaying = false;
      SetCurrent(null);
      TimelinePosition = 0;
      TimelineMaximum = 0;

      if (_uiPlayer != null)
        _uiPlayer.Source = string.IsNullOrEmpty(_source)
          ? null
          : new(_source);

      _updateSourceRelatedCommands();
      OnPropertyChanged();
    }
  }

  public double Speed {
    get => _speed;
    set {
      _speed = Math.Round(value, 1);
      if (IsPlaying) _startClipTimer();
      if (_uiPlayer != null) _uiPlayer.SpeedRatio = _speed;
      OnPropertyChanged();
    }
  }

  public bool IsPlaying {
    get => _isPlaying;
    set {
      if (!_setIfVary(ref _isPlaying, value)) return;

      if (value) {
        _uiPlayer?.Play();
        _startClipTimer();
        _timelineTimer.Start();
      }
      else {
        _uiPlayer?.Pause();
        _clipTimer.Stop();
        _timelineTimer.Stop();
      }

      OnPropertyChanged();
    }
  }

  public MediaPlayType PlayType {
    get => _playType;
    set {
      _playType = value;
      if (IsPlaying) _startClipTimer();
      OnPropertyChanged();
    }
  }

  public RelayCommand DeleteItemCommand { get; }
  public RelayCommand PauseCommand { get; }
  public RelayCommand PlayCommand { get; }
  public RelayCommand SeekToEndCommand { get; }
  public RelayCommand SeekToStartCommand { get; }
  public RelayCommand SetEndMarkerCommand { get; }
  public RelayCommand SetNewClipCommand { get; }
  public RelayCommand SetNewImageCommand { get; }
  public RelayCommand SetStartMarkerCommand { get; }
  public RelayCommand TimelineShiftBeginningCommand { get; }
  public RelayCommand TimelineShiftEndCommand { get; }
  public RelayCommand TimelineShiftLargeBackCommand { get; }
  public RelayCommand TimelineShiftLargeForwardCommand { get; }
  public RelayCommand TimelineShiftSmallBackCommand { get; }
  public RelayCommand TimelineShiftSmallForwardCommand { get; }
  public RelayCommand TimelineSliderChangeEndedCommand { get; }
  public RelayCommand TimelineSliderChangeStartedCommand { get; }
  public RelayCommand<PropertyChangedEventArgs<double>> TimelineSliderValueChangedCommand { get; }

  public Func<int, IVideoClip?>? GetNewClipFunc { get; set; }
  public Func<int, IVideoImage?>? GetNewImageFunc { get; set; }
  public Action<bool, bool>? SelectNextItemAction { get; set; }
  public Action? OnItemDeleteAction { get; set; }

  public event EventHandler<Tuple<IVideoItem, bool>>? MarkerSetEvent;
  public event EventHandler? MediaOpenedEvent;
  public event EventHandler? MediaEndedEvent;

  public string HintSpeed => _loc.Get(_loc.HintSpeed);
  public string HintRepeatForSeconds => _loc.Get(_loc.HintRepeatForSeconds);
  public string HintVolume => _loc.Get(_loc.HintVolume);
  public string HintMute => _loc.Get(_loc.HintMute);
  public string HintAutoPlay => _loc.Get(_loc.HintAutoPlay);

  public MediaPlayer() {
    _playTypes = _getPlayTypes();
    _clipTimer = new() { Interval = 10 };
    _clipTimer.Elapsed += delegate { _onClipTimer(); };
    _timelineTimer = new() { Interval = 250 };
    _timelineTimer.Elapsed += delegate { _onTimelineTimer(); };

    DeleteItemCommand = new(_deleteItem, () => CurrentItem != null, Res.IconXCross, _loc.Get(_loc.Delete));
    PauseCommand = new(() => IsPlaying = false, Res.IconPause, _loc.Get(_loc.Pause));
    PlayCommand = new(() => IsPlaying = true, _haveSource, Res.IconPlay, _loc.Get(_loc.Play));
    SeekToEndCommand = new(() => _seekTo(false), () => CurrentItem is IVideoClip, Res.IconChevronLeft, _loc.Get(_loc.SeekToEnd));
    SeekToStartCommand = new(() => _seekTo(true), () => CurrentItem != null, Res.IconChevronRight, _loc.Get(_loc.SeekToStart));
    SetEndMarkerCommand = new(() => _setMarker(false), () => CurrentItem is IVideoClip, Res.IconChevronDown, _loc.Get(_loc.SetEndMarker));
    SetNewClipCommand = new(_setNewClip, _haveSource, Res.IconMovieClapper, _loc.Get(_loc.SetNewClip));
    SetNewImageCommand = new(_setNewImage, _haveSource, Res.IconImage, _loc.Get(_loc.SetNewImage));
    SetStartMarkerCommand = new(() => _setMarker(true), () => CurrentItem != null, Res.IconChevronDown, _loc.Get(_loc.SetStartMarker));
    TimelineShiftBeginningCommand = new(() => _shiftTimeline(TimelineShift.Beginning), _haveSource, Res.IconTimelineShiftBeginning);
    TimelineShiftEndCommand = new(() => _shiftTimeline(TimelineShift.End), _haveSource, Res.IconTimelineShiftEnd);
    TimelineShiftLargeBackCommand = new(() => _shiftTimeline(TimelineShift.LargeBack), _haveSource, Res.IconTimelineShiftLargeBack);
    TimelineShiftLargeForwardCommand = new(() => _shiftTimeline(TimelineShift.LargeForward), _haveSource, Res.IconTimelineShiftLargeForward);
    TimelineShiftSmallBackCommand = new(() => _shiftTimeline(TimelineShift.SmallBack), _haveSource, Res.IconTimelineShiftSmallBack);
    TimelineShiftSmallForwardCommand = new(() => _shiftTimeline(TimelineShift.SmallForward), _haveSource, Res.IconTimelineShiftSmallForward);
    TimelineSliderChangeEndedCommand = new(_timelineSliderChangeEnded);
    TimelineSliderChangeStartedCommand = new(_timelineSliderChangeStarted);
    TimelineSliderValueChangedCommand = new(_timelineSliderValueChanged);

    LocalizationManager.LanguageChanged += _localize;
  }

  ~MediaPlayer() {
    _clipTimer.Dispose();
    _timelineTimer.Dispose();
  }

  private void _raiseMarkerSet(Tuple<IVideoItem, bool> args) => MarkerSetEvent?.Invoke(this, args);
  private void _raiseMediaOpened() => MediaOpenedEvent?.Invoke(this, EventArgs.Empty);
  private void _raiseMediaEnded() => MediaEndedEvent?.Invoke(this, EventArgs.Empty);

  private void _timelineSliderValueChanged(PropertyChangedEventArgs<double>? value) {
    if (value != null && !_isTimelineTimerExecuting)
      TimelinePosition = value.NewValue;
  }

  private void _timelineSliderChangeStarted() {
    _wasPlaying = IsPlaying;
    if (_isPlaying)
      IsPlaying = false;
  }

  private void _timelineSliderChangeEnded() {
    if (_wasPlaying)
      IsPlaying = true;
  }

  private void _deleteItem() =>
    OnItemDeleteAction?.Invoke();

  public void OnMediaOpened(int duration) {
    TimelineMaximum = duration > 1000 ? duration : 1000;
    _raiseMediaOpened();

    if (_playType != MediaPlayType.Video)
      SelectNextItemAction?.Invoke(false, true);
  }

  public void OnMediaEnded() {
    // if video doesn't have TimeSpan than is probably less than 1s long
    // and can't be repeated with WPF MediaElement.Stop()/MediaElement.Play()
    if (_uiPlayer != null) _uiPlayer.Position = TimeSpan.FromMilliseconds(1);

    _raiseMediaEnded();
  }

  private void _onClipTimer() {
    Tasks.RunOnUiThread(() => {
      if (_playType == MediaPlayType.Video || _clipTimeEnd <= _clipTimeStart) return;

      switch (_playType) {
        case MediaPlayType.Clip:
          TimelinePosition = _clipTimeStart;
          break;

        case MediaPlayType.Clips:
        case MediaPlayType.Group:
          if (_repeatCount > 0) {
            _repeatCount--;
            TimelinePosition = _clipTimeStart;
          }
          else
            SelectNextItemAction?.Invoke(_playType == MediaPlayType.Group, false);

          break;
      }
    });
  }

  private void _onTimelineTimer() {
    Tasks.RunOnUiThread(() => {
      _isTimelineTimerExecuting = true;
      TimelinePosition = Math.Round(_uiPlayer?.Position.TotalMilliseconds ?? 0);

      // in case when UiMediaPlayer reports wrong video duration OnMediaOpened
      // TODO make it more precise. The true duration is still unknown
      if (_timelinePosition > _timelineMaximum)
        TimelineMaximum = _timelinePosition;

      _isTimelineTimerExecuting = false;
    });
  }

  private void _startClipTimer() {
    _clipTimer.Stop();

    if (_playType == MediaPlayType.Video || _clipTimeEnd <= _clipTimeStart) return;

    var duration = (_clipTimeEnd - _clipTimeStart) / Speed;
    if (duration <= 0) return;

    _repeatCount = _playType is MediaPlayType.Clips or MediaPlayType.Group
      ? (int)Math.Round(_repeatForSeconds / (duration / 1000.0), 0)
      : 0;
    TimelinePosition = _clipTimeStart;
    _clipTimer.Interval = duration;
    _clipTimer.Start();
  }

  public void SetCurrent(IVideoItem? item) {
    CurrentItem = item;
    if (item == null) {
      _clipTimeStart = 0;
      _clipTimeEnd = 0;
      return;
    }

    switch (item) {
      case IVideoClip vc: _setCurrentVideoClip(vc); break;
      case IVideoImage: _setCurrentVideoImage(); break;
    }

    _seekTo(true);
  }

  private void _setCurrentVideoImage() {
    if (!_isPlaying || _playType == MediaPlayType.Video) return;
    IsPlaying = false;
    if (_playType == MediaPlayType.Clip) return;
    Task.Run(() => {
      Thread.Sleep(_repeatForSeconds * 1000);
      Tasks.RunOnUiThread(() => {
        IsPlaying = true;
        SelectNextItemAction?.Invoke(_playType == MediaPlayType.Group, false);
      });
    });
  }

  private void _setCurrentVideoClip(IVideoClip vc) {
    _clipTimeStart = vc.TimeStart;
    _clipTimeEnd = vc.TimeEnd;

    if (_playType != MediaPlayType.Video) {
      Volume = vc.Volume;
      Speed = vc.Speed;
    }

    if (_isPlaying)
      _startClipTimer();
  }

  private void _seekTo(bool start) =>
    TimelinePosition = start ? _currentItem!.TimeStart : ((IVideoClip)_currentItem!).TimeEnd;

  private void _setMarker(bool start) {
    var ms = _getPosition();
    switch (_currentItem) {
      case IVideoClip vc: _setClipMarker(vc, ms, start); break;
      case IVideoImage vi: _setImageMarker(vi, ms); break;
    }
  }

  private void _setClipMarker(IVideoClip vc, int ms, bool start) {
    if (start) {
      vc.TimeStart = ms;
      if (ms > vc.TimeEnd)
        vc.TimeEnd = 0;
    }
    else if (ms < vc.TimeStart) {
      vc.TimeEnd = vc.TimeStart;
      vc.TimeStart = ms;
    }
    else
      vc.TimeEnd = ms;

    vc.Volume = Volume;
    vc.Speed = Speed;

    _clipTimeStart = vc.TimeStart;
    _clipTimeEnd = vc.TimeEnd;

    _raiseMarkerSet(new(vc, start));
  }

  private void _setImageMarker(IVideoItem vi, int ms) {
    vi.TimeStart = ms;
    _raiseMarkerSet(new(vi, false));
  }

  private void _setNewClip() {
    var ms = _getPosition();
    var vc = _currentItem as IVideoClip;
    if (vc?.TimeEnd == 0)
      _setClipMarker(vc, ms, false);
    else {
      vc = GetNewClipFunc?.Invoke(ms);
      if (vc == null) return;
      CurrentItem = vc;
      _setClipMarker(vc, ms, true);
    }
  }

  private void _setNewImage() {
    var ms = _getPosition();
    var vi = GetNewImageFunc?.Invoke(ms);
    if (vi == null) return;
    CurrentItem = vi;
    _setImageMarker(vi, ms);
  }

  private int _getPosition() =>
    (int)Math.Round(_timelinePosition);

  private void _shiftTimeline(TimelineShift mode) =>
    TimelinePosition = mode switch {
      TimelineShift.Beginning => 0,
      TimelineShift.LargeBack => Math.Max(_timelinePosition - _timelineLargeChange, 0),
      TimelineShift.SmallBack => Math.Max(_timelinePosition - _timelineSmallChange, 0),
      TimelineShift.SmallForward => Math.Min(_timelinePosition + _timelineSmallChange, _timelineMaximum),
      TimelineShift.LargeForward => Math.Min(_timelinePosition + _timelineLargeChange, _timelineMaximum),
      TimelineShift.End => _timelineMaximum,
      _ => throw new NotImplementedException()
    };

  public static string FormatPosition(int ms) =>
    TimeSpan.FromMilliseconds(ms).ToString(
      ms >= 60 * 60 * 1000
        ? @"h\:mm\:ss\.fff"
        : @"m\:ss\.fff");

  public static string FormatDuration(int ms) =>
    ms < 0
      ? string.Empty
      : TimeSpan.FromMilliseconds(ms).ToString(
        ms >= 60 * 60 * 1000
          ? @"h\:mm\:ss\.f"
          : ms >= 60 * 1000
            ? @"m\:ss\.f"
            : @"s\.f\s");

  public void SetView(IUiMediaPlayer view) {
    if (_uiPlayer != null) {
      _uiPlayer.Pause();
      _uiPlayer.ViewModel = null;
    }

    _uiPlayer = view;
    view.ViewModel = this;
    view.SpeedRatio = _speed;
    view.Volume = _volume;
    view.IsMuted = _isMuted;
    view.Position = TimeSpan.FromMilliseconds((int)_timelinePosition);
  }

  private bool _haveSource() =>
    !string.IsNullOrEmpty(_source);

  private void _updateSourceRelatedCommands() {
    PlayCommand.RaiseCanExecuteChanged();
    SetNewClipCommand.RaiseCanExecuteChanged();
    SetNewImageCommand.RaiseCanExecuteChanged();
    TimelineShiftBeginningCommand.RaiseCanExecuteChanged();
    TimelineShiftEndCommand.RaiseCanExecuteChanged();
    TimelineShiftLargeBackCommand.RaiseCanExecuteChanged();
    TimelineShiftLargeForwardCommand.RaiseCanExecuteChanged();
    TimelineShiftSmallBackCommand.RaiseCanExecuteChanged();
    TimelineShiftSmallForwardCommand.RaiseCanExecuteChanged();
  }

  private static KeyValuePair<MediaPlayType, string>[] _getPlayTypes() => [
    new(MediaPlayType.Video, _loc.Get(_loc.PlayTypeVideo)),
    new(MediaPlayType.Clip, _loc.Get(_loc.PlayTypeClip)),
    new(MediaPlayType.Clips, _loc.Get(_loc.PlayTypeClips)),
    new(MediaPlayType.Group, _loc.Get(_loc.PlayTypeGroup))
  ];
}