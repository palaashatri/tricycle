using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Abstractions;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;
using Tricycle.Disc;
using Tricycle.Globalization;
using Tricycle.IO;
using Tricycle.IO.Models;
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
using Tricycle.UI.ViewModels;
using Tricycle.Utilities;

namespace Tricycle.UI.Tests
{
    [TestClass]
    public class MainViewModelEncodingTests
    {
        #region Constants

        const string DEFAULT_TEMPLATE_NAME = "Test";
        const string SOFTWARE_ENCODERS =
            " V....D libx264              libx264 H.264 (codec h264)\n" +
            " V....D libx265              libx265 H.265 (codec hevc)\n";
        const string NVENC_ENCODERS =
            " V....D h264_nvenc           NVIDIA NVENC H.264 encoder (codec h264)\n" +
            " V....D hevc_nvenc           NVIDIA NVENC HEVC encoder (codec hevc)\n";

        #endregion

        #region Fields

        MainViewModel _viewModel;
        IFileBrowser _fileBrowser;
        IFolderBrowser _folderBrowser;
        IMediaInspector _mediaInspector;
        IMediaTranscoder _mediaTranscoder;
        ICropDetector _cropDetector;
        IInterlaceDetector _interlaceDetector;
        ITranscodeCalculator _transcodeCalculator;
        IFileSystem _fileSystem;
        IFile _fileService;
        IAppManager _appManager;
        IConfigManager<TricycleConfig> _configManager;
        TricycleConfig _config;
        IConfigManager<Dictionary<string, JobTemplate>> _templateManager;
        Dictionary<string, JobTemplate> _templates;
        JobTemplate _template;
        IConfigManager<JobTemplate> _lastUsedSettingsManager;
        ILanguageService _languageService;
        IHardwareEncoderDetector _hardwareEncoderDetector;
        IDiscTitleProvider _discTitleProvider;
        MediaInfo _mediaInfo;
        VideoStreamInfo _videoStream;
        AudioStreamInfo _audioStream;
        TranscodeJob _transcodeJob;
        string _defaultDestinationDirectory;

        #endregion

        #region Test Setup

        [TestInitialize]
        public void Setup()
        {
            Strings.SetLanguage(Language.English);

            _fileBrowser = Substitute.For<IFileBrowser>();
            _folderBrowser = Substitute.For<IFolderBrowser>();
            _mediaInspector = Substitute.For<IMediaInspector>();
            _mediaTranscoder = Substitute.For<IMediaTranscoder>();
            _cropDetector = Substitute.For<ICropDetector>();
            _interlaceDetector = Substitute.For<IInterlaceDetector>();
            _transcodeCalculator = Substitute.For<ITranscodeCalculator>();
            _fileSystem = Substitute.For<IFileSystem>();
            _fileService = Substitute.For<IFile>();
            _appManager = Substitute.For<IAppManager>();
            bool isValidSourceSelected = false;
            _appManager.IsValidSourceSelected.Returns(_ => isValidSourceSelected);
            _appManager.When(x => x.RaiseSourceSelected(Arg.Any<bool>()))
                       .Do(x => isValidSourceSelected = (bool)x[0]);
            _config = CreateDefaultConfig();
            _configManager = Substitute.For<IConfigManager<TricycleConfig>>();
            _configManager.Config.Returns(_config);
            _templates = new Dictionary<string, JobTemplate>()
            {
                { DEFAULT_TEMPLATE_NAME, new JobTemplate() }
            };
            _templateManager = Substitute.For<IConfigManager<Dictionary<string, JobTemplate>>>();
            _templateManager.Config = _templates;
            _templateManager.When(x => x.Save())
                           .Do(x => _template = DictionaryUtility.GetValueOrDefault(_templateManager.Config,
                                                                                    DEFAULT_TEMPLATE_NAME));
            _lastUsedSettingsManager = Substitute.For<IConfigManager<JobTemplate>>();
            _lastUsedSettingsManager.Config.Returns(new JobTemplate());
            _languageService = Substitute.For<ILanguageService>();
            _hardwareEncoderDetector = Substitute.For<IHardwareEncoderDetector>();
            _hardwareEncoderDetector.DetectAsync().Returns(Task.FromResult<EncoderSupport>(null));
            _discTitleProvider = Substitute.For<IDiscTitleProvider>();
            _defaultDestinationDirectory = Path.Combine("Users", "fred", "Movies");

            _viewModel = new MainViewModel(_fileBrowser,
                                           _folderBrowser,
                                           _mediaInspector,
                                           _mediaTranscoder,
                                           _cropDetector,
                                           _interlaceDetector,
                                           _transcodeCalculator,
                                           _fileSystem,
                                           MockDevice.Self,
                                           _appManager,
                                           _configManager,
                                           _templateManager,
                                           _lastUsedSettingsManager,
                                           _languageService,
                                           _defaultDestinationDirectory,
                                           _hardwareEncoderDetector,
                                           _discTitleProvider)
            {
                IsPageVisible = true
            };

            _videoStream = new VideoStreamInfo()
            {
                Index = 0,
                Dimensions = new Dimensions(1920, 1080),
                StorageDimensions = new Dimensions(1920, 1080)
            };
            _audioStream = new AudioStreamInfo()
            {
                Index = 1,
                FormatName = "AC-3",
                ChannelCount = 6
            };
            _mediaInfo = new MediaInfo()
            {
                FileName = "test.mkv",
                Duration = TimeSpan.FromHours(2),
                Streams = new StreamInfo[]
                {
                    _videoStream,
                    _audioStream
                }
            };

            _fileBrowser.BrowseToOpen().Returns(new FileBrowserResult()
            {
                Confirmed = true,
                FileName = "test.mkv"
            });
            _mediaInspector.Inspect(Arg.Any<string>()).Returns(_mediaInfo);
            _mediaTranscoder.When(x => x.Start(Arg.Any<TranscodeJob>()))
                             .Do(x => _transcodeJob = (TranscodeJob)x[0]);
            _cropDetector.Detect(Arg.Any<MediaInfo>()).Returns(new CropParameters()
            {
                Size = new Dimensions(1920, 1080)
            });
            _fileSystem.File.Returns(_fileService);
            _fileService.Exists(Arg.Any<string>()).Returns(false);
            _appManager.When(x => x.RaiseFileOpened(Arg.Any<string>()))
                       .Do(x => _appManager.FileOpened += Raise.Event<Action<string>>(x[0]));
        }

        [TestCleanup]
        public void Cleanup()
        {
            Strings.SetLanguage(Language.English);
        }

        #endregion

        #region Hardware acceleration

        [TestMethod]
        public void DefaultsToAutoHardwareAcceleration()
        {
            Assert.AreEqual(HardwareAcceleration.Auto, _viewModel.SelectedHardwareAcceleration?.Value);
        }

        [TestMethod]
        public void ListsEveryHardwareAccelerationOption()
        {
            var values = _viewModel.HardwareAccelerationOptions?.Select(o => o.Value).ToArray();

            CollectionAssert.AreEqual(new object[]
            {
                HardwareAcceleration.Auto,
                HardwareAcceleration.None,
                HardwareAcceleration.Nvenc,
                HardwareAcceleration.Qsv,
                HardwareAcceleration.VideoToolbox
            }, values);
        }

        [TestMethod]
        public void MarksNvencUnavailableWhenFfmpegLacksIt()
        {
            SetupEncoders(SOFTWARE_ENCODERS);
            SelectSource();

            var option = FindHardwareOption(HardwareAcceleration.Nvenc);

            Assert.AreEqual("NVENC (Unavailable)", option?.Name);
        }

        [TestMethod]
        public void MarksNvencAvailableWhenFfmpegHasIt()
        {
            SetupEncoders(SOFTWARE_ENCODERS + NVENC_ENCODERS);
            SelectSource();

            var option = FindHardwareOption(HardwareAcceleration.Nvenc);

            Assert.AreEqual("NVENC", option?.Name);
        }

        [TestMethod]
        public void DoesNotMarkAutoAsUnavailable()
        {
            SetupEncoders(SOFTWARE_ENCODERS);
            SelectSource();

            Assert.AreEqual("Auto", FindHardwareOption(HardwareAcceleration.Auto)?.Name);
        }

        [TestMethod]
        public void UpdatesAvailabilityWhenTheFormatChanges()
        {
            // Only the HEVC NVENC encoder exists, so NVENC is unavailable for AVC.
            SetupEncoders(SOFTWARE_ENCODERS + " V....D hevc_nvenc  hevc\n");
            SelectSource();

            Assert.AreEqual("NVENC (Unavailable)", FindHardwareOption(HardwareAcceleration.Nvenc)?.Name);

            _viewModel.SelectedVideoFormat = new ListItem("HEVC", VideoFormat.Hevc);

            Assert.AreEqual("NVENC", FindHardwareOption(HardwareAcceleration.Nvenc)?.Name);
        }

        [TestMethod]
        public void ShowsTheResolvedEncoderForTheCurrentFormat()
        {
            SetupEncoders(SOFTWARE_ENCODERS + NVENC_ENCODERS);
            SelectSource();
            _viewModel.SelectedHardwareAcceleration = FindHardwareOption(HardwareAcceleration.Nvenc);

            Assert.AreEqual("Encoder: h264_nvenc", _viewModel.ResolvedEncoderText);

            _viewModel.SelectedVideoFormat = new ListItem("HEVC", VideoFormat.Hevc);

            Assert.AreEqual("Encoder: hevc_nvenc", _viewModel.ResolvedEncoderText);
        }

        [TestMethod]
        public void ShowsTheSoftwareFallbackWhenHardwareIsUnavailable()
        {
            SetupEncoders(SOFTWARE_ENCODERS);
            SelectSource();
            _viewModel.SelectedHardwareAcceleration = FindHardwareOption(HardwareAcceleration.Nvenc);

            Assert.AreEqual("Software: libx264", _viewModel.ResolvedEncoderText);
        }

        [TestMethod]
        public void ShowsNoResolvedEncoderWhenDetectionFails()
        {
            _hardwareEncoderDetector.DetectAsync().Returns(Task.FromResult<EncoderSupport>(null));
            SelectSource();

            Assert.IsFalse(_viewModel.IsResolvedEncoderVisible);
            Assert.IsNull(_viewModel.ResolvedEncoderText);
        }

        [TestMethod]
        public void DetectsEncodersWhenTheSourceOpens()
        {
            SelectSource();

            _hardwareEncoderDetector.Received(1).DetectAsync();
        }

        [TestMethod]
        public void AppliesHardwareAccelerationToTheJob()
        {
            SetupEncoders(SOFTWARE_ENCODERS + NVENC_ENCODERS);
            SelectSource();
            _viewModel.SelectedHardwareAcceleration = FindHardwareOption(HardwareAcceleration.Nvenc);
            Start();

            var videoOutput = _transcodeJob?.Streams?.FirstOrDefault() as VideoOutputStream;

            Assert.AreEqual(HardwareAcceleration.Nvenc, videoOutput?.HardwareAcceleration);
        }

        [TestMethod]
        public void SavesHardwareAccelerationInTheTemplate()
        {
            SetupEncoders(SOFTWARE_ENCODERS + NVENC_ENCODERS);
            SelectSource();
            _viewModel.SelectedHardwareAcceleration = FindHardwareOption(HardwareAcceleration.Qsv);

            SaveTemplate();

            Assert.AreEqual(HardwareAcceleration.Qsv, _template?.Video?.HardwareAcceleration);
        }

        [TestMethod]
        public void RestoresHardwareAccelerationFromTheLastUsedSettings()
        {
            _lastUsedSettingsManager.Config.Returns(new JobTemplate()
            {
                Video = new VideoTemplate()
                {
                    HardwareAcceleration = HardwareAcceleration.VideoToolbox
                }
            });
            SelectSource();

            Assert.AreEqual(HardwareAcceleration.VideoToolbox, _viewModel.SelectedHardwareAcceleration?.Value);
        }

        [TestMethod]
        public void AppliesHardwareAccelerationFromATemplate()
        {
            _templateManager.Config[DEFAULT_TEMPLATE_NAME] = new JobTemplate()
            {
                Video = new VideoTemplate()
                {
                    HardwareAcceleration = HardwareAcceleration.Qsv
                }
            };
            SelectSource();
            ApplyTemplate();

            Assert.AreEqual(HardwareAcceleration.Qsv, _viewModel.SelectedHardwareAcceleration?.Value);
        }

        #endregion

        #region HDR and wide gamut

        [TestMethod]
        public void ShowsHdrForHlgSources()
        {
            _videoStream.Color = new ColorInfo() { Transfer = "arib-std-b67" };
            SelectSource();

            Assert.IsTrue(_viewModel.IsSourceHdr);
            Assert.IsTrue(_viewModel.IsSourceHlg);
        }

        [TestMethod]
        public void ShowsHdrForPqSources()
        {
            _videoStream.Color = new ColorInfo() { Transfer = "smpte2084" };
            SelectSource();

            Assert.IsTrue(_viewModel.IsSourceHdr);
            Assert.IsFalse(_viewModel.IsSourceHlg);
        }

        [TestMethod]
        public void ShowsWideGamutForWideGamutSources()
        {
            _videoStream.Color = new ColorInfo() { Primaries = "bt2020", Transfer = "bt709" };
            SelectSource();

            Assert.IsTrue(_viewModel.IsSourceWideGamut);
        }

        [TestMethod]
        public void WarnsForWideGamutWithoutHdr()
        {
            _videoStream.Color = new ColorInfo() { Primaries = "bt2020", Transfer = "bt709" };
            SelectSource();

            Assert.IsTrue(_viewModel.HasWideGamutWithoutHdr);
            Assert.IsTrue(_viewModel.HasWideGamutWarning);
        }

        [TestMethod]
        public void DoesNotWarnForHdrWideGamut()
        {
            _videoStream.Color = new ColorInfo() { Primaries = "bt2020", Transfer = "smpte2084" };
            SelectSource();

            Assert.IsTrue(_viewModel.IsSourceWideGamut);
            Assert.IsFalse(_viewModel.HasWideGamutWithoutHdr);
            Assert.IsFalse(_viewModel.HasWideGamutWarning);
        }

        [TestMethod]
        public void DoesNotWarnForSdrNarrowGamut()
        {
            SelectSource();

            Assert.IsFalse(_viewModel.HasWideGamutWarning);
        }

        [TestMethod]
        public void DefaultsTonemapOnForWideGamutWithoutHdr()
        {
            _videoStream.Color = new ColorInfo() { Primaries = "bt2020", Transfer = "bt709" };
            SelectSource();

            Assert.IsTrue(_viewModel.IsTonemapEnabled);
            Assert.IsTrue(_viewModel.IsTonemapChecked);

            Start();

            var videoOutput = _transcodeJob?.Streams?.FirstOrDefault() as VideoOutputStream;

            Assert.AreEqual(true, videoOutput?.Tonemap);
        }

        [TestMethod]
        public void DefaultsTonemapOffForHdrSourceWithHdrOutput()
        {
            _videoStream.DynamicRange = DynamicRange.High;
            SelectSource();

            Assert.IsTrue(_viewModel.IsHdrChecked);
            Assert.IsFalse(_viewModel.IsTonemapChecked);
        }

        [TestMethod]
        public void TurnsTonemapOnWhenHdrOutputIsDisabled()
        {
            _videoStream.DynamicRange = DynamicRange.High;
            SelectSource();
            _viewModel.IsHdrChecked = false;

            Assert.IsTrue(_viewModel.IsTonemapChecked);

            Start();

            var videoOutput = _transcodeJob?.Streams?.FirstOrDefault() as VideoOutputStream;

            Assert.AreEqual(true, videoOutput?.Tonemap);
        }

        [TestMethod]
        public void KeepsTonemapOffForAnHdrJob()
        {
            _videoStream.DynamicRange = DynamicRange.High;
            SelectSource();
            _viewModel.IsHdrChecked = true;
            Start();

            var videoOutput = _transcodeJob?.Streams?.FirstOrDefault() as VideoOutputStream;

            Assert.AreEqual(false, videoOutput?.Tonemap);
        }

        [TestMethod]
        public void DisablesTonemapForSdrNarrowGamutSources()
        {
            SelectSource();

            Assert.IsFalse(_viewModel.IsTonemapEnabled);
        }

        #endregion

        #region Content presets

        [TestMethod]
        public void PopulatesPresetsFromTheDefaultLibrary()
        {
            var options = _viewModel.PresetOptions;

            Assert.AreEqual(ContentPresetLibrary.Default.Presets.Count + 1, options?.Count);
            Assert.AreEqual("None", options[0]?.Name);
            Assert.IsTrue(options.Any(o => (o.Value as ContentPreset)?.Name == "Grainy Movie"));
        }

        [TestMethod]
        public void SelectsNoPresetBeforeASourceIsOpened()
        {
            Assert.IsNull(_viewModel.SelectedPreset?.Value);
        }

        [TestMethod]
        public void SelectsTheRecommendedPresetForTheSource()
        {
            SelectSource();

            Assert.AreEqual("Grainy Movie", (_viewModel.SelectedPreset?.Value as ContentPreset)?.Name);
        }

        [TestMethod]
        public void SelectsNoPresetWhenNothingMatches()
        {
            _videoStream.Dimensions = new Dimensions(640, 360);
            _videoStream.StorageDimensions = _videoStream.Dimensions;
            _cropDetector.Detect(Arg.Any<MediaInfo>()).Returns(new CropParameters()
            {
                Size = _videoStream.Dimensions
            });
            _mediaInfo.Duration = TimeSpan.FromMinutes(10);
            SelectSource();

            Assert.IsNull(_viewModel.SelectedPreset?.Value);
        }

        [TestMethod]
        public void AppliesTheSelectedPresetToTheJob()
        {
            SelectSource();
            _viewModel.SelectedPreset = _viewModel.PresetOptions.First(o =>
                (o.Value as ContentPreset)?.Name == "Cartoon Movie");
            Start();

            var videoOutput = _transcodeJob?.Streams?.FirstOrDefault() as VideoOutputStream;

            Assert.AreEqual("Cartoon Movie", videoOutput?.Preset?.Name);
            Assert.AreEqual("6", videoOutput?.Preset?.EncoderOptions?.GetValueOrDefault("ref"));
        }

        [TestMethod]
        public void AppliesThePresetAudioBehaviorToTheJob()
        {
            _videoStream.Dimensions = new Dimensions(640, 360);
            _videoStream.StorageDimensions = _videoStream.Dimensions;
            _cropDetector.Detect(Arg.Any<MediaInfo>()).Returns(new CropParameters()
            {
                Size = _videoStream.Dimensions
            });
            _mediaInfo.Streams = new StreamInfo[]
            {
                _videoStream,
                new AudioStreamInfo() { Index = 1, FormatName = "AC-3", ChannelCount = 6 },
                new AudioStreamInfo() { Index = 2, FormatName = "AC-3", ChannelCount = 2 },
                new AudioStreamInfo() { Index = 3, FormatName = "AC-3", ChannelCount = 2 }
            };
            SelectSource();

            Assert.AreEqual("Concert", (_viewModel.SelectedPreset?.Value as ContentPreset)?.Name);

            Start();

            var videoOutput = _transcodeJob?.Streams?.FirstOrDefault() as VideoOutputStream;

            Assert.AreEqual(PresetAudioBehavior.Copy, videoOutput?.Preset?.AudioBehavior);
        }

        [TestMethod]
        public void AllowsAManualPresetChangeAfterTheRecommendation()
        {
            SelectSource();
            _viewModel.SelectedPreset = _viewModel.PresetOptions.First(o =>
                (o.Value as ContentPreset)?.Name == "Documentary");
            Start();

            var videoOutput = _transcodeJob?.Streams?.FirstOrDefault() as VideoOutputStream;

            Assert.AreEqual("Documentary", videoOutput?.Preset?.Name);
        }

        [TestMethod]
        public void ResetsThePresetWhenTheSourceIsInvalid()
        {
            SelectSource();

            Assert.IsNotNull(_viewModel.SelectedPreset?.Value);

            _mediaInfo.Streams = new StreamInfo[0];
            SelectSource();

            Assert.IsNull(_viewModel.SelectedPreset?.Value);
        }

        [TestMethod]
        public void ExposesThePresetDescription()
        {
            SelectSource();

            Assert.IsTrue(_viewModel.IsPresetDescriptionVisible);
            Assert.IsFalse(string.IsNullOrWhiteSpace(_viewModel.SelectedPresetDescription));
        }

        #endregion

        #region Disc titles

        [TestMethod]
        public void EnumeratesDiscTitlesWhenADiscRootIsOpened()
        {
            var path = Path.Combine("Volumes", "Disc");
            var titles = new[] { CreateTitle("01", new[] { "a.vob" }), CreateTitle("02", new[] { "b.vob" }) };

            SetupDisc(path, DiscKind.Dvd, titles);

            OpenTypedSource(path);

            Assert.AreEqual(2, _viewModel.DiscTitles?.Count);
            Assert.IsTrue(_viewModel.IsDiscPanelVisible);
            Assert.AreEqual(path, _viewModel.SourceName);
            Assert.IsFalse(_viewModel.IsVideoConfigEnabled);
        }

        [TestMethod]
        public void DoesNotShowDiscTitlesForARegularFile()
        {
            SelectSource();

            Assert.IsFalse(_viewModel.HasDiscTitles);
            Assert.IsFalse(_viewModel.IsDiscPanelVisible);
        }

        [TestMethod]
        public void SelectsTheFirstDiscTitleByDefault()
        {
            var path = Path.Combine("Volumes", "Disc");
            var titles = new[]
            {
                CreateTitle("01", new[] { "a.vob" }, TimeSpan.FromMinutes(30), new Chapter(TimeSpan.Zero, "Chapter 1")),
                CreateTitle("02", new[] { "b.vob" }, TimeSpan.FromMinutes(45), new Chapter(TimeSpan.Zero, "Chapter 1"))
            };

            SetupDisc(path, DiscKind.Dvd, titles);
            OpenTypedSource(path);

            Assert.AreEqual(titles[0], _viewModel.SelectedDiscTitle);
            Assert.AreEqual("Duration: 30:00", _viewModel.DiscTitleDurationText);
            Assert.AreEqual(1, _viewModel.DiscTitleChapters?.Count);
        }

        [TestMethod]
        public void ShowsTheChaptersOfTheSelectedDiscTitle()
        {
            var path = Path.Combine("Volumes", "Disc");
            var titles = new[]
            {
                CreateTitle("01", new[] { "a.vob" }, TimeSpan.FromMinutes(30), new Chapter(TimeSpan.Zero, "Chapter 1")),
                CreateTitle("02",
                            new[] { "b.vob" },
                            TimeSpan.FromMinutes(45),
                            new Chapter(TimeSpan.Zero, "Chapter 1"),
                            new Chapter(TimeSpan.FromMinutes(10), "Chapter 2"))
            };

            SetupDisc(path, DiscKind.Dvd, titles);
            OpenTypedSource(path);
            _viewModel.SelectedDiscTitle = titles[1];

            Assert.AreEqual(2, _viewModel.DiscTitleChapters?.Count);
            StringAssert.Contains(_viewModel.DiscTitleChapters[1], "Chapter 2");
            StringAssert.Contains(_viewModel.DiscTitleChapters[1], "10:00");
        }

        [TestMethod]
        public void QueuesEveryFileOfTheSelectedDiscTitleWithPartLabels()
        {
            var path = Path.Combine("Volumes", "Disc");
            var titles = new[]
            {
                CreateTitle("01", new[] { "a.vob" }),
                CreateTitle("02", new[] { "b.vob", "c.vob", "d.vob" })
            };

            SetupDisc(path, DiscKind.Dvd, titles);
            OpenTypedSource(path);
            _viewModel.SelectedDiscTitle = titles[1];

            var items = _viewModel.QueueItems.ToArray();

            Assert.AreEqual(3, items.Length);
            CollectionAssert.AreEqual(new[] { "b.vob", "c.vob", "d.vob" }, items.Select(i => i.SourceName).ToArray());
            CollectionAssert.AreEqual(new[] { "title02 1/3", "title02 2/3", "title02 3/3" },
                                      items.Select(i => i.DisplayName).ToArray());
        }

        [TestMethod]
        public void QueuesTheSelectedTitleFromTheCommand()
        {
            var path = Path.Combine("Volumes", "Disc");
            var titles = new[] { CreateTitle("01", new[] { "a.vob", "b.vob" }) };

            SetupDisc(path, DiscKind.Dvd, titles);
            OpenTypedSource(path);

            Assert.AreEqual(0, _viewModel.QueueItems.Count);

            _viewModel.QueueDiscTitleCommand.Execute(null);

            Assert.AreEqual(2, _viewModel.QueueItems.Count);
        }

        [TestMethod]
        public void AlertsWhenTheDiscCannotBeRead()
        {
            var path = Path.Combine("Volumes", "Disc");

            _discTitleProvider.Detect(path).Returns(DiscKind.BluRay);
            _discTitleProvider.When(x => x.EnumerateTitles(path))
                              .Do(x => throw new InvalidOperationException("bad disc"));

            OpenTypedSource(path);

            _appManager.Received().Alert("Disc Error",
                                         Arg.Is<string>(m => m.Contains("bad disc")),
                                         Severity.Warning);
            Assert.IsFalse(_viewModel.HasDiscTitles);
        }

        [TestMethod]
        public void AlertsWhenTheDiscHasNoTitles()
        {
            var path = Path.Combine("Volumes", "Disc");

            SetupDisc(path, DiscKind.BluRay, new DiscTitle[0]);

            OpenTypedSource(path);

            _appManager.Received().Alert("Disc Error",
                                         "No playable titles were found on this disc.",
                                         Severity.Warning);
            Assert.IsFalse(_viewModel.HasDiscTitles);
        }

        [TestMethod]
        public void AlertsWhenATitleHasNoFiles()
        {
            var path = Path.Combine("Volumes", "Disc");
            var titles = new[]
            {
                CreateTitle("01", new[] { "a.vob" }),
                CreateTitle("02", new string[0])
            };

            SetupDisc(path, DiscKind.Dvd, titles);
            OpenTypedSource(path);
            _viewModel.SelectedDiscTitle = titles[1];

            _appManager.Received().Alert("Empty Title",
                                         Arg.Is<string>(m => m.Contains("02")),
                                         Severity.Warning);
            Assert.AreEqual(0, _viewModel.QueueItems.Count);
        }

        [TestMethod]
        public void HidesDiscTitlesWhenAFileIsOpened()
        {
            var path = Path.Combine("Volumes", "Disc");

            SetupDisc(path, DiscKind.Dvd, new[] { CreateTitle("01", new[] { "a.vob" }) });
            OpenTypedSource(path);
            SelectSource();

            Assert.IsFalse(_viewModel.HasDiscTitles);
            Assert.IsFalse(_viewModel.IsDiscPanelVisible);
        }

        #endregion

        #region Helper Methods

        void SetupEncoders(string ffmpegEncodersOutput)
        {
            _hardwareEncoderDetector.DetectAsync()
                                    .Returns(Task.FromResult(EncoderSupport.Parse(ffmpegEncodersOutput)));
        }

        ListItem FindHardwareOption(HardwareAcceleration acceleration)
        {
            return _viewModel.HardwareAccelerationOptions?.FirstOrDefault(o =>
                object.Equals(o.Value, acceleration));
        }

        void SetupDisc(string path, DiscKind kind, IReadOnlyList<DiscTitle> titles)
        {
            _discTitleProvider.Detect(path).Returns(kind);
            _discTitleProvider.EnumerateTitles(path).Returns(titles);
        }

        static DiscTitle CreateTitle(string id,
                                     string[] files,
                                     TimeSpan? duration = null,
                                     params Chapter[] chapters)
        {
            return new DiscTitle(id, $"Title {id}", files, duration, chapters);
        }

        void OpenTypedSource(string path)
        {
            _viewModel.SourceName = path;
            _viewModel.SourceOpenCommand.Execute(null);
        }

        void SelectSource()
        {
            _viewModel.SourceSelectCommand.Execute(null);
        }

        void Start()
        {
            _viewModel.StartCommand.Execute(null);
        }

        void ApplyTemplate()
        {
            _appManager.TemplateApplied += Raise.Event<Action<string>>(DEFAULT_TEMPLATE_NAME);
        }

        void SaveTemplate()
        {
            _appManager.TemplateSaved += Raise.Event<Action<string>>(DEFAULT_TEMPLATE_NAME);
        }

        TricycleConfig CreateDefaultConfig()
        {
            return new TricycleConfig()
            {
                Video = new VideoConfig()
                {
                    Codecs = new Dictionary<VideoFormat, VideoCodec>()
                    {
                        { VideoFormat.Avc, new VideoCodec() },
                        { VideoFormat.Hevc, new VideoCodec() }
                    }
                },
                Audio = new AudioConfig()
                {
                    Codecs = new Dictionary<AudioFormat, AudioCodec>()
                    {
                        {
                            AudioFormat.Aac,
                            new AudioCodec()
                            {
                                Presets = new AudioPreset[]
                                {
                                    new AudioPreset() { Mixdown = AudioMixdown.Mono }
                                }
                            }
                        }
                    }
                }
            };
        }

        #endregion
    }
}
