using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.IO.Abstractions;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Input;
using ByteSizeLib;
using Tricycle.Disc;
using Tricycle.Globalization;
using Tricycle.IO;
using Tricycle.Media;
using Tricycle.Media.FFmpeg.Encoding;
using Tricycle.Models;
using Tricycle.Models.Config;
using Tricycle.Models.Jobs;
using Tricycle.Models.Media;
using Tricycle.Models.Presets;
using Tricycle.Models.Templates;
using Tricycle.UI.Localization;
using Tricycle.UI.Models;
using Tricycle.Utilities;
using Xamarin.Forms;

namespace Tricycle.UI.ViewModels
{
    public class MainViewModel : ViewModelBase
    {
        #region Constants

        const int DEFAULT_STEP_COUNT = 4;
        const string DEFAULT_EXTENSION = "mp4";
        const string PLAY_IMAGE = "Images/play.png";
        const string STOP_IMAGE = "Images/stop.png";
        static readonly HardwareAcceleration[] HARDWARE_ACCELERATION_ORDER =
        {
            HardwareAcceleration.Auto,
            HardwareAcceleration.None,
            HardwareAcceleration.Nvenc,
            HardwareAcceleration.Qsv,
            HardwareAcceleration.VideoToolbox
        };
        readonly ListItem _originalOption = new ListItem(Strings.Get("SameAsSource"), Guid.NewGuid());
        readonly ListItem _noneOption = new ListItem(Strings.Get("None"), Guid.NewGuid());

        #endregion

        #region Fields

        readonly IFileBrowser _fileBrowser;
        readonly IFolderBrowser _folderBrowser;
        readonly IMediaInspector _mediaInspector;
        readonly IMediaTranscoder _mediaTranscoder;
        readonly ICropDetector _cropDetector;
        readonly IInterlaceDetector _interlaceDetector;
        readonly ITranscodeCalculator _transcodeCalculator;
        readonly IFileSystem _fileSystem;
        readonly IDevice _device;
        readonly IAppManager _appManager;
        readonly IConfigManager<TricycleConfig> _configManager;
        readonly IConfigManager<Dictionary<string, JobTemplate>> _templateManager;
        readonly IConfigManager<JobTemplate> _lastUsedSettingsManager;
        readonly ILanguageService _languageService;
        readonly string _defaultDestinationDirectory;
        readonly IHardwareEncoderDetector _hardwareEncoderDetector;
        readonly IDiscTitleProvider _discTitleProvider;

        bool _isSourceInfoVisible;
        string _sourceDuration;
        string _sourceSize;
        bool _isSourceHdr;
        bool _isSourceHlg;
        bool _isSourceWideGamut;
        bool _hasWideGamutWithoutHdr;
        string _sourceName;
        bool _isVideoConfigEnabled;
        IList<ListItem> _videoFormatOptions;
        ListItem _selectedVideoFormat;
        double _qualityMin = 0;
        double _qualityMax = 1;
        double _quality = 0.5;
        int _qualityStepCount = DEFAULT_STEP_COUNT;
        bool _isBitrateLimitChecked;
        string _maxBitrate = "5000";
        bool _isHdrEnabled;
        bool _isHdrChecked;
        bool _isTonemapChecked;
        IList<ListItem> _hardwareAccelerationOptions;
        ListItem _selectedHardwareAcceleration;
        string _resolvedEncoderText;
        EncoderSupport _encoderSupport;
        IList<ListItem> _presetOptions;
        ListItem _selectedPreset;
        IList<DiscTitle> _discTitles;
        DiscTitle _selectedDiscTitle;
        IList<string> _discTitleChapters;
        string _discTitleDurationText;
        IList<ListItem> _sizeOptions;
        ListItem _selectedSize;
        IList<ListItem> _cropOptions;
        ListItem _selectedCropOption;
        bool _isAutoCropControlVisible;
        bool _isManualCropControlVisible;
        bool _isAutocropEnabled;
        bool _isAutocropChecked;
        IList<ListItem> _aspectRatioOptions;
        ListItem _selectedAspectRatio;
        string _cropTop;
        string _cropBottom;
        string _cropLeft;
        string _cropRight;
        bool _isDenoiseChecked;
        IList<ListItem> _subtitleOptions;
        ListItem _selectedSubtitle;
        bool _isForcedSubtitlesEnabled;
        bool _isForcedSubtitlesChecked;
        IList<AudioOutputViewModel> _audioOutputs = new ObservableCollection<AudioOutputViewModel>();
        bool _isAudioOutputsVisible = true;
        bool _isContainerFormatEnabled;
        IList<ListItem> _containerFormatOptions;
        ListItem _selectedContainerFormat;
        string _destinationName;
        string _startTime;
        string _endTime;
        string _timeRangeError;
        IList<TagViewModel> _tags = new ObservableCollection<TagViewModel>();
        double _progress;
        string _startImageSource = PLAY_IMAGE;
        string _status;
        bool _isSpinnerVisible;

        TricycleConfig _tricycleConfig;
        MediaInfo _sourceInfo;
        CropParameters _cropParameters;
        Dimensions _croppedDimensions;
        bool _isInterlaced;
        string _defaultExtension = DEFAULT_EXTENSION;
        VideoStreamInfo _primaryVideoStream;
        IList<ListItem> _audioFormatOptions;
        IList<ListItem> _audioTrackOptions;
        IDictionary<AudioFormat, IList<ListItem>> _audioMixdownOptionsByFormat;
        volatile bool _isRunning = false;
        bool _isSourceSelectionEnabled = true;
        bool _isDestinationSelectionEnabled = false;
        bool _isStartEnabled = false;
        bool _hasRestoredLastUsedSettings = false;
        IList<ListItem> _sourceOptions;
        ListItem _selectedSourceOption;
        bool _isUpdatingSourceOptions;
        readonly ObservableCollection<QueueItemViewModel> _queueItems = new ObservableCollection<QueueItemViewModel>();
        bool _isQueueRunning;
        bool _isQueueCancelled;
        TaskCompletionSource<bool> _queueJobCompletion;

        #endregion

        #region Constructors

        public MainViewModel(IFileBrowser fileBrowser,
                             IFolderBrowser folderBrowser,
                             IMediaInspector mediaInspector,
                             IMediaTranscoder mediaTranscoder,
                             ICropDetector cropDetector,
                             IInterlaceDetector interlaceDetector,
                             ITranscodeCalculator transcodeCalculator,
                             IFileSystem fileSystem,
                             IDevice device,
                             IAppManager appManager,
                             IConfigManager<TricycleConfig> configManager,
                             IConfigManager<Dictionary<string, JobTemplate>> templateManager,
                             IConfigManager<JobTemplate> lastUsedSettingsManager,
                             ILanguageService languageService,
                             string defaultDestinationDirectory,
                             IHardwareEncoderDetector hardwareEncoderDetector = null,
                             IDiscTitleProvider discTitleProvider = null)
        {
            _fileBrowser = fileBrowser;
            _folderBrowser = folderBrowser;
            _mediaInspector = mediaInspector;
            _mediaTranscoder = mediaTranscoder;
            _cropDetector = cropDetector;
            _interlaceDetector = interlaceDetector;
            _transcodeCalculator = transcodeCalculator;
            _fileSystem = fileSystem;
            _device = device;
            _appManager = appManager;
            _configManager = configManager;
            _tricycleConfig = configManager.Config;
            _templateManager = templateManager;
            _lastUsedSettingsManager = lastUsedSettingsManager;
            _languageService = languageService;
            _defaultDestinationDirectory = defaultDestinationDirectory;
            _hardwareEncoderDetector = hardwareEncoderDetector;
            _discTitleProvider = discTitleProvider;

            _mediaTranscoder.Completed += OnTranscodeCompleted;
            _mediaTranscoder.Failed += OnTranscodeFailed;
            _mediaTranscoder.StatusChanged += OnTranscodeStatusChanged;

            _appManager.FileOpened += async fileName => await OpenSource(fileName);
            _appManager.Quitting += OnAppQuitting;
            _appManager.TemplateSaved += SaveTemplate;
            _appManager.TemplateApplied += ApplyTemplate;

            _configManager.ConfigChanged += async config => await OnConfigChanged(config);

            SourceSelectCommand = new Command(async () => await SelectSource(),
                                              () => _isSourceSelectionEnabled);
            SourceOpenCommand = new Command(async () => await OpenTypedSource());
            FolderSelectCommand = new Command(async () => await SelectFolder());
            DestinationSelectCommand = new Command(async () => await SelectDestination(),
                                                   () => _isDestinationSelectionEnabled);
            StartCommand = new Command(ToggleRunning,
                                       () => _isStartEnabled && !HasTimeRangeError);
            PreviewCommand = new Command(() => _appManager.RaiseModalOpened(Modal.Preview),
                                         () => _isStartEnabled && !_isRunning);
            AddTagCommand = new Command(AddTag);
            AddToQueueCommand = new Command(AddToQueue,
                                            () => _isStartEnabled && !_isRunning && !_isQueueRunning);
            AddAllToQueueCommand = new Command(AddAllToQueue,
                                               () => (SourceOptions?.Count > 1) && !_isRunning && !_isQueueRunning);
            StartQueueCommand = new Command(async () => await StartQueue(),
                                            () => HasPendingQueueItems && !_isQueueRunning);
            ClearQueueCommand = new Command(ClearQueue,
                                            () => !_isQueueRunning && QueueItems.Any(i => i.Status != QueueStatus.Running));
            QueueDiscTitleCommand = new Command(() => QueueDiscTitle(_selectedDiscTitle),
                                                () => _selectedDiscTitle != null);

            ContainerFormatOptions = GetContainerFormatOptions();
            SelectedContainerFormat = ContainerFormatOptions?.FirstOrDefault();

            CropOptions = GetCropOptions();
            SelectedCropOption = CropOptions?.FirstOrDefault();

            HardwareAccelerationOptions = GetHardwareAccelerationOptions(null);
            SelectedHardwareAcceleration = HardwareAccelerationOptions.First(o =>
                object.Equals(o.Value, HardwareAcceleration.Auto));
            PresetOptions = GetPresetOptions();
            SelectedPreset = PresetOptions.FirstOrDefault();
        }

        #endregion

        #region Properties

        public bool IsPageVisible { get; set; }

        public bool IsSourceInfoVisible
        {
            get { return _isSourceInfoVisible; }
            set { SetProperty(ref _isSourceInfoVisible, value); }
        }

        public string SourceDuration
        {
            get { return _sourceDuration; }
            set { SetProperty(ref _sourceDuration, value); }
        }

        public string SourceSize
        {
            get { return _sourceSize; }
            set { SetProperty(ref _sourceSize, value); }
        }

        public bool IsSourceHdr
        {
            get { return _isSourceHdr; }
            set
            {
                SetProperty(ref _isSourceHdr, value);
                RaisePropertyChanged(nameof(IsTonemapEnabled));
            }
        }

        public bool IsSourceHlg
        {
            get { return _isSourceHlg; }
            private set { SetProperty(ref _isSourceHlg, value); }
        }

        public bool IsSourceWideGamut
        {
            get { return _isSourceWideGamut; }
            private set { SetProperty(ref _isSourceWideGamut, value); }
        }

        public bool HasWideGamutWithoutHdr
        {
            get { return _hasWideGamutWithoutHdr; }
            private set
            {
                SetProperty(ref _hasWideGamutWithoutHdr, value);
                RaisePropertyChanged(nameof(HasWideGamutWarning));
                RaisePropertyChanged(nameof(IsTonemapEnabled));
            }
        }

        /// <summary>
        /// Gets whether the source uses a wide colour gamut without HDR metadata.
        /// Such content needs tone mapping to look right as BT.709 SDR.
        /// </summary>
        public bool HasWideGamutWarning => _hasWideGamutWithoutHdr;

        public string SourceName
        {
            get { return _sourceName; }
            set { SetProperty(ref _sourceName, value); }
        }

        public bool IsVideoConfigEnabled
        {
            get { return _isVideoConfigEnabled; }
            set
            {
                SetProperty(ref _isVideoConfigEnabled, value);
                RaisePropertyChanged(nameof(IsHdrEnabled));
                RaisePropertyChanged(nameof(IsAutocropEnabled));
                RaisePropertyChanged(nameof(IsForcedSubtitlesEnabled));
                RaisePropertyChanged(nameof(IsBitrateLimitEntryEnabled));
                RaisePropertyChanged(nameof(IsTonemapEnabled));
            }
        }

        public IList<ListItem> VideoFormatOptions
        {
            get { return _videoFormatOptions; }
            set { SetProperty(ref _videoFormatOptions, value); }
        }

        public ListItem SelectedVideoFormat
        {
            get { return _selectedVideoFormat; }
            set
            {
                SetProperty(ref _selectedVideoFormat, value);

                IsHdrEnabled = IsHdrSupported(_selectedVideoFormat, _primaryVideoStream);
                IsHdrChecked = _isHdrEnabled;
                QualityStepCount = (_selectedVideoFormat != null) && (_tricycleConfig.Video?.Codecs != null) &&
                    _tricycleConfig.Video.Codecs.TryGetValue((VideoFormat)_selectedVideoFormat.Value, out var codec)
                    ? codec.QualitySteps
                    : DEFAULT_STEP_COUNT;

                UpdateHardwareAccelerationOptions();
            }
        }

        public double QualityMin
        {
            get { return _qualityMin; }
            set { SetProperty(ref _qualityMin, value); }
        }

        public double QualityMax
        {
            get { return _qualityMax; }
            set { SetProperty(ref _qualityMax, value); }
        }

        public double Quality
        {
            get { return _quality; }
            set { SetProperty(ref _quality, value); }
        }

        public int QualityStepCount
        {
            get { return _qualityStepCount; }
            set { SetProperty(ref _qualityStepCount, value); }
        }

        public bool IsBitrateLimitChecked
        {
            get { return _isBitrateLimitChecked; }
            set
            {
                SetProperty(ref _isBitrateLimitChecked, value);
                RaisePropertyChanged(nameof(IsBitrateLimitEntryEnabled));
            }
        }

        public bool IsBitrateLimitEntryEnabled => _isBitrateLimitChecked && _isVideoConfigEnabled;

        public string MaxBitrate
        {
            get { return _maxBitrate; }
            set { SetProperty(ref _maxBitrate, value); }
        }

        public bool IsHdrEnabled
        {
            get { return _isHdrEnabled && _isVideoConfigEnabled; }
            set { SetProperty(ref _isHdrEnabled, value); }
        }

        public bool IsHdrChecked
        {
            get { return _isHdrChecked; }
            set
            {
                bool changed = _isHdrChecked != value;

                SetProperty(ref _isHdrChecked, value);

                if (changed && (_primaryVideoStream?.IsHdr == true))
                {
                    IsTonemapChecked = !value;
                }
            }
        }

        /// <summary>
        /// Gets or sets whether the output is tone mapped to BT.709 SDR.
        /// </summary>
        public bool IsTonemapChecked
        {
            get { return _isTonemapChecked; }
            set { SetProperty(ref _isTonemapChecked, value); }
        }

        /// <summary>
        /// Gets whether tone mapping can apply to this source (HDR or wide gamut).
        /// </summary>
        public bool IsTonemapEnabled => _isVideoConfigEnabled && (_isSourceHdr || _hasWideGamutWithoutHdr);

        /// <summary>
        /// Gets the hardware acceleration choices. Unsupported ones are marked in
        /// their name for the current codec.
        /// </summary>
        public IList<ListItem> HardwareAccelerationOptions
        {
            get { return _hardwareAccelerationOptions; }
            private set { SetProperty(ref _hardwareAccelerationOptions, value); }
        }

        public ListItem SelectedHardwareAcceleration
        {
            get { return _selectedHardwareAcceleration; }
            set
            {
                SetProperty(ref _selectedHardwareAcceleration, value);
                UpdateResolvedEncoder();
            }
        }

        /// <summary>
        /// Gets the encoder that will be used for the current codec and hardware
        /// choice (for example <c>Encoder: hevc_nvenc</c>).
        /// </summary>
        public string ResolvedEncoderText
        {
            get { return _resolvedEncoderText; }
            private set
            {
                SetProperty(ref _resolvedEncoderText, value);
                RaisePropertyChanged(nameof(IsResolvedEncoderVisible));
            }
        }

        public bool IsResolvedEncoderVisible => !string.IsNullOrWhiteSpace(_resolvedEncoderText);

        /// <summary>
        /// Gets the content preset choices: None followed by the presets of
        /// <see cref="ContentPresetLibrary.Default"/>.
        /// </summary>
        public IList<ListItem> PresetOptions
        {
            get { return _presetOptions; }
            private set { SetProperty(ref _presetOptions, value); }
        }

        public ListItem SelectedPreset
        {
            get { return _selectedPreset; }
            set
            {
                SetProperty(ref _selectedPreset, value);
                RaisePropertyChanged(nameof(SelectedPresetDescription));
                RaisePropertyChanged(nameof(IsPresetDescriptionVisible));
                RaisePropertyChanged(nameof(IsPresetAudioCopy));
            }
        }

        public string SelectedPresetDescription => GetSelectedContentPreset()?.Description;

        public bool IsPresetDescriptionVisible => !string.IsNullOrWhiteSpace(SelectedPresetDescription);

        /// <summary>
        /// Gets whether the selected preset copies the audio tracks untouched.
        /// </summary>
        public bool IsPresetAudioCopy => GetSelectedContentPreset()?.AudioBehavior == PresetAudioBehavior.Copy;

        public IList<ListItem> SizeOptions
        {
            get { return _sizeOptions; }
            set { SetProperty(ref _sizeOptions, value); }
        }

        public ListItem SelectedSize
        {
            get { return _selectedSize; }
            set { SetProperty(ref _selectedSize, value); }
        }

        public IList<ListItem> CropOptions
        {
            get { return _cropOptions; }
            set { SetProperty(ref _cropOptions, value); }
        }

        public ListItem SelectedCropOption
        {
            get { return _selectedCropOption; }
            set
            {
                SetProperty(ref _selectedCropOption, value);

                IsManualCropControlVisible = object.Equals(_selectedCropOption?.Value, CropOption.Manual);
                IsAutoCropControlVisible = !IsManualCropControlVisible;
            }
        }

        public bool IsAutoCropControlVisible
        {
            get { return _isAutoCropControlVisible; }
            set { SetProperty(ref _isAutoCropControlVisible, value); }
        }

        public bool IsManualCropControlVisible
        {
            get { return _isManualCropControlVisible; }
            set { SetProperty(ref _isManualCropControlVisible, value); }
        }

        public bool IsAutocropEnabled
        {
            get { return _isAutocropEnabled && _isVideoConfigEnabled; }
            set { SetProperty(ref _isAutocropEnabled, value); }
        }

        public bool IsAutocropChecked
        {
            get { return _isAutocropChecked; }
            set
            {
                SetProperty(ref _isAutocropChecked, value);

                PopulateAspectRatioOptions(_primaryVideoStream, _croppedDimensions, _isAutocropChecked);
            }
        }

        public IList<ListItem> AspectRatioOptions
        {
            get { return _aspectRatioOptions; }
            set { SetProperty(ref _aspectRatioOptions, value); }
        }

        public ListItem SelectedAspectRatio
        {
            get { return _selectedAspectRatio; }
            set { SetProperty(ref _selectedAspectRatio, value); }
        }

        public string CropTop
        {
            get { return _cropTop; }
            set { SetProperty(ref _cropTop, value); }
        }

        public string CropBottom
        {
            get { return _cropBottom; }
            set { SetProperty(ref _cropBottom, value); }
        }

        public string CropLeft
        {
            get { return _cropLeft; }
            set { SetProperty(ref _cropLeft, value); }
        }

        public string CropRight
        {
            get { return _cropRight; }
            set { SetProperty(ref _cropRight, value); }
        }

        public bool IsDenoiseChecked
        {
            get { return _isDenoiseChecked; }
            set { SetProperty(ref _isDenoiseChecked, value); }
        }

        public IList<ListItem> SubtitleOptions
        {
            get { return _subtitleOptions; }
            set { SetProperty(ref _subtitleOptions, value); }
        }

        public ListItem SelectedSubtitle
        {
            get { return _selectedSubtitle; }
            set
            {
                SetProperty(ref _selectedSubtitle, value);

                IsForcedSubtitlesEnabled = value != _noneOption;
            }
        }

        public bool IsForcedSubtitlesEnabled
        {
            get { return _isForcedSubtitlesEnabled && _isVideoConfigEnabled; }
            set { SetProperty(ref _isForcedSubtitlesEnabled, value); }
        }

        public bool IsForcedSubtitlesChecked
        {
            get { return _isForcedSubtitlesChecked; }
            set { SetProperty(ref _isForcedSubtitlesChecked, value); }
        }

        public IList<AudioOutputViewModel> AudioOutputs
        {
            get { return _audioOutputs; }
            set { SetProperty(ref _audioOutputs, value); }
        }

        public bool IsAudioOutputsVisible
        {
            get { return _isAudioOutputsVisible; }
            set { SetProperty(ref _isAudioOutputsVisible, value); }
        }

        public bool IsContainerFormatEnabled
        {
            get { return _isContainerFormatEnabled; }
            set { SetProperty(ref _isContainerFormatEnabled, value); }
        }

        public IList<ListItem> ContainerFormatOptions
        {
            get { return _containerFormatOptions; }
            set { SetProperty(ref _containerFormatOptions, value); }
        }

        public ListItem SelectedContainerFormat
        {
            get { return _selectedContainerFormat; }
            set
            {
                var containerFormat = (ContainerFormat)value.Value;

                if (HasUnsupportedAudioOutputs(containerFormat))
                {
                    var formatName = GetContainerFormatName(containerFormat);
                    var message = Strings.Format("UnsupportedAudioMessage", formatName, Environment.NewLine);

                    if (_appManager.Confirm(Strings.Get("UnsupportedAudio"), message))
                    {
                        RemoveUnsupportedAudioOutputs(containerFormat);
                    }
                    else
                    {
                        _device.BeginInvokeOnMainThread(() =>
                            SetProperty(ref _selectedContainerFormat, _selectedContainerFormat));
                        return;
                    }
                }

                SetProperty(ref _selectedContainerFormat, value);

                _defaultExtension = GetDefaultExtension(containerFormat);

                if (!string.IsNullOrWhiteSpace(DestinationName))
                {
                    var destination = Path.ChangeExtension(DestinationName, _defaultExtension);
                    DestinationName = GetAvailableDestinationName(destination);
                }

                if (_primaryVideoStream != null)
                {
                    RefreshAudioOptions(_sourceInfo, containerFormat);
                }
            }
        }

        public string DestinationName
        {
            get { return _destinationName; }
            set { SetProperty(ref _destinationName, value); }
        }

        public string StartTime
        {
            get { return _startTime; }
            set
            {
                SetProperty(ref _startTime, value);
                ValidateTimeRange();
            }
        }

        public string EndTime
        {
            get { return _endTime; }
            set
            {
                SetProperty(ref _endTime, value);
                ValidateTimeRange();
            }
        }

        public string TimeRangeError
        {
            get { return _timeRangeError; }
            private set
            {
                SetProperty(ref _timeRangeError, value);
                RaisePropertyChanged(nameof(HasTimeRangeError));
            }
        }

        public bool HasTimeRangeError => !string.IsNullOrEmpty(_timeRangeError);

        public IList<TagViewModel> Tags
        {
            get { return _tags; }
            set { SetProperty(ref _tags, value); }
        }

        public bool IsSpinnerVisible
        {
            get { return _isSpinnerVisible; }
            set { SetProperty(ref _isSpinnerVisible, value); }
        }

        public string Status
        {
            get { return _status; }
            set { SetProperty(ref _status, value); }
        }

        public double Progress
        {
            get { return _progress; }
            set { SetProperty(ref _progress, value); }
        }

        public string StartImageSource
        {
            get { return _startImageSource; }
            set { SetProperty(ref _startImageSource, value); }
        }

        public ICommand SourceSelectCommand { get; }

        public ICommand SourceOpenCommand { get; }

        public ICommand FolderSelectCommand { get; }

        public ICommand DestinationSelectCommand { get; }

        public ICommand PreviewCommand { get; }

        public ICommand StartCommand { get; }

        public ICommand AddTagCommand { get; }

        public ICommand AddToQueueCommand { get; }

        public ICommand AddAllToQueueCommand { get; }

        public ICommand StartQueueCommand { get; }

        public ICommand ClearQueueCommand { get; }

        /// <summary>
        /// Gets the media files found for the current folder or pattern.
        /// </summary>
        public IList<ListItem> SourceOptions
        {
            get => _sourceOptions;
            private set
            {
                SetProperty(ref _sourceOptions, value);
                RaisePropertyChanged(nameof(IsSourceOptionsVisible));
            }
        }

        /// <summary>
        /// Gets or sets the source selected from <see cref="SourceOptions"/>.
        /// Changing the selection opens the file.
        /// </summary>
        public ListItem SelectedSourceOption
        {
            get => _selectedSourceOption;
            set
            {
                if (object.Equals(_selectedSourceOption, value))
                {
                    return;
                }

                _selectedSourceOption = value;
                RaisePropertyChanged();

                if (!_isUpdatingSourceOptions && value?.Value is string fileName)
                {
                    _appManager.RaiseFileOpened(fileName);
                }
            }
        }

        public bool IsSourceOptionsVisible => _sourceOptions?.Count > 1;

        /// <summary>
        /// Gets the titles found when the source is a DVD or Blu-ray folder.
        /// </summary>
        public IList<DiscTitle> DiscTitles
        {
            get { return _discTitles; }
            private set
            {
                SetProperty(ref _discTitles, value);
                RaisePropertyChanged(nameof(HasDiscTitles));
                RaisePropertyChanged(nameof(IsDiscPanelVisible));
            }
        }

        public bool HasDiscTitles => _discTitles?.Count > 0;

        public bool IsDiscPanelVisible => HasDiscTitles;

        /// <summary>
        /// Gets or sets the selected disc title. Selecting a title shows its
        /// chapters and queues each of its files.
        /// </summary>
        public DiscTitle SelectedDiscTitle
        {
            get { return _selectedDiscTitle; }
            set
            {
                if (object.Equals(_selectedDiscTitle, value))
                {
                    return;
                }

                _selectedDiscTitle = value;
                RaisePropertyChanged();
                UpdateDiscTitleDetails();
                QueueDiscTitle(value);
                ((Command)QueueDiscTitleCommand).ChangeCanExecute();
            }
        }

        public IList<string> DiscTitleChapters
        {
            get { return _discTitleChapters; }
            private set { SetProperty(ref _discTitleChapters, value); }
        }

        public string DiscTitleDurationText
        {
            get { return _discTitleDurationText; }
            private set { SetProperty(ref _discTitleDurationText, value); }
        }

        public ICommand QueueDiscTitleCommand { get; }

        /// <summary>
        /// Gets the jobs in the queue. The queue is in-memory only.
        /// </summary>
        public ObservableCollection<QueueItemViewModel> QueueItems => _queueItems;

        public bool IsQueueRunning
        {
            get => _isQueueRunning;
            private set
            {
                SetProperty(ref _isQueueRunning, value);
                UpdateQueueCommands();
            }
        }

        bool HasPendingQueueItems => _queueItems.Any(i => i.Status == QueueStatus.Pending);

        #endregion

        #region Methods

        #region Public

        public TranscodeJob GetTranscodeJob()
        {
            return _isStartEnabled && !HasTimeRangeError ? CreateJob() : null;
        }

        #endregion

        #region Command Actions

        async Task SelectSource()
        {
            var result = await _fileBrowser.BrowseToOpen();

            if (result.Confirmed)
            {
                ClearSourceOptions();
                _appManager.RaiseFileOpened(result.FileName);
            }
        }

        async Task SelectFolder()
        {
            var result = await _folderBrowser.Browse(GetCurrentSourceDirectory());

            if (result.Confirmed)
            {
                LoadSourceOptions(result.FolderName);
            }
        }

        Task OpenTypedSource()
        {
            string source = SourceExpander.Normalize(SourceName);

            if (string.IsNullOrEmpty(source))
            {
                return Task.CompletedTask;
            }

            if (!SourceExpander.IsPattern(source) && _fileSystem.File.Exists(source))
            {
                ClearSourceOptions();
                _appManager.RaiseFileOpened(source);
                return Task.CompletedTask;
            }

            LoadSourceOptions(source);

            return Task.CompletedTask;
        }

        void LoadSourceOptions(string source)
        {
            if (TryOpenDiscSource(source))
            {
                return;
            }

            var files = SourceExpander.Expand(source, _fileSystem);

            if (files.Count == 0)
            {
                ClearSourceOptions();
                _appManager.Alert(Strings.Get("NoMediaFiles"),
                                  Strings.Get("NoMediaFilesMessage"),
                                  Severity.Warning);
                return;
            }

            _isUpdatingSourceOptions = true;

            try
            {
                SourceOptions = files.Select(f => new ListItem(Path.GetFileName(f), f)).ToList();
                SelectedSourceOption = SourceOptions.FirstOrDefault();
            }
            finally
            {
                _isUpdatingSourceOptions = false;
            }

            UpdateQueueCommands();

            // Keep the primary file flowing through the existing probe/settings path.
            _appManager.RaiseFileOpened(files[0]);
        }

        void ClearSourceOptions()
        {
            if ((_sourceOptions == null) && (_selectedSourceOption == null))
            {
                return;
            }

            _isUpdatingSourceOptions = true;

            try
            {
                SourceOptions = null;
                _selectedSourceOption = null;
                RaisePropertyChanged(nameof(SelectedSourceOption));
            }
            finally
            {
                _isUpdatingSourceOptions = false;
            }

            UpdateQueueCommands();
        }

        string GetCurrentSourceDirectory()
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(SourceName) && _fileSystem.File.Exists(SourceName))
                {
                    return Path.GetDirectoryName(SourceName);
                }
            }
            catch (ArgumentException)
            {
                Trace.WriteLine("The current source name is not a valid path.");
            }

            return null;
        }

        async Task SelectDestination()
        {
            string directory = _defaultDestinationDirectory;
            string fileName = null;

            if (!string.IsNullOrWhiteSpace(DestinationName))
            {
                directory = Path.GetDirectoryName(DestinationName);
                fileName = Path.GetFileName(DestinationName);
            }

            var result = await _fileBrowser.BrowseToSave(directory, fileName);

            if (result.Confirmed)
            {
                if (_configManager.Config.DestinationDirectoryMode == AutomationMode.Auto)
                {
                    try
                    {
                        _configManager.Config.DestinationDirectory = Path.GetDirectoryName(result.FileName);
                        _configManager.Save();
                    }
                    catch (ArgumentException ex)
                    {
                        Trace.WriteLine(ex.Message);
                        Debug.WriteLine(ex.StackTrace);
                    }
                }
                
                DestinationName = result.FileName;
            }
        }

        void ToggleRunning()
        {
            if (_isRunning)
            {
                ConfirmStopTranscode();
            }
            else
            {
                StartTranscode();
            }
        }

        #endregion

        #region Helpers

        void ProcessConfig(TricycleConfig config)
        {
            _defaultExtension = GetDefaultExtension((ContainerFormat)SelectedContainerFormat.Value);

            ProcessVideoCodecs(config.Video?.Codecs);
            ProcessAudioCodecs(config.Audio?.Codecs);
        }

        void ProcessVideoCodecs(IDictionary<VideoFormat, VideoCodec> codecs)
        {
            var formatOptions = new List<ListItem>();
            int? qualitySteps = null;

            foreach (var codec in codecs ?? Enumerable.Empty<KeyValuePair<VideoFormat, VideoCodec>>())
            {
                VideoFormat format = codec.Key;
                string name = GetVideoFormatName(format);

                if (name == null)
                {
                    continue;
                }

                var formatOption = new ListItem(name, format);

                if (!formatOptions.Contains(formatOption))
                {
                    formatOptions.Add(formatOption);

                    if (!qualitySteps.HasValue)
                    {
                        qualitySteps = codec.Value.QualitySteps;
                    }
                }
            }

            VideoFormatOptions = formatOptions;
            SelectedVideoFormat = formatOptions.FirstOrDefault();
            QualityStepCount = qualitySteps ?? DEFAULT_STEP_COUNT;
        }

        string GetVideoFormatName(VideoFormat format)
        {
            switch (format)
            {
                case VideoFormat.Avc:
                    return "AVC";
                case VideoFormat.Hevc:
                    return "HEVC";
                default:
                    return null;
            }
        }

        IList<ListItem> GetContainerFormatOptions()
        {
            return Enum.GetValues(typeof(ContainerFormat)).Cast<ContainerFormat>().Select(f =>
            {
                var name = GetContainerFormatName(f);

                if (name != null)
                {
                    return new ListItem(name, f);
                }
                else
                {
                    return new ListItem(string.Empty);
                }
            }).ToArray();
        }

        string GetContainerFormatName(ContainerFormat format)
        {
            switch (format)
            {
                case ContainerFormat.Mkv:
                    return "MKV";
                case ContainerFormat.Mp4:
                    return "MP4";
                default:
                    return null;
            }
        }

        IList<ListItem> GetCropOptions()
        {
            return Enum.GetValues(typeof(CropOption))
                       .Cast<CropOption>()
                       .Select(o => new ListItem(o == CropOption.Manual ? Strings.Get("Manual") : Strings.Get("Auto"), o))
                       .ToArray();
        }

        void ProcessAudioCodecs(IDictionary<AudioFormat, AudioCodec> codecs)
        {
            _audioFormatOptions = new List<ListItem>();
            _audioMixdownOptionsByFormat = new Dictionary<AudioFormat, IList<ListItem>>();

            if (codecs?.Any() != true)
            {
                return;
            }

            foreach (var codec in codecs)
            {
                AudioFormat format = codec.Key;
                string name = AudioUtility.GetFormatName(format);

                if (name == null)
                {
                    continue;
                }

                var formatOption = new ListItem(name, format);
                IList<ListItem> mixdownOptions = GetAudioMixdownOptions(codec.Value.Presets);

                if (!_audioFormatOptions.Contains(formatOption) && (mixdownOptions?.Any() == true))
                {
                    _audioFormatOptions.Add(formatOption);
                    _audioMixdownOptionsByFormat[format] = mixdownOptions;
                }
            }
        }

        IList<ListItem> GetAudioMixdownOptions(IList<AudioPreset> presets)
        {
            return presets?.Select(p => new ListItem(AudioUtility.GetMixdownName(p.Mixdown), p.Mixdown)).ToArray();
        }

        VideoStreamInfo GetPrimaryVideoStream(IList<StreamInfo> streams)
        {
            return streams?.OfType<VideoStreamInfo>()
                           .FirstOrDefault();
        }

        async Task OpenSource(string fileName)
        {
            if (TryOpenDiscSource(fileName))
            {
                return;
            }

            ClearDiscTitles();

            Command startCommand = (Command)StartCommand;
            Command previewCommand = (Command)PreviewCommand;

            _isStartEnabled = false;
            IsSpinnerVisible = true;
            Status = Strings.Get("ScanningSource");

            _appManager.RaiseBusy();
            EnableControls(false);
            startCommand.ChangeCanExecute();
            previewCommand.ChangeCanExecute();

            SourceName = fileName;
            _sourceInfo = await _mediaInspector.Inspect(fileName);

            if (_sourceInfo != null)
            {
                _primaryVideoStream = GetPrimaryVideoStream(_sourceInfo.Streams);

                if (_primaryVideoStream == null)
                {
                    Trace.WriteLine("No valid video streams were found in the source.");
                }
            }
            else
            {
                Trace.WriteLine("No source info was provided by the media inspector.");
                _primaryVideoStream = null;
            }

            bool isValid = false;

            if (_primaryVideoStream != null)
            {
                _cropParameters = await _cropDetector.Detect(_sourceInfo);
                _croppedDimensions = GetCroppedDimensions(_primaryVideoStream.Dimensions,
                                                          _primaryVideoStream.StorageDimensions,
                                                          _cropParameters);
                _isInterlaced = await _interlaceDetector.Detect(_sourceInfo);

                if (_hardwareEncoderDetector != null)
                {
                    _encoderSupport = await _hardwareEncoderDetector.DetectAsync();
                    UpdateHardwareAccelerationOptions();
                }

                ProcessConfig(_tricycleConfig);
                IsContainerFormatEnabled = true;
                DestinationName = GetDefaultDestinationName(_sourceInfo, _defaultExtension);
                isValid = true;
            }
            else
            {
                _sourceInfo = null;
                _cropParameters = null;
                _croppedDimensions = new Dimensions();
                _isInterlaced = false;
                IsContainerFormatEnabled = false;
                DestinationName = null;
            }

            DisplaySourceInfo(_sourceInfo, _primaryVideoStream, _isInterlaced);
            ValidateTimeRange();
            PopulateVideoOptions(_primaryVideoStream, _croppedDimensions);
            SelectRecommendedPreset(_sourceInfo);
            PopulateSubtitleOptions(_sourceInfo);
            IsVideoConfigEnabled = _sourceInfo != null;
            IsAudioOutputsVisible = false;
            PopulateAudioOptions(_sourceInfo, (ContainerFormat)SelectedContainerFormat.Value);
            IsAudioOutputsVisible = true;
            UpdateManualCropCoordinates(_primaryVideoStream?.Dimensions,
                                        _primaryVideoStream?.StorageDimensions,
                                        _cropParameters);

            IsSpinnerVisible = false;
            Status = string.Empty;

            if (isValid)
            {
                EnableControls(true);

                _isStartEnabled = _videoFormatOptions?.Any() == true;

                RestoreLastUsedSettings();
            }
            else
            {
                _appManager.Alert(Strings.Get("InvalidSource"),
                                  Strings.Get("InvalidSourceMessage"),
                                  Severity.Warning);

                _isSourceSelectionEnabled = true;
                _isStartEnabled = false;

                ((Command)SourceSelectCommand).ChangeCanExecute();
            }

            startCommand.ChangeCanExecute();
            previewCommand.ChangeCanExecute();
            UpdateQueueCommands();
            _appManager.RaiseReady();
            _appManager.RaiseSourceSelected(isValid);
        }

        void DisplaySourceInfo(MediaInfo sourceInfo, VideoStreamInfo videoStream, bool isInterlaced)
        {
            if (sourceInfo != null)
            {
                TimeSpan duration = _sourceInfo.Duration;

                SourceDuration = string.Format("{0:00}:{1:00}:{2:00}",
                    duration.Hours, duration.Minutes, duration.Seconds);
                SourceSize = GetSizeName(videoStream.Dimensions, isInterlaced);
                IsSourceHdr = videoStream?.IsHdr == true;
                IsSourceInfoVisible = true;
            }
            else
            {
                IsSourceInfoVisible = false;
            }
        }

        string GetSizeName(Dimensions dimensions, bool isInterlaced)
        {
            if ((dimensions.Width >= 3840) || (dimensions.Height >= 2160))
            {
                return "4K";
            }

            string suffix = isInterlaced ? "i" : "p";

            if ((dimensions.Width >= 1920) || (dimensions.Height >= 1080))
            {
                return $"1080{suffix}";
            }

            if ((dimensions.Width >= 1280) || (dimensions.Height >= 720))
            {
                return $"720{suffix}";
            }

            if ((dimensions.Width >= 853) || (dimensions.Height >= 480))
            {
                return $"480{suffix}";
            }

            return $"{dimensions.Height}{suffix}";
        }

        void PopulateVideoOptions(VideoStreamInfo videoStream, Dimensions croppedDimensions)
        {
            if (videoStream != null)
            {
                IsHdrEnabled = videoStream.IsHdr;
                IsHdrChecked = _isHdrEnabled;
                SizeOptions = GetSizeOptions(videoStream.Dimensions);
                SelectedSize = SizeOptions?.FirstOrDefault();
                IsAutocropEnabled = HasBars(videoStream.Dimensions, croppedDimensions);
                IsAutocropChecked = _isAutocropEnabled;

                if (IsHdrChecked)
                {
                    SelectedVideoFormat =
                        _videoFormatOptions?.FirstOrDefault(f => VideoUtility.SupportsHdr((VideoFormat)f.Value));
                }
            }
            else
            {
                IsHdrEnabled = false;
                IsHdrChecked = false;
                SizeOptions = null;
                SelectedSize = null;
                IsAutocropEnabled = false;
                IsAutocropChecked = false;
            }

            UpdateSourceColor(videoStream);

            // Wide gamut content without HDR metadata is tone mapped by default so
            // it does not look washed out as BT.709 SDR.
            IsTonemapChecked = (IsSourceHdr && !IsHdrChecked) || HasWideGamutWithoutHdr;

            PopulateAspectRatioOptions(videoStream, croppedDimensions, IsAutocropChecked);
        }

        void UpdateSourceColor(VideoStreamInfo videoStream)
        {
            IsSourceHlg = videoStream?.Color?.IsHlgTransfer() == true;
            IsSourceWideGamut = videoStream?.IsWideColorGamut == true;
            HasWideGamutWithoutHdr = videoStream?.HasWideGamutWithoutHdr == true;
        }

        bool IsHdrSupported(ListItem selectedFormat, VideoStreamInfo videoStream)
        {
            return (selectedFormat != null) &&
                VideoUtility.SupportsHdr((VideoFormat)selectedFormat.Value) &&
                (videoStream?.IsHdr == true);
        }

        IList<ListItem> GetSizeOptions(Dimensions sourceDimensions)
        {
            IList<ListItem> result =
                _tricycleConfig.Video?.SizePresets?.Where(s => s.Value.Height <= sourceDimensions.Height ||
                                                               s.Value.Width <= sourceDimensions.Width)
                                                   .OrderByDescending(s => s.Value.Width * s.Value.Height)
                                                   .Select(s => new ListItem(s.Key, s.Value))
                                                   .ToList() ?? new List<ListItem>();

            result.Insert(0, _originalOption);

            return result;
        }

        void PopulateAspectRatioOptions(VideoStreamInfo videoStream, Dimensions croppedDimensions, bool autoCrop)
        {
            Dimensions? sourceDimensions = videoStream?.Dimensions;

            if (sourceDimensions.HasValue)
            {
                AspectRatioOptions = GetAspectRatioOptions(autoCrop ? croppedDimensions : sourceDimensions.Value);
                SelectedAspectRatio = AspectRatioOptions?.FirstOrDefault();
            }
            else
            {
                AspectRatioOptions = null;
                SelectedAspectRatio = null;
            }
        }

        IList<ListItem> GetAspectRatioOptions(Dimensions dimensions)
        {
            double aspectRatio = VideoUtility.GetAspectRatio(dimensions);

            IList<ListItem> result =
                _tricycleConfig.Video?.AspectRatioPresets?.Where(p => VideoUtility.GetAspectRatio(p.Value) <= aspectRatio)
                                                          .OrderByDescending(p => VideoUtility.GetAspectRatio(p.Value))
                                                          .Select(s => new ListItem(s.Key, s.Value))
                                                          .ToList() ?? new List<ListItem>();

            result.Insert(0, _originalOption);

            return result;
        }

        bool HasBars(Dimensions dimensions, Dimensions croppedDimensions)
        {
            return !dimensions.Equals(croppedDimensions);
        }

        Dimensions GetCroppedDimensions(Dimensions dimensions, Dimensions storageDimensions, CropParameters cropParameters)
        {
            if (cropParameters == null)
            {
                return dimensions;
            }

            var sampleAspectRatio = VideoUtility.GetSampleAspectRatio(dimensions, storageDimensions);
            var width = (int)Math.Round(cropParameters.Size.Width * sampleAspectRatio);

            return new Dimensions(width, cropParameters.Size.Height);
        }

        void UpdateManualCropCoordinates(Dimensions? sourceDimensions,
                                         Dimensions? storageDimensions,
                                         CropParameters cropParameters)
        {
            if (sourceDimensions.HasValue && storageDimensions.HasValue && (cropParameters != null))
            {
                var sampleAspectRatio = VideoUtility.GetSampleAspectRatio(sourceDimensions.Value,
                                                                          storageDimensions.Value);

                CropTop = cropParameters.Start.Y.ToString();
                CropBottom = (storageDimensions.Value.Height
                              - cropParameters.Size.Height
                              - cropParameters.Start.Y).ToString();
                CropLeft =  (cropParameters.Start.X * sampleAspectRatio).ToString("0");
                CropRight = ((storageDimensions.Value.Width - cropParameters.Size.Width - cropParameters.Start.X)
                             * sampleAspectRatio).ToString("0");
            }
            else
            {
                CropTop = "0";
                CropBottom = "0";
                CropLeft = "0";
                CropRight = "0";
            }
        }

        void PopulateSubtitleOptions(MediaInfo sourceInfo)
        {
            SubtitleOptions = GetSubtitleOptions(sourceInfo);

            SelectSubtitleDefaults();
        }

        IList<ListItem> GetSubtitleOptions(MediaInfo sourceInfo)
        {
            int i = 1;

            IList<ListItem> result = sourceInfo?.Streams?.Where(s => s.StreamType == StreamType.Subtitle)
                                                         .Select(s => new ListItem(GetSubtitleName(s, i++), s))
                                                         .ToList() ?? new List<ListItem>();

            result.Insert(0, _noneOption);

            return result;
        }

        string GetSubtitleName(StreamInfo stream, int index)
        {
            if (string.IsNullOrWhiteSpace(stream.Language))
            {
                return index.ToString();
            }

            return $"{index}: {GetLanguageName(stream.Language)}";
        }

        string GetLanguageName(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                return string.Empty;
            }

            return _languageService.Find(code)?.Name ?? code;
        }

        void SelectSubtitleDefaults()
        {
            SelectedSubtitle = SubtitleOptions?.FirstOrDefault();
            IsForcedSubtitlesChecked = SubtitleOptions?.Count() > 1 && _tricycleConfig.ForcedSubtitlesOnly;
        }

        void PopulateAudioOptions(MediaInfo sourceInfo, ContainerFormat containerFormat)
        {
            ClearAudioOutputs();

            _audioTrackOptions = GetAudioTrackOptions(sourceInfo?.Streams, containerFormat);

            if (_audioTrackOptions.Count < 2) //only none
            {
                return;
            }

            var audioOutput = CreateAudioOutput();

            AudioOutputs.Add(audioOutput);

            if (_audioTrackOptions.Count > 1)
            {
                //select the first audio track (that is not none)
                audioOutput.SelectedTrack = _audioTrackOptions[1];
            }
        }

        void RefreshAudioOptions(MediaInfo sourceInfo, ContainerFormat containerFormat)
        {
            _audioTrackOptions = GetAudioTrackOptions(sourceInfo?.Streams, containerFormat);

            foreach (var output in AudioOutputs)
            {
                output.TrackOptions = _audioTrackOptions;

                if (output.SelectedTrack != _noneOption)
                {
                    var stream = (AudioStreamInfo)output.SelectedTrack.Value;
                    var format = (AudioFormat)output.SelectedFormat.Value;

                    output.FormatOptions = GetAudioFormatOptions(stream, containerFormat).ToArray();
                    output.MixdownOptions = GetAudioMixdownOptions(stream, format, containerFormat).ToArray();
                }
            }
        }

        void ClearAudioOutputs()
        {
            for (int i = AudioOutputs.Count - 1; i >= 0; i--)
            {
                var audioOutput = AudioOutputs[i];

                UnsubscribeFromAudioOutputEvents(audioOutput);

                AudioOutputs.RemoveAt(i);
            }
        }

        IList<ListItem> GetAudioTrackOptions(IList<StreamInfo> sourceStreams, ContainerFormat containerFormat)
        {
            int index = 1;
            IList<ListItem> result = sourceStreams?.OfType<AudioStreamInfo>()
                                                   .Where(s => IsAudioTrackSupported(s, containerFormat))
                                                   .Select(s => new ListItem(GetAudioTrackName(s, index++), s))
                                                   .ToList() ?? new List<ListItem>();

            result.Insert(0, _noneOption);

            return result;
        }

        bool IsAudioTrackSupported(AudioStreamInfo audioStream, ContainerFormat containerFormat)
        {
            return !string.IsNullOrWhiteSpace(audioStream.FormatName) &&
                (audioStream.ChannelCount > 0) &&
                (CanAudioBePassedThru(audioStream, containerFormat)
                 || GetAudioFormatOptions(audioStream, containerFormat).Any());
        }

        bool CanAudioBePassedThru(AudioStreamInfo audioStream, ContainerFormat containerFormat)
        {
            return _tricycleConfig.Audio?.PassthruMatchingTracks == true &&
                audioStream.Format.HasValue &&
                AudioUtility.IsSupportedByContainer(containerFormat, audioStream.Format.Value) &&
                AudioUtility.GetMixdown(audioStream.ChannelCount).HasValue;
        }

        string GetAudioTrackName(AudioStreamInfo audioStream, int index)
        {
            string mixdown = "Mono";

            if (audioStream.ChannelCount > 7)
            {
                mixdown = "7.1";
            }
            else if (audioStream.ChannelCount > 5)
            {
                mixdown = "5.1";
            }
            else if (audioStream.ChannelCount > 1)
            {
                mixdown = "Stereo";
            }

            string format = audioStream.FormatName;

            if (audioStream.Format.HasValue)
            {
                format = AudioUtility.GetFormatName(audioStream.Format.Value);
            }
            else if (Regex.IsMatch(audioStream.FormatName, @"truehd", RegexOptions.IgnoreCase))
            {
                format = "Dolby TrueHD";
            }
            else if (!string.IsNullOrWhiteSpace(audioStream.ProfileName))
            {
                if (Regex.IsMatch(audioStream.ProfileName, format, RegexOptions.IgnoreCase))
                {
                    format = audioStream.ProfileName;
                }
                else
                {
                    format += $" {audioStream.ProfileName}";
                }
            }

            string result = $"{index}: {format} {mixdown}";
            string language = GetLanguageName(audioStream.Language);

            if (!string.IsNullOrWhiteSpace(language))
            {
                result += $" ({language})";
            }

            return result;
        }

        string GetDefaultExtension(ContainerFormat format)
        {
            string result = DEFAULT_EXTENSION;

            if ((_tricycleConfig.DefaultFileExtensions != null) &&
                _tricycleConfig.DefaultFileExtensions.TryGetValue(format, out var extension))
            {
                result = extension;
            }

            return result;
        }

        string GetDefaultDestinationName(MediaInfo sourceInfo, string extension)
        {
            string fileName = "movie";

            if (!string.IsNullOrWhiteSpace(sourceInfo.FileName))
            {
                fileName = Path.GetFileNameWithoutExtension(sourceInfo.FileName);
            }

            string directory = _configManager.Config.DestinationDirectory;

            if (!string.IsNullOrWhiteSpace(directory))
            {
                try
                {
                    Path.Combine(directory, fileName);
                }
                catch (ArgumentException ex)
                {
                    Trace.WriteLine(ex.Message);
                    Debug.WriteLine(ex.StackTrace);

                    directory = null;
                }
            }

            if (string.IsNullOrWhiteSpace(directory))
            {
                directory = _defaultDestinationDirectory;
            }

            return GetAvailableDestinationName(Path.Combine(directory, $"{fileName}.{extension}"));
        }

        string GetAvailableDestinationName(string preferredFileName)
        {
            var directory = Path.GetDirectoryName(preferredFileName);
            var fileName = Path.GetFileNameWithoutExtension(preferredFileName);
            var extension = Path.GetExtension(preferredFileName);
            int count = 1;

            string result;
            do
            {
                string number = count > 1 ? $" {count}" : string.Empty;
                result = Path.Combine(directory, $"{fileName}{number}{extension}");
                count++;
            } while (_fileSystem.File.Exists(result));

            return result;
        }

        AudioOutputViewModel CreateAudioOutput()
        {
            var result = new AudioOutputViewModel()
            {
                TrackOptions = _audioTrackOptions,
                SelectedTrack = _audioTrackOptions.FirstOrDefault(),
            };

            result.TrackSelected += OnAudioTrackSelected;
            result.FormatSelected += OnAudioFormatSelected;

            return result;
        }

        IEnumerable<ListItem> GetAudioFormatOptions(AudioStreamInfo stream, ContainerFormat containerFormat)
        {
            var result = _audioFormatOptions ?? new List<ListItem>();

            if (CanAudioBePassedThru(stream, containerFormat))
            {
                var option = new ListItem(AudioUtility.GetFormatName(stream.Format.Value), stream.Format.Value);

                if (!result.Contains(option))
                {
                    result.Add(option);
                }
            }

            return result.Where(f => GetAudioMixdownOptions(stream, (AudioFormat)f.Value, containerFormat).Any())
                         .OrderBy(o => o.Name);
        }

        IEnumerable<ListItem> GetAudioMixdownOptions(AudioStreamInfo stream,
                                                     AudioFormat format,
                                                     ContainerFormat containerFormat)
        {
            IList<ListItem> result = null;

            if (_audioMixdownOptionsByFormat.TryGetValue(format, out var allOptions))
            {
                result = allOptions.Where(o => AudioUtility.GetChannelCount((AudioMixdown)o.Value) <= stream.ChannelCount)
                                   .ToList();
            }
            else
            {
                result = new List<ListItem>();
            }

            if (stream.Format == format && CanAudioBePassedThru(stream, containerFormat))
            {
                var mixdown = AudioUtility.GetMixdown(stream.ChannelCount);

                if (mixdown.HasValue)
                {
                    var option = new ListItem(AudioUtility.GetMixdownName(mixdown.Value), mixdown.Value);

                    if (!result.Contains(option))
                    {
                        result.Add(option);
                    }
                }
            }

            return result.OrderByDescending(o => o.Value);
        }

        bool HasUnsupportedAudioOutputs(ContainerFormat containerFormat)
        {
            if (AudioOutputs?.Any() == false)
            {
                return false;
            }

            foreach (var output in AudioOutputs)
            {
                if (output.SelectedTrack == _noneOption)
                {
                    continue;
                }

                var audioFormat = (AudioFormat)output.SelectedFormat.Value;

                if (!AudioUtility.IsSupportedByContainer(containerFormat, audioFormat))
                {
                    return true;
                }
            }

            return false;
        }

        void RemoveUnsupportedAudioOutputs(ContainerFormat containerFormat)
        {
            if (AudioOutputs?.Any() == false)
            {
                return;
            }

            for (int i = AudioOutputs.Count - 1; i >= 0; i--)
            {
                var output = AudioOutputs[i];

                if (output.SelectedTrack == _noneOption)
                {
                    continue;
                }

                var audioFormat = (AudioFormat)output.SelectedFormat.Value;

                if (!AudioUtility.IsSupportedByContainer(containerFormat, audioFormat))
                {
                    AudioOutputs.RemoveAt(i);
                }
            }
        }

        void UnsubscribeFromAudioOutputEvents(AudioOutputViewModel audioOutput)
        {
            audioOutput.FormatSelected -= OnAudioFormatSelected;
            audioOutput.TrackSelected -= OnAudioTrackSelected;
        }

        void AddToQueue()
        {
            AddQueueItem(SourceName, DestinationName, TryGetCurrentSettings());
        }

        void AddAllToQueue()
        {
            if ((SourceOptions == null) || (SourceOptions.Count < 2))
            {
                return;
            }

            var settings = TryGetCurrentSettings();

            foreach (var option in SourceOptions)
            {
                if (!(option.Value is string sourceName))
                {
                    continue;
                }

                string destinationName =
                    object.Equals(option, SelectedSourceOption) && !string.IsNullOrWhiteSpace(DestinationName)
                        ? DestinationName
                        : GetDefaultDestinationName(sourceName);

                AddQueueItem(sourceName, destinationName, settings);
            }
        }

        JobTemplate TryGetCurrentSettings()
        {
            if ((_sourceInfo == null) || (_primaryVideoStream == null))
            {
                return null;
            }

            try
            {
                return GetLastUsedSettings();
            }
            catch (Exception ex)
            {
                Trace.WriteLine($"Failed to capture the current settings: {ex.Message}");
                Debug.WriteLine(ex.StackTrace);

                return null;
            }
        }

        string GetDefaultDestinationName(string sourceFileName)
        {
            string fileName = Path.GetFileNameWithoutExtension(sourceFileName);
            string directory = _configManager.Config.DestinationDirectory;

            if (string.IsNullOrWhiteSpace(directory))
            {
                directory = _defaultDestinationDirectory;
            }

            try
            {
                return GetAvailableDestinationName(Path.Combine(directory, $"{fileName}.{_defaultExtension}"));
            }
            catch (ArgumentException ex)
            {
                Trace.WriteLine(ex.Message);

                return GetAvailableDestinationName(Path.Combine(_defaultDestinationDirectory,
                                                                $"{fileName}.{_defaultExtension}"));
            }
        }

        void AddQueueItem(string sourceName, string destinationName, JobTemplate settings, string label = null)
        {
            if (string.IsNullOrWhiteSpace(sourceName))
            {
                return;
            }

            var item = new QueueItemViewModel(sourceName, destinationName, settings, label);

            item.Removed += OnQueueItemRemoved;
            _queueItems.Add(item);
            UpdateQueueCommands();
        }

        void OnQueueItemRemoved(QueueItemViewModel item)
        {
            if ((item == null) || (item.Status == QueueStatus.Running))
            {
                return;
            }

            item.Removed -= OnQueueItemRemoved;
            _queueItems.Remove(item);
            UpdateQueueCommands();
        }

        void ClearQueue()
        {
            if (_isQueueRunning)
            {
                return;
            }

            foreach (var item in _queueItems.ToList())
            {
                item.Removed -= OnQueueItemRemoved;
            }

            _queueItems.Clear();
            UpdateQueueCommands();
        }

        async Task StartQueue()
        {
            if (_isQueueRunning || _isRunning)
            {
                return;
            }

            _isQueueCancelled = false;
            IsQueueRunning = true;

            try
            {
                while (!_isQueueCancelled)
                {
                    var item = _queueItems.FirstOrDefault(i => i.Status == QueueStatus.Pending);

                    if (item == null)
                    {
                        break;
                    }

                    await ProcessQueueItem(item);
                }
            }
            finally
            {
                _queueJobCompletion = null;
                IsQueueRunning = false;
            }
        }

        async Task ProcessQueueItem(QueueItemViewModel item)
        {
            SetQueueItemStatus(item, QueueStatus.Running);

            try
            {
                await OpenSource(item.SourceName);

                if ((_sourceInfo == null) || (_primaryVideoStream == null))
                {
                    SetQueueItemStatus(item, QueueStatus.Failed);
                    return;
                }

                if (item.Settings != null)
                {
                    try
                    {
                        ApplyTemplate(item.Settings);
                    }
                    catch (Exception ex)
                    {
                        Trace.WriteLine($"Failed to apply the queued settings: {ex.Message}");
                        Debug.WriteLine(ex.StackTrace);
                    }
                }

                if (!string.IsNullOrWhiteSpace(item.DestinationName))
                {
                    DestinationName = GetAvailableDestinationName(item.DestinationName);
                }

                _queueJobCompletion = new TaskCompletionSource<bool>();

                StartTranscode();

                if (!_isRunning)
                {
                    _queueJobCompletion = null;
                    SetQueueItemStatus(item, QueueStatus.Failed);
                    return;
                }

                bool succeeded = await _queueJobCompletion.Task;

                SetQueueItemStatus(item, succeeded ? QueueStatus.Completed : QueueStatus.Failed);
            }
            finally
            {
                _queueJobCompletion = null;
            }
        }

        void SetQueueItemStatus(QueueItemViewModel item, QueueStatus status)
        {
            // Queue items are observed by the UI, so update them on the main thread.
            _device.BeginInvokeOnMainThread(() =>
            {
                item.Status = status;
                UpdateQueueCommands();
            });
        }

        void UpdateQueueCommands()
        {
            (AddToQueueCommand as Command)?.ChangeCanExecute();
            (AddAllToQueueCommand as Command)?.ChangeCanExecute();
            (StartQueueCommand as Command)?.ChangeCanExecute();
            (ClearQueueCommand as Command)?.ChangeCanExecute();
        }

        void StartTranscode()
        {
            IsSpinnerVisible = true;
            Status = Strings.Get("Transcoding");

            var job = CreateJob();
            bool success = false;

            try
            {
                _mediaTranscoder.Start(job);

                _isRunning = true;
                StartImageSource = STOP_IMAGE;

                _appManager.RaiseBusy();
                EnableControls(false);
                ((Command)PreviewCommand).ChangeCanExecute();

                success = true;
                SaveLastUsedSettings();
            }
            catch (ArgumentException ex)
            {
                Trace.WriteLine(ex.Message);
                Debug.WriteLine(ex.StackTrace);
            }
            catch (NotSupportedException ex)
            {
                Trace.WriteLine(ex.Message);
                Debug.WriteLine(ex.StackTrace);
            }
            catch (InvalidOperationException ex)
            {
                Trace.WriteLine(ex.Message);
                Debug.WriteLine(ex.StackTrace);
            }


            if (!success)
            {
                _appManager.Alert(Strings.Get("JobError"),
                                  Strings.Get("JobStartErrorMessage"),
                                  Severity.Error);
                IsSpinnerVisible = false;
                Status = string.Empty;
            }
        }

        bool ConfirmStopTranscode()
        {
            if (_appManager.Confirm(Strings.Get("StopTranscode"), Strings.Get("StopTranscodeMessage")))
            {
                StopTranscode();
                return true;
            }

            return false;
        }

        void StopTranscode()
        {
            bool success = false;

            try
            {
                _mediaTranscoder.Stop();
                ResetJobState();
                DeleteDestination();

                success = true;
            }
            catch (ArgumentException ex)
            {
                Trace.WriteLine(ex.Message);
                Debug.WriteLine(ex.StackTrace);
            }
            catch (NotSupportedException ex)
            {
                Trace.WriteLine(ex.Message);
                Debug.WriteLine(ex.StackTrace);
            }
            catch (InvalidOperationException ex)
            {
                Trace.WriteLine(ex.Message);
                Debug.WriteLine(ex.StackTrace);
            }

            if (!success)
            {
                _appManager.Alert(Strings.Get("JobError"),
                                  Strings.Get("JobStopErrorMessage"),
                                  Severity.Error);
            }
            else if (_queueJobCompletion != null)
            {
                // Stopping a queued job also stops the rest of the queue.
                _isQueueCancelled = true;
                _queueJobCompletion.TrySetResult(false);
            }
        }

        void ResetJobState()
        {
            _isRunning = false;
            StartImageSource = PLAY_IMAGE;

            ResetProgress();
            EnableControls(true);
            ((Command)PreviewCommand).ChangeCanExecute();
            _appManager.RaiseReady();
        }

        void ResetProgress()
        {
            IsSpinnerVisible = false;
            Progress = 0;
            Status = string.Empty;
        }

        void DeleteDestination()
        {
            if (!_tricycleConfig.DeleteIncompleteFiles)
            {
                return;
            }

            try
            {
                if (_fileSystem.File.Exists(DestinationName))
                {
                    _fileSystem.File.Delete(DestinationName);
                }
            }
            catch (ArgumentException ex)
            {
                Trace.WriteLine(ex.Message);
                Debug.WriteLine(ex.StackTrace);
            }
            catch (NotSupportedException ex)
            {
                Trace.WriteLine(ex.Message);
                Debug.WriteLine(ex.StackTrace);
            }
            catch (IOException ex)
            {
                Trace.WriteLine(ex.Message);
                Debug.WriteLine(ex.StackTrace);
            }
            catch (UnauthorizedAccessException ex)
            {
                Trace.WriteLine(ex.Message);
                Debug.WriteLine(ex.StackTrace);
            }
        }

        TranscodeJob CreateJob()
        {
            var format = (ContainerFormat)SelectedContainerFormat.Value;

            var result = new TranscodeJob()
            {
                SourceInfo = _sourceInfo,
                OutputFileName = DestinationName,
                Format = format,
                StartTime = GetStartTime(),
                EndTime = GetEndTime(),
                Streams = GetOutputStreams(),
                Metadata = GetMetadata(format)
            };

            switch(GetSubtitles(format))
            {
                case HardSubtitlesConfig hardSubtitles:
                    result.HardSubtitles = hardSubtitles;
                    break;
                case OutputStream subtitleStream:
                    result.Streams.Add(subtitleStream);
                    break;
            }

            return result;
        }

        IList<OutputStream> GetOutputStreams()
        {
            var result = GetAudioOutputStreams();
            
            result.Insert(0, GetVideoOutput());

            return result;
        }

        VideoOutputStream GetVideoOutput()
        {
            var format = (VideoFormat)SelectedVideoFormat.Value;
            var codec = _tricycleConfig.Video?.Codecs?.GetValueOrDefault(format);
            int divisor = 8;

            if (_tricycleConfig.Video?.SizeDivisor > 0)
            {
                divisor = _tricycleConfig.Video.SizeDivisor;
            }

            CropParameters cropParameters = GetJobCropParameters(divisor);

            return new VideoOutputStream()
            {
                SourceStreamIndex = _primaryVideoStream.Index,
                Format = format,
                Quality = CalculateQuality(codec, (decimal)Quality),
                MaxBitrate = GetMaxBitrate(),
                CropParameters = cropParameters,
                ScaledDimensions = GetScaledDimensions(cropParameters, divisor),
                DynamicRange = IsHdrChecked ? DynamicRange.High : DynamicRange.Standard,
                CopyHdrMetadata = IsHdrChecked,
                Deinterlace = GetDeinterlaceFlag(_isInterlaced),
                Denoise = IsDenoiseChecked,
                Tonemap = IsTonemapChecked,
                HardwareAcceleration = GetSelectedHardwareAcceleration(),
                Preset = GetSelectedContentPreset(),
                Tag = codec?.Tag
            };
        }

        int? GetMaxBitrate()
        {
            if (IsBitrateLimitChecked &&
                int.TryParse(MaxBitrate, out var result) &&
                (result > 0))
            {
                return result;
            }

            return null;
        }

        decimal CalculateQuality(VideoCodec codec, decimal quality)
        {
            decimal result = 20;

            if (codec != null)
            {
                decimal min = codec.QualityRange.Min ?? 22;
                decimal max = codec.QualityRange.Max ?? 18;

                result = (max - min) * quality + min;
            }

            return result;
        }

        CropParameters GetJobCropParameters(int divisor)
        {
            double? aspectRatio = null;
            CropParameters cropParameters = null;

            if (object.Equals(SelectedCropOption?.Value, CropOption.Manual))
            {
                var sampleAspectRatio = VideoUtility.GetSampleAspectRatio(_primaryVideoStream.Dimensions,
                                                                          _primaryVideoStream.StorageDimensions);
                int value;
                var top = int.TryParse(CropTop, out value) ? value : 0;
                var bottom = int.TryParse(CropBottom, out value) ? value : 0;
                var left = int.TryParse(CropLeft, out value) ? (int)Math.Round(value / sampleAspectRatio) : 0;
                var right = int.TryParse(CropRight, out value) ? (int)Math.Round(value / sampleAspectRatio) : 0;

                cropParameters = new CropParameters()
                {
                    Start = new Coordinate<int>(left, top),
                    Size = new Dimensions(_primaryVideoStream.StorageDimensions.Width - left - right,
                                          _primaryVideoStream.StorageDimensions.Height - top - bottom)
                };
            }
            else
            {
                if (SelectedAspectRatio != _originalOption)
                {
                    aspectRatio = VideoUtility.GetAspectRatio((Dimensions)SelectedAspectRatio.Value);
                }

                if (IsAutocropChecked)
                {
                    cropParameters = _cropParameters;
                }
            }

            if (!aspectRatio.HasValue && (cropParameters == null))
            {
                return null;
            }

            return _transcodeCalculator.CalculateCropParameters(_primaryVideoStream.Dimensions,
                                                                _primaryVideoStream.StorageDimensions,
                                                                cropParameters,
                                                                aspectRatio,
                                                                divisor);
        }

        Dimensions? GetScaledDimensions(CropParameters cropParameters, int divisor)
        {
            if ((SelectedSize == _originalOption) &&
                _primaryVideoStream.Dimensions.Equals(_primaryVideoStream.StorageDimensions))
            {
                return null;
            }

            var sourceDimensions = _primaryVideoStream.Dimensions;

            if (cropParameters != null)
            {
                var sampleAspectRatio =
                    VideoUtility.GetSampleAspectRatio(_primaryVideoStream.Dimensions, _primaryVideoStream.StorageDimensions);
                var width = (int)Math.Round(cropParameters.Size.Width * sampleAspectRatio);

                sourceDimensions = new Dimensions(width, cropParameters.Size.Height);
            }

            var targetDimensions = SelectedSize == _originalOption ? sourceDimensions : (Dimensions)SelectedSize.Value;

            return _transcodeCalculator.CalculateScaledDimensions(sourceDimensions, targetDimensions, divisor);
        }

        object GetSubtitles(ContainerFormat containerFormat)
        {
            if (SelectedSubtitle == _noneOption)
            {
                return null;
            }

            var stream = (SubtitleStreamInfo)SelectedSubtitle?.Value;

            if (_tricycleConfig.PreferSoftSubtitles)
            {
                if (stream.Format.HasValue && SubtitleUtility.IsSupportedByContainer(containerFormat, stream.Format.Value))
                {
                    return new OutputStream()
                    {
                        SourceStreamIndex = stream.Index
                    };
                }
                else
                {
                    var subtitleFormat = SubtitleUtility.GetPreferredFormat(containerFormat, stream.SubtitleType);

                    if (subtitleFormat.HasValue)
                    {
                        return new SubtitleOutputStream(subtitleFormat.Value)
                        {
                            SourceStreamIndex = stream.Index
                        };
                    }
                }
            }

            return new HardSubtitlesConfig()
            {
                SourceStreamIndex = ((StreamInfo)SelectedSubtitle?.Value).Index,
                ForcedOnly = IsForcedSubtitlesChecked
            };
        }

        bool GetDeinterlaceFlag(bool isInterlaced)
        {
            switch (_tricycleConfig.Video?.Deinterlace)
            {
                case SmartSwitchOption.Off:
                    return false;
                case SmartSwitchOption.On:
                    return true;
                case SmartSwitchOption.Auto:
                default:
                    return isInterlaced;
            }
        }

        IList<OutputStream> GetAudioOutputStreams()
        {
            IList<OutputStream> result = new List<OutputStream>();

            if (AudioOutputs?.Any() != true)
            {
                return result;
            }

            for (int i = 0; i < AudioOutputs.Count; i++)
            {
                var viewModel = AudioOutputs[i];
                AudioStreamInfo sourceStream = GetStream(viewModel);

                if (sourceStream == null)
                {
                    continue;
                }

                var audioOutput = Map(viewModel);
                OutputStream output;

                if ((_tricycleConfig.Audio?.PassthruMatchingTracks == true) &&
                    Match(sourceStream, audioOutput))
                {
                    output = new OutputStream()
                    {
                        SourceStreamIndex = audioOutput.SourceStreamIndex
                    };
                }
                else
                {
                    output = audioOutput;
                }

                var codec = _tricycleConfig.Audio?.Codecs?.GetValueOrDefault(audioOutput.Format);

                output.Tag = codec?.Tag;
                output.IsDefault = i == 0;

                result.Add(output);
            }

            return result;
        }

        AudioStreamInfo GetStream(AudioOutputViewModel viewModel)
        {
            return viewModel.SelectedTrack.Value as AudioStreamInfo;
        }

        AudioOutputStream Map(AudioOutputViewModel viewModel)
        {
            var result = new AudioOutputStream()
            {
                SourceStreamIndex = GetStream(viewModel).Index,
                Format = (AudioFormat)viewModel.SelectedFormat.Value,
                Mixdown = (AudioMixdown)viewModel.SelectedMixdown.Value,
                Metadata = new Dictionary<string, string>()
                {
                    { "title", viewModel.SelectedMixdown.ToString() }
                }
            };

            AudioCodec codec = null;

            _tricycleConfig.Audio?.Codecs?.TryGetValue(result.Format, out codec);

            AudioPreset preset = codec?.Presets.FirstOrDefault(p => p.Mixdown == result.Mixdown);

            if (preset != null)
            {
                result.Quality = preset.Quality;
            }

            return result;
        }

        bool Match(AudioStreamInfo sourceStream, AudioOutputStream outputStream)
        {
            return outputStream.Format == sourceStream.Format &&
                AudioUtility.GetChannelCount(outputStream.Mixdown ?? AudioMixdown.Mono) == sourceStream.ChannelCount;
        }

        void ValidateTimeRange()
        {
            TimeRangeError = TimeRangeUtility.Validate(StartTime,
                                                       EndTime,
                                                       _sourceInfo?.Duration ?? TimeSpan.Zero,
                                                       out _,
                                                       out _);

            ((Command)StartCommand)?.ChangeCanExecute();
        }

        TimeSpan? GetStartTime()
        {
            TimeRangeUtility.TryParseTimestamp(StartTime, out var result);

            return result;
        }

        TimeSpan? GetEndTime()
        {
            TimeRangeUtility.TryParseTimestamp(EndTime, out var result);

            return result;
        }

        void AddTag()
        {
            var tag = new TagViewModel();

            tag.Removed += OnTagRemoved;
            Tags.Add(tag);
        }

        void OnTagRemoved(TagViewModel tag)
        {
            tag.Removed -= OnTagRemoved;
            Tags.Remove(tag);
        }

        void ApplyTags(IDictionary<string, string> tags)
        {
            ClearTags();

            if (tags == null)
            {
                return;
            }

            foreach (var pair in tags)
            {
                var tag = new TagViewModel(pair.Key, pair.Value);

                tag.Removed += OnTagRemoved;
                Tags.Add(tag);
            }
        }

        void ClearTags()
        {
            foreach (var tag in Tags?.ToList() ?? new List<TagViewModel>())
            {
                tag.Removed -= OnTagRemoved;
                Tags.Remove(tag);
            }
        }

        IDictionary<string, string> GetTags()
        {
            var result = new Dictionary<string, string>();

            foreach (var tag in Tags ?? Enumerable.Empty<TagViewModel>())
            {
                string key = tag.Key?.Trim();

                if (string.IsNullOrEmpty(key))
                {
                    continue;
                }

                result[key] = tag.Value?.Trim() ?? string.Empty;
            }

            return result.Any() ? result : null;
        }

        IDictionary<string, string> GetMetadata(ContainerFormat format)
        {
            var result = new Dictionary<string, string>();

            foreach (var pair in GetTags() ?? new Dictionary<string, string>())
            {
                result[pair.Key] = pair.Value;
            }

            string encoderKey = format == ContainerFormat.Mkv ? "encoder" : "encoding_tool";

            if (!result.ContainsKey(encoderKey))
            {
                result[encoderKey] = $"{AppState.AppName} {AppState.AppVersion}";
            }

            return result;
        }

        void RestoreLastUsedSettings()
        {
            if (_hasRestoredLastUsedSettings)
            {
                return;
            }

            _hasRestoredLastUsedSettings = true;

            var settings = _lastUsedSettingsManager?.Config;

            if (settings?.Video == null)
            {
                return;
            }

            try
            {
                ApplyTemplate(settings);
            }
            catch (Exception ex)
            {
                Trace.WriteLine($"Failed to restore the last-used settings: {ex.Message}");
                Debug.WriteLine(ex.StackTrace);
            }
        }

        void SaveLastUsedSettings()
        {
            if ((_sourceInfo == null) || (_primaryVideoStream == null) || (_lastUsedSettingsManager == null))
            {
                return;
            }

            try
            {
                _lastUsedSettingsManager.Config = GetLastUsedSettings();
                _lastUsedSettingsManager.Save();
            }
            catch (Exception ex)
            {
                Trace.WriteLine($"Failed to save the last-used settings: {ex.Message}");
                Debug.WriteLine(ex.StackTrace);
            }
        }

        JobTemplate GetLastUsedSettings()
        {
            return new JobTemplate()
            {
                Format = (ContainerFormat)SelectedContainerFormat.Value,
                StartTime = GetStartTime(),
                EndTime = GetEndTime(),
                Tags = GetTags(),
                Video = GetVideoTemplate(),
                Subtitles = GetSubtitleTemplate(),
                AudioTracks = GetAudioTemplates()
            };
        }

        SubtitleTemplate GetSubtitleTemplate()
        {
            if ((SelectedSubtitle == null) || (SelectedSubtitle == _noneOption))
            {
                return new SubtitleTemplate();
            }

            return new SubtitleTemplate()
            {
                ForcedOnly = IsForcedSubtitlesChecked,
                Language = (SelectedSubtitle.Value as StreamInfo)?.Language
            };
        }

        void SaveTemplate(string name)
        {
            var template = new JobTemplate()
            {
                Format = (ContainerFormat)SelectedContainerFormat.Value,
                StartTime = GetStartTime(),
                EndTime = GetEndTime(),
                Tags = GetTags(),
                Video = GetVideoTemplate(),
                AudioTracks = GetAudioTemplates()
            };

            if (SelectedSubtitle != _noneOption)
            {
                var subtitleStream = (StreamInfo)SelectedSubtitle.Value;

                template.Subtitles = new SubtitleTemplate()
                {
                    ForcedOnly = IsForcedSubtitlesChecked,
                    Language = subtitleStream.Language
                };
            }

            var templates = new Dictionary<string, JobTemplate>(_templateManager.Config); // clone the config

            templates[name] = template;

            _templateManager.Config = templates;
            _templateManager.Save();
        }

        VideoTemplate GetVideoTemplate()
        {
            var format = (VideoFormat)SelectedVideoFormat.Value;
            var codec = _tricycleConfig.Video?.Codecs?.GetValueOrDefault(format);

            return new VideoTemplate()
            {
                AspectRatioPreset = SelectedAspectRatio != _originalOption ? SelectedAspectRatio.ToString() : null,
                CropBars = IsAutocropChecked,
                Denoise = IsDenoiseChecked,
                Format = format,
                Hdr = IsHdrChecked,
                ManualCrop = object.Equals(SelectedCropOption?.Value, CropOption.Manual)
                             ? new ManualCropTemplate()
                             {
                                 Top = int.TryParse(CropTop, out var top) ? top : 0,
                                 Bottom = int.TryParse(CropBottom, out var bottom) ? bottom : 0,
                                 Left = int.TryParse(CropLeft, out var left) ? left : 0,
                                 Right = int.TryParse(CropRight, out var right) ? right : 0
                             }
                             : null,
                Quality = CalculateQuality(codec, (decimal)Quality),
                MaxBitrate = GetMaxBitrate(),
                SizePreset = SelectedSize != _originalOption ? SelectedSize?.ToString() : null,
                HardwareAcceleration = GetSelectedHardwareAcceleration()
            };
        }

        IList<AudioTemplate> GetAudioTemplates()
        {
            IList<AudioTemplate> result = new List<AudioTemplate>();

            if (AudioOutputs?.Any() != true)
            {
                return result;
            }

            var audioStreamsByLanguage = _sourceInfo.Streams.Where(s => s.StreamType == StreamType.Audio)
                                                            .Where(s => s.Language != null)
                                                            .GroupBy(s => s.Language)
                                                            .ToDictionary(g => g.Key);

            foreach (var viewModel in AudioOutputs)
            {
                AudioStreamInfo sourceStream = GetStream(viewModel);

                if (sourceStream?.Language == null)
                {
                    continue;
                }

                int i = 0;
                var template = new AudioTemplate()
                {
                    Format = (AudioFormat)viewModel.SelectedFormat.Value,
                    Language = sourceStream.Language,
                    Mixdown = (AudioMixdown)viewModel.SelectedMixdown.Value,
                    RelativeIndex = audioStreamsByLanguage.GetValueOrDefault(sourceStream.Language)?
                                                          .OrderBy(s => s.Index)
                                                          .Select(s => new
                                                          {
                                                              RelativeIndex = i++,
                                                              StreamIndex = s.Index
                                                          })
                                                         .FirstOrDefault(s => s.StreamIndex == sourceStream.Index)?
                                                         .RelativeIndex ?? 0
                };

                result.Add(template);
            }

            return result;
        }

        bool CanApplyTemplate()
        {
            return _appManager.IsTemplateActionsEnabled() &&
                   !_isRunning &&
                   (_sourceInfo != null) &&
                   (_primaryVideoStream != null);
        }

        void ApplyTemplate(string name)
        {
            if (!CanApplyTemplate())
            {
                Trace.WriteLine($"Ignoring template \"{name}\" because no valid source is selected.");
                return;
            }

            var template = _templateManager.Config.GetValueOrDefault(name);

            if (template == null)
            {
                return;
            }

            ApplyTemplate(template);
        }

        void ApplyTemplate(JobTemplate template)
        {
            if (template == null)
            {
                return;
            }

            var containerFormat = ContainerFormatOptions?.FirstOrDefault(f => object.Equals(f.Value, template.Format));

            if (containerFormat != null)
            {
                SelectedContainerFormat = containerFormat;
            }

            StartTime = TimeRangeUtility.Format(template.StartTime);
            EndTime = TimeRangeUtility.Format(template.EndTime);
            ApplyTags(template.Tags);

            if (template.Video != null)
            {
                ApplyTemplate(template.Video);
            }

            if (template.Subtitles != null)
            {
                var subtitles = template.Subtitles;

                SelectedSubtitle = string.IsNullOrEmpty(subtitles.Language)
                                   ? _noneOption
                                   : SubtitleOptions?.Where(s => s != _noneOption)
                                                     .FirstOrDefault(s =>
                                                        (s.Value as StreamInfo)?.Language == subtitles.Language)
                                   ?? _noneOption;
                IsForcedSubtitlesChecked = subtitles.ForcedOnly;
            }
            else
            {
                SelectSubtitleDefaults();
            }

            ApplyTemplates(template.AudioTracks);
        }

        void ApplyTemplate(VideoTemplate video)
        {
            var format = VideoFormatOptions?.FirstOrDefault(f => object.Equals(f.Value, video.Format));

            if (format != null)
            {
                SelectedVideoFormat = format;
            }

            var selectedFormat = SelectedVideoFormat != null ? (VideoFormat)SelectedVideoFormat.Value : video.Format;

            Quality = Math.Min(1, Math.Max(0, (double)GetQualityPercent(selectedFormat, video.Quality)));
            IsBitrateLimitChecked = video.MaxBitrate.HasValue;
            MaxBitrate = video.MaxBitrate?.ToString() ?? MaxBitrate;
            IsHdrChecked = video.Hdr && IsHdrSupported(SelectedVideoFormat, _primaryVideoStream);
            SelectedSize = GetClosestSize(video.SizePreset);

            if (video.ManualCrop != null)
            {
                var crop = video.ManualCrop;

                SelectedCropOption = new ListItem(CropOption.Manual);
                CropTop = crop.Top.ToString();
                CropBottom = crop.Bottom.ToString();
                CropLeft = crop.Left.ToString();
                CropRight = crop.Right.ToString();
            }
            else
            {
                SelectedCropOption = new ListItem(CropOption.Auto);
            }

            IsAutocropChecked = video.CropBars && HasBars(_primaryVideoStream.Dimensions, _croppedDimensions);
            SelectedAspectRatio = GetClosestAspectRatio(video.AspectRatioPreset);
            IsDenoiseChecked = video.Denoise;

            var hardwareAcceleration = HardwareAccelerationOptions?.FirstOrDefault(o =>
                object.Equals(o.Value, video.HardwareAcceleration));

            if (hardwareAcceleration != null)
            {
                SelectedHardwareAcceleration = hardwareAcceleration;
            }
        }

        decimal GetQualityPercent(VideoFormat format, decimal quality)
        {
            decimal result = 0.5M;

            if ((_tricycleConfig.Video?.Codecs != null) && _tricycleConfig.Video.Codecs.TryGetValue(format, out var codec))
            {
                decimal min = codec.QualityRange.Min ?? 22;
                decimal max = codec.QualityRange.Max ?? 18;

                result = (quality - min) /  (max - min);
            }

            return result;
        }

        void ApplyTemplates(IList<AudioTemplate> templates)
        {
            IsAudioOutputsVisible = false;

            PopulateAudioOptions(_sourceInfo, (ContainerFormat)SelectedContainerFormat.Value);
 
            if (AudioOutputs?.Any() != true)
            {
                IsAudioOutputsVisible = true;
                return;
            }

            var output = AudioOutputs.First();

            output.SelectedTrack = _noneOption;

            if (templates == null)
            {
                IsAudioOutputsVisible = true;
                return;
            }
            
            var tracksByLanguage = output.TrackOptions.Where(t => t != _noneOption)
                                                      .Where(t => ((StreamInfo)t.Value).StreamType == StreamType.Audio)
                                                      .GroupBy(t => ((StreamInfo)t.Value).Language)
                                                      .ToDictionary(g => g.Key);

            foreach (var template in templates)
            {
                if (string.IsNullOrEmpty(template?.Language))
                {
                    continue;
                }

                var tracks = tracksByLanguage.GetValueOrDefault(template.Language);

                if (tracks?.Any() != true)
                {
                    continue;
                }

                int i = 0;
                var track = tracks.OrderBy(t => ((StreamInfo)t.Value).Index)
                                  .Select(t => new
                                  {
                                    Track = t,
                                    RelativeIndex = i++
                                  })
                                  .Where(t => t.RelativeIndex <= template.RelativeIndex)
                                  .Select(t => t.Track)
                                  .LastOrDefault();

                if (track == null)
                {
                    continue;
                }

                var channelCount = AudioUtility.GetChannelCount(template.Mixdown);

                output = AudioOutputs[AudioOutputs.Count - 1];
                output.SelectedTrack = track;
                output.SelectedFormat = output.FormatOptions?.FirstOrDefault(f => object.Equals(f.Value, template.Format))
                                        ?? output.FormatOptions?.FirstOrDefault();
                output.SelectedMixdown = output.MixdownOptions?.Where(m =>
                                            AudioUtility.GetChannelCount((AudioMixdown)m.Value) <= channelCount)
                                                               .FirstOrDefault();
            }

            RemoveDuplicateAudioOutputs();

            IsAudioOutputsVisible = true;
        }

        ListItem GetClosestSize(string presetName)
        {
            return GetClosestPreset(presetName, _tricycleConfig?.Video?.SizePresets, SizeOptions);
        }

        ListItem GetClosestAspectRatio(string presetName)
        {
            return GetClosestPreset(presetName, _tricycleConfig?.Video?.AspectRatioPresets, AspectRatioOptions);
        }

        ListItem GetClosestPreset(string presetName, IDictionary<string, Dimensions> presets, IList<ListItem> options)
        {
            if (string.IsNullOrEmpty(presetName))
            {
                return _originalOption;
            }

            ListItem result = options?.FirstOrDefault(s => s.Name == presetName);

            if (result != null)
            {
                return result;
            }

            if (presets?.ContainsKey(presetName) != true)
            {
                return _originalOption;
            }

            result = options.FirstOrDefault(s => s != _originalOption);

            return result ?? _originalOption;
        }

        void RemoveDuplicateAudioOutputs()
        {
            for (int i = 0; i < AudioOutputs.Count; i++)
            {
                var output1 = AudioOutputs[i];

                for (int j = AudioOutputs.Count - 1; j > i; j--)
                {
                    var output2 = AudioOutputs[j];

                    if (object.Equals(output1.SelectedTrack, output2.SelectedTrack) &&
                        object.Equals(output1.SelectedFormat, output2.SelectedFormat) &&
                        object.Equals(output1.SelectedMixdown, output2.SelectedMixdown))
                    {
                        output2.SelectedTrack = _noneOption;
                    }
                }
            }
        }

        #region Hardware acceleration, presets and discs

        IList<ListItem> GetHardwareAccelerationOptions(EncoderSupport encoderSupport)
        {
            VideoFormat? format = _selectedVideoFormat?.Value is VideoFormat value
                                  ? value
                                  : (VideoFormat?)null;
            var result = new List<ListItem>();

            foreach (var acceleration in HARDWARE_ACCELERATION_ORDER)
            {
                string name = GetHardwareAccelerationName(acceleration);

                if ((encoderSupport != null) && format.HasValue &&
                    (acceleration != HardwareAcceleration.Auto) &&
                    (encoderSupport.Select(format.Value, acceleration) == null))
                {
                    name += " " + Strings.Get("Unavailable");
                }

                result.Add(new ListItem(name, acceleration));
            }

            return result;
        }

        string GetHardwareAccelerationName(HardwareAcceleration acceleration)
        {
            switch (acceleration)
            {
                case HardwareAcceleration.Nvenc:
                    return Strings.Get("Nvenc");
                case HardwareAcceleration.Qsv:
                    return Strings.Get("QuickSync");
                case HardwareAcceleration.VideoToolbox:
                    return Strings.Get("VideoToolbox");
                case HardwareAcceleration.None:
                    return Strings.Get("None");
                case HardwareAcceleration.Auto:
                default:
                    return Strings.Get("Auto");
            }
        }

        void UpdateHardwareAccelerationOptions()
        {
            var selected = GetSelectedHardwareAcceleration();

            HardwareAccelerationOptions = GetHardwareAccelerationOptions(_encoderSupport);
            SelectedHardwareAcceleration =
                HardwareAccelerationOptions?.FirstOrDefault(o => object.Equals(o.Value, selected))
                ?? HardwareAccelerationOptions?.FirstOrDefault();
        }

        HardwareAcceleration GetSelectedHardwareAcceleration()
        {
            return _selectedHardwareAcceleration?.Value is HardwareAcceleration acceleration
                   ? acceleration
                   : HardwareAcceleration.Auto;
        }

        void UpdateResolvedEncoder()
        {
            ResolvedEncoderText = GetResolvedEncoderText();
        }

        string GetResolvedEncoderText()
        {
            if ((_encoderSupport == null) || !(_selectedVideoFormat?.Value is VideoFormat format))
            {
                return null;
            }

            var encoder = _encoderSupport.Select(format, GetSelectedHardwareAcceleration());

            if (encoder.HasValue)
            {
                return Strings.Format("ResolvedEncoder", encoder.Value.GetName());
            }

            return Strings.Format("ResolvedEncoderFallback",
                                  HardwareEncoderExtensions.GetSoftwareEncoder(format).GetName());
        }

        IList<ListItem> GetPresetOptions()
        {
            var result = new List<ListItem>()
            {
                new ListItem(Strings.Get("None"), null)
            };

            result.AddRange(ContentPresetLibrary.Default.Presets.Select(p => new ListItem(p.Name, p)));

            return result;
        }

        void SelectRecommendedPreset(MediaInfo mediaInfo)
        {
            ContentPreset recommended = mediaInfo == null
                                        ? null
                                        : ContentPresetLibrary.Default.RecommendPreset(mediaInfo);

            SelectedPreset = PresetOptions?.FirstOrDefault(o => object.Equals(o.Value, recommended))
                             ?? PresetOptions?.FirstOrDefault();
        }

        ContentPreset GetSelectedContentPreset()
        {
            return _selectedPreset?.Value as ContentPreset;
        }

        bool TryOpenDiscSource(string path)
        {
            if ((_discTitleProvider == null) || string.IsNullOrWhiteSpace(path))
            {
                return false;
            }

            DiscKind? kind;

            try
            {
                kind = _discTitleProvider.Detect(path);
            }
            catch (Exception ex)
            {
                Trace.WriteLine($"Failed to detect a disc at \"{path}\": {ex.Message}");
                Debug.WriteLine(ex.StackTrace);

                return false;
            }

            if (!kind.HasValue)
            {
                return false;
            }

            OpenDiscSource(path);

            return true;
        }

        void OpenDiscSource(string path)
        {
            ClearSourceOptions();
            ClearDiscTitles();
            ClearAudioOutputs();

            SourceName = path;
            IsSourceInfoVisible = false;
            IsVideoConfigEnabled = false;
            IsContainerFormatEnabled = false;
            IsAudioOutputsVisible = true;
            DestinationName = null;
            _sourceInfo = null;
            _primaryVideoStream = null;
            _isStartEnabled = false;

            IReadOnlyList<DiscTitle> titles = null;
            Exception error = null;

            IsSpinnerVisible = true;
            Status = Strings.Get("ReadingDisc");

            try
            {
                titles = _discTitleProvider.EnumerateTitles(path);
            }
            catch (Exception ex)
            {
                error = ex;
                Trace.WriteLine($"Failed to read the disc at \"{path}\": {ex.Message}");
                Debug.WriteLine(ex.StackTrace);
            }

            IsSpinnerVisible = false;
            Status = string.Empty;

            if (error != null)
            {
                _appManager.Alert(Strings.Get("DiscError"),
                                  Strings.Format("DiscErrorMessage", error.Message),
                                  Severity.Warning);
            }
            else if (titles?.Count > 0)
            {
                DiscTitles = titles.ToList();
                _selectedDiscTitle = DiscTitles[0];
                RaisePropertyChanged(nameof(SelectedDiscTitle));
                UpdateDiscTitleDetails();
                ((Command)QueueDiscTitleCommand).ChangeCanExecute();
            }
            else
            {
                _appManager.Alert(Strings.Get("DiscError"),
                                  Strings.Get("DiscNoTitlesMessage"),
                                  Severity.Warning);
            }

            ((Command)StartCommand).ChangeCanExecute();
            ((Command)PreviewCommand).ChangeCanExecute();
            UpdateQueueCommands();
            _appManager.RaiseReady();
            _appManager.RaiseSourceSelected(false);
        }

        void ClearDiscTitles()
        {
            if ((_discTitles == null) && (_selectedDiscTitle == null))
            {
                return;
            }

            _selectedDiscTitle = null;
            DiscTitles = null;
            DiscTitleChapters = null;
            DiscTitleDurationText = null;
            RaisePropertyChanged(nameof(SelectedDiscTitle));
            ((Command)QueueDiscTitleCommand).ChangeCanExecute();
        }

        void UpdateDiscTitleDetails()
        {
            var title = _selectedDiscTitle;

            DiscTitleDurationText = title?.Duration.HasValue == true
                                    ? Strings.Format("DiscTitleDuration", FormatDuration(title.Duration.Value))
                                    : string.Empty;
            DiscTitleChapters = title?.Chapters?
                                     .Select((chapter, index) => FormatDiscChapter(chapter, index + 1))
                                     .ToList();
        }

        string FormatDiscChapter(Chapter chapter, int number)
        {
            return Strings.Format("DiscChapter", number, chapter.Title, FormatDuration(chapter.Start));
        }

        static string FormatDuration(TimeSpan duration)
        {
            return duration.TotalHours >= 1
                   ? string.Format("{0:00}:{1:00}:{2:00}",
                                   (int)duration.TotalHours,
                                   duration.Minutes,
                                   duration.Seconds)
                   : string.Format("{0:00}:{1:00}", duration.Minutes, duration.Seconds);
        }

        void QueueDiscTitle(DiscTitle title)
        {
            if (title == null)
            {
                return;
            }

            var files = title.Files?.ToList() ?? new List<string>();

            if (files.Count == 0)
            {
                _appManager.Alert(Strings.Get("DiscTitleEmpty"),
                                  Strings.Format("DiscTitleEmptyMessage", title.Id),
                                  Severity.Warning);

                return;
            }

            for (int i = 0; i < files.Count; i++)
            {
                AddQueueItem(files[i],
                             GetDefaultDestinationName(files[i]),
                             null,
                             GetDiscTitlePartLabel(title, i + 1, files.Count));
            }
        }

        string GetDiscTitlePartLabel(DiscTitle title, int part, int count)
        {
            return Strings.Format("DiscTitlePartLabel", title.Id, part, count);
        }

        #endregion

        void EnableControls(bool isEnabled)
        {
            IsVideoConfigEnabled = isEnabled;
            IsContainerFormatEnabled = isEnabled;

            foreach (var audio in AudioOutputs ?? Enumerable.Empty<AudioOutputViewModel>())
            {
                audio.IsEnabled = isEnabled;
            }

            _isSourceSelectionEnabled = isEnabled;
            _isDestinationSelectionEnabled = isEnabled;

            ((Command)SourceSelectCommand).ChangeCanExecute();
            ((Command)DestinationSelectCommand).ChangeCanExecute();
            UpdateQueueCommands();
        }

        string GetPercentFormat(double percent)
        {
            if (percent >= 1)
            {
                return "#.#";
            }

            return "0.##";
        }

        string GetSizeFormat(ByteSize size)
        {
            if (size.LargestWholeNumberValue >= 100)
            {
                return "#";
            }

            return "#.#";
        }

        string GetSpeedFormat(double speed)
        {
            if (speed >= 10)
            {
                return "#";
            }

            if (speed >= 1)
            {
                return "#.#";
            }

            return "0.##";
        }

        #endregion

        #region Event Handlers

        void OnAudioTrackSelected(object sender, ItemChangedEventArgs args)
        {
            if (sender is AudioOutputViewModel == false)
            {
                return;
            }

            var model = (AudioOutputViewModel)sender;

            if (((args.NewItem == null) || object.Equals(args.NewItem, _noneOption)) &&
                (AudioOutputs.Count > 1))
            {
                UnsubscribeFromAudioOutputEvents(model);

                AudioOutputs.Remove(model);

                return;
            }

            if (((args.OldItem == null) || object.Equals(args.OldItem, _noneOption)) &&
                !object.Equals(args.NewItem, _noneOption))
            {
                _audioOutputs.Add(CreateAudioOutput());
            }  

            if ((args.NewItem != null) &&
                !args.NewItem.Equals(_noneOption))
            {
                var containerFormat = (ContainerFormat)SelectedContainerFormat.Value;

                model.FormatOptions = GetAudioFormatOptions((AudioStreamInfo)args.NewItem.Value, containerFormat).ToArray();
                model.SelectedFormat = model.FormatOptions.FirstOrDefault();
            }
            else
            {
                model.FormatOptions = null;
            }
        }

        void OnAudioFormatSelected(object sender, ItemChangedEventArgs args)
        {
            if (sender is AudioOutputViewModel == false)
            {
                return;
            }

            var model = (AudioOutputViewModel)sender;
            IList<ListItem> mixdownOptions = null;

            if ((model.SelectedTrack != null) &&
                !model.SelectedTrack.Equals(_noneOption) &&
                (args.NewItem != null))
            {
                var stream = (AudioStreamInfo)model.SelectedTrack.Value;
                var format = (AudioFormat)args.NewItem.Value;
                var containerFormat = (ContainerFormat)SelectedContainerFormat.Value;

                mixdownOptions = GetAudioMixdownOptions(stream, format, containerFormat).ToArray();
            }

            model.MixdownOptions = mixdownOptions;
            model.SelectedMixdown = mixdownOptions?.FirstOrDefault();
        }

        void OnTranscodeStatusChanged(TranscodeStatus status)
        {
            if (!_isRunning || (status == null))
            {
                return;
            }

            var builder = new StringBuilder(Strings.Get("Transcoding") + " ");
            string speedFormat = GetSpeedFormat(status.Speed);

            builder.AppendFormat("{0,4}x", status.Speed.ToString(speedFormat));

            if (status.Eta > TimeSpan.Zero)
            {
                builder.AppendFormat(" | {0:00}:{1:00}:{2:00}",
                                     Math.Floor(status.Eta.TotalHours),
                                     status.Eta.Minutes,
                                     status.Eta.Seconds);
            }

            if ((status.Size > 0) && (status.EstimatedTotalSize > 0))
            {
                var byteSize = ByteSize.FromBytes(status.EstimatedTotalSize);
                string sizeFormat = GetSizeFormat(byteSize);

                builder.AppendFormat(" | {0,7}", $"~{byteSize.ToString(sizeFormat)}");
            }

            var percent = status.Percent * 100;
            string percentFormat = GetPercentFormat(percent);

            builder.AppendFormat(" | {0,4}%", percent.ToString(percentFormat));

            _device.BeginInvokeOnMainThread(() =>
            {
                if (!_isRunning)
                {
                    return;
                }

                Progress = status.Percent;
                Status = builder.ToString();
            });
        }

        void OnTranscodeCompleted()
        {
            _device.BeginInvokeOnMainThread(async () =>
            {
                if (_tricycleConfig.CompletionAlert)
                {
                    _appManager.Alert(Strings.Get("TranscodeComplete"),
                                      Strings.Get("TranscodeCompleteMessage"),
                                      Severity.Info);
                }

                ResetJobState();

                if (_queueJobCompletion != null)
                {
                    _queueJobCompletion.TrySetResult(true);
                }
                else
                {
                    await OpenSource(SourceName);
                }
            });
        }

        void OnTranscodeFailed(string error)
        {
            _device.BeginInvokeOnMainThread(async () =>
            {
                _appManager.Alert(Strings.Get("TranscodeFailed"), error, Severity.Warning);
                DeleteDestination();
                ResetJobState();

                if (_queueJobCompletion != null)
                {
                    _queueJobCompletion.TrySetResult(false);
                }
                else
                {
                    await OpenSource(SourceName);
                }
            });
        }

        void OnAppQuitting()
        {
            if (!IsPageVisible)
            {
                return;
            }

            _isQueueCancelled = true;

            if (_isRunning && !ConfirmStopTranscode())
            {
                _isQueueCancelled = false;
                return;
            }

            if (_queueJobCompletion != null)
            {
                _queueJobCompletion.TrySetResult(false);
            }

            SaveLastUsedSettings();

            // This raises the event outside of the current closing call stack
            _device.StartTimer(TimeSpan.FromTicks(1), () =>
            {
                _appManager.RaiseQuitConfirmed();
                return false;
            });
        }

        async Task OnConfigChanged(TricycleConfig config)
        {
            _tricycleConfig = config;

            if ((_sourceInfo != null) && !_isRunning)
            {
                await OpenSource(_sourceInfo.FileName);
            }
        }

        #endregion

        #endregion
    }
}
