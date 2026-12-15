using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Abstractions;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Tricycle.Diagnostics;
using Tricycle.Diagnostics.Utilities;
using Tricycle.Globalization;
using Tricycle.IO;
using Tricycle.IO.Windows;
using Tricycle.Media;
using Tricycle.Media.FFmpeg;
using Tricycle.Media.FFmpeg.Models.Config;
using Tricycle.Media.FFmpeg.Serialization.Argument;
using Tricycle.Models;
using Tricycle.Models.Config;
using Tricycle.Models.Templates;
using Tricycle.UI;
using Tricycle.UI.Localization;
using Tricycle.Utilities;
using Xamarin.Forms;
using Xamarin.Forms.Platform.WPF;
using Xamarin.Forms.Platform.WPF.Controls;
using Container = StructureMap.Container;
using ControlTemplate = System.Windows.Controls.ControlTemplate;
using Menu = System.Windows.Controls.Menu;
using MenuItem = System.Windows.Controls.MenuItem;
using Thickness = System.Windows.Thickness;

namespace Tricycle.UI.Windows
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : FormsApplicationPage
    {
        static readonly Brush MENU_BACKGROUND_BRUSH = new SolidColorBrush(Colors.White);
        static readonly Thickness MENU_BORDER_THICKNESS = new Thickness(0);

        IAppManager _appManager;
        IConfigManager<Dictionary<string, JobTemplate>> _templateManager;
        TextWriterTraceListener _traceListener;
        MenuItem _openFileItem;
        MenuItem _optionsItem;
        MenuItem _previewItem;
        MenuItem _templatesItem;
        MenuItem _saveTemplateItem;
        MenuItem _manageTemplatesItem;

        public MainWindow()
        {
            _appManager = new AppManager(this);

            _appManager.Busy += OnAppStateChanged;
            _appManager.Ready += OnAppStateChanged;
            _appManager.SourceSelected += OnSourceSelected;
            _appManager.ModalOpened += modal => OnAppStateChanged();
            _appManager.ModalClosed += OnAppStateChanged;
            _appManager.QuitConfirmed += Close;

            InitializeAppState();
            InitializeComponent();
            Forms.Init();
            LoadApplication(new UI.App(_appManager));
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            if (_appManager.IsQuitConfirmed)
            {
                if (_traceListener != null)
                {
                    _traceListener.Flush();
                }
            }
            else
            {
                e.Cancel = true;

                _appManager.RaiseQuitting();
            }

            base.OnClosing(e);
        }

        protected override void OnTemplateChanged(ControlTemplate oldTemplate, ControlTemplate newTemplate)
        {
            base.OnTemplateChanged(oldTemplate, newTemplate);

            Dispatcher.BeginInvoke(DispatcherPriority.DataBind, new Action(CreateMenu));
        }

        void CreateMenu()
        {
            var contentContainer = Template.FindName("PART_ContentControl", this) as FormsContentControl;

            if (contentContainer == null)
            {
                return;
            }

            var panel = new StackPanel();
            var menu = new Menu()
            {
                IsMainMenu = true,
                Background = MENU_BACKGROUND_BRUSH,
                BorderThickness = MENU_BORDER_THICKNESS,
                Padding = new Thickness(10, 5, 10, 5),
                FontSize = 14,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Top
            };
            var content = contentContainer.Content as UIElement;

            contentContainer.Content = panel;

            panel.Children.Add(menu);
            panel.Children.Add(content);

            var fileItem = CreateMenuItem(Strings.Get("MenuFile"));

            menu.Items.Add(fileItem);

            _openFileItem = CreateMenuItem(Strings.Get("MenuOpen"));

            _openFileItem.Click += OnOpenFileClick;
            fileItem.Items.Add(_openFileItem);

            var exitItem = CreateMenuItem(Strings.Get("MenuExit"));

            exitItem.Click += (sender, args) => Close();
            fileItem.Items.Add(exitItem);

            var viewItem = CreateMenuItem(Strings.Get("MenuView"));
        
            menu.Items.Add(viewItem);

            _previewItem = CreateMenuItem(Strings.Get("MenuPreview"));
            _previewItem.IsEnabled = false;

            _previewItem.Click += OnPreviewClick;
            viewItem.Items.Add(_previewItem);

            var toolsItem = CreateMenuItem(Strings.Get("MenuTools"));

            menu.Items.Add(toolsItem);

            _optionsItem = CreateMenuItem(Strings.Get("MenuOptions"));

            _optionsItem.Click += OnOptionsClick;
            toolsItem.Items.Add(_optionsItem);

            _templatesItem = CreateMenuItem(Strings.Get("MenuTemplates"));

            menu.Items.Add(_templatesItem);

            _saveTemplateItem = CreateMenuItem(Strings.Get("MenuSaveAs"));
            _saveTemplateItem.IsEnabled = false;

            _saveTemplateItem.Click += OnSaveTemplateClick;
            _templatesItem.Items.Add(_saveTemplateItem);

            _manageTemplatesItem = CreateMenuItem(Strings.Get("MenuManage"));

            _manageTemplatesItem.Click += OnOptionsClick;
            _templatesItem.Items.Add(_manageTemplatesItem);
            _templatesItem.Items.Add(new Separator());

            PopulateTemplateMenu();

            var helpItem = CreateMenuItem(Strings.Get("MenuHelp"));

            menu.Items.Add(helpItem);

            var aboutItem = CreateMenuItem(Strings.Get("MenuAbout"));

            aboutItem.Click += OnAboutClick;
            helpItem.Items.Add(aboutItem);
        }

        void PopulateTemplateMenu()
        {
            if (_templatesItem == null)
            {
                return;
            }

            // There are 3 items that are static
            for (int i = _templatesItem.Items.Count - 1; i > 2; i--)
            {
                _templatesItem.Items.RemoveAt(i);
            }

            foreach (var name in _templateManager.Config.Keys.OrderBy(k => k))
            {
                _templatesItem.Items.Add(CreateTemplateMenuItem(name));
            }

            // Newly created items default to enabled, so re-apply the current state.
            UpdateTemplateMenuItems();
        }

        MenuItem CreateTemplateMenuItem(string name)
        {
            var result = CreateMenuItem(name);

            result.Click += (s, e) => _appManager.RaiseTemplateApplied(name);

            return result;
        }

        MenuItem CreateMenuItem(string header)
        {
            return new MenuItem()
            {
                Background = MENU_BACKGROUND_BRUSH,
                BorderThickness = MENU_BORDER_THICKNESS,
                Header = header
            };
        }

        void ToggleTemplateMenuItems(bool isEnabled)
        {
            // There are 3 items that are static
            for (int i = _templatesItem.Items.Count - 1; i > 2; i--)
            {
                ((MenuItem)_templatesItem.Items[i]).IsEnabled = isEnabled;
            }
        }

        void UpdateTemplateMenuItems()
        {
            if ((_previewItem == null) || (_templatesItem == null))
            {
                return;
            }

            bool isEnabled = _appManager.IsTemplateActionsEnabled();

            _previewItem.IsEnabled = isEnabled;
            _saveTemplateItem.IsEnabled = isEnabled;

            ToggleTemplateMenuItems(isEnabled);
        }

        void InitializeAppState()
        {
            const string FFMPEG_CONFIG_NAME = "ffmpeg.json";
            const string TRICYCLE_CONFIG_NAME = "tricycle.json";
            const string TEMPLATE_CONFIG_NAME = "templates.json";
            const string LAST_USED_CONFIG_NAME = "last-used.json";

            var asm = Assembly.GetExecutingAssembly();

            AppState.AppName = asm.GetCustomAttribute<AssemblyTitleAttribute>()?.Title;
            AppState.AppVersion = asm.GetName().Version;

            string appPath = Path.GetDirectoryName(Process.GetCurrentProcess().MainModule.FileName);
            string assetsPath = Path.Combine(appPath, "Assets");
            string defaultConfigPath = Path.Combine(assetsPath, "Config");
            string ffmpegPath = Path.Combine(assetsPath, "Tools", "FFmpeg");
            string ffmpegFileName = Path.Combine(ffmpegPath, "ffmpeg.exe");
            string appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string localAppDataPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var appPaths = AppPaths.Resolve(appPath,
                                            File.Exists,
                                            Path.Combine(appDataPath, "Tricycle"),
                                            Path.Combine(localAppDataPath, "Tricycle", "Logs"));
            string userConfigPath = appPaths.ConfigDirectory;
            var processCreator = new Func<IProcess>(() => new ProcessWrapper());
            var processRunner = new ProcessRunner(processCreator);
            var fileSystem = new FileSystem();
            var jsonSerializer = new JsonSerializer();
            var ffmpegConfigManager = new FFmpegConfigManager(fileSystem,
                                                              jsonSerializer,
                                                              Path.Combine(defaultConfigPath, FFMPEG_CONFIG_NAME),
                                                              Path.Combine(userConfigPath, FFMPEG_CONFIG_NAME));
            var tricycleConfigManager = new TricycleConfigManager(fileSystem,
                                                                  jsonSerializer,
                                                                  Path.Combine(defaultConfigPath, TRICYCLE_CONFIG_NAME),
                                                                  Path.Combine(userConfigPath, TRICYCLE_CONFIG_NAME));
            _templateManager =
                new FileConfigManager<Dictionary<string, JobTemplate>>(
                    fileSystem,
                    jsonSerializer,
                    Path.Combine(defaultConfigPath, TEMPLATE_CONFIG_NAME),
                    Path.Combine(userConfigPath, TEMPLATE_CONFIG_NAME));
            var lastUsedSettingsManager =
                new FileConfigManager<JobTemplate>(
                    fileSystem,
                    jsonSerializer,
                    Path.Combine(defaultConfigPath, LAST_USED_CONFIG_NAME),
                    Path.Combine(userConfigPath, LAST_USED_CONFIG_NAME));

            ffmpegConfigManager.Load();
            tricycleConfigManager.Load();
            _templateManager.Load();
            lastUsedSettingsManager.Load();

            Strings.Initialize(tricycleConfigManager.Config?.Language, CultureInfo.CurrentUICulture);

            if (tricycleConfigManager.Config.Trace)
            {
                EnableLogging(appPaths.LogDirectory);
            }

            _templateManager.ConfigChanged += config => PopulateTemplateMenu();

            var ffmpegArgumentGenerator = new FFmpegArgumentGenerator(new ArgumentPropertyReflector());
            var hardwareEncoderDetector = new FfmpegHardwareEncoderDetector(ffmpegFileName, processRunner);
            var encoderSupport = hardwareEncoderDetector.DetectAsync().GetAwaiter().GetResult();
            
            AppState.IocContainer = new Container(_ =>
            {
                _.For<IConfigManager<FFmpegConfig>>().Use(ffmpegConfigManager);
                _.For<IConfigManager<TricycleConfig>>().Use(tricycleConfigManager);
                _.For<IConfigManager<Dictionary<string, JobTemplate>>>().Use(_templateManager);
                _.For<IConfigManager<JobTemplate>>().Use(lastUsedSettingsManager);
                _.For<IFileBrowser>().Use<FileBrowser>();
                _.For<IFolderBrowser>().Use<FolderBrowser>();
                _.For<IProcessUtility>().Use(ProcessUtility.Self);
                _.For<IHardwareEncoderDetector>().Use(hardwareEncoderDetector);
                _.For<IDiscTitleProvider>().Use<DiscTitleProvider>();
                _.For<IMediaInspector>().Use(new MediaInspector(Path.Combine(ffmpegPath, "ffprobe.exe"),
                                                                processRunner,
                                                                ProcessUtility.Self,
                                                                jsonSerializer));
                _.For<ICropDetector>().Use(new CropDetector(ffmpegFileName,
                                                            processRunner,
                                                            ffmpegConfigManager,
                                                            ffmpegArgumentGenerator));
                _.For<IInterlaceDetector>().Use(new InterlaceDetector(ffmpegFileName,
                                                                      processRunner,
                                                                      ffmpegArgumentGenerator));
                _.For<IFileSystem>().Use(fileSystem);
                _.For<ITranscodeCalculator>().Use<TranscodeCalculator>();
                _.For<IMediaTranscoder>().Use(new MediaTranscoder(ffmpegFileName,
                                                                  processCreator,
                                                                  ffmpegConfigManager,
                                                                  ffmpegArgumentGenerator,
                                                                  encoderSupport));
                _.For<IDevice>().Use(DeviceWrapper.Self);
                _.For<IAppManager>().Use(_appManager);
                _.For<IPreviewImageGenerator>().Use(new PreviewImageGenerator(ffmpegFileName,
                                                                              processRunner,
                                                                              ffmpegConfigManager,
                                                                              ffmpegArgumentGenerator,
                                                                              fileSystem));
                _.For<ILanguageService>().Use<LanguageService>();
            });
            AppState.DefaultDestinationDirectory =
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Videos");
        }

        void EnableLogging(string userLogPath)
        {
            if (!Directory.Exists(userLogPath))
            {
                try
                {
                    Directory.CreateDirectory(userLogPath);
                }
                catch { }
            }

            if (Directory.Exists(userLogPath))
            {
                string logFileName = Path.Combine(userLogPath, $"tricycle-{DateTime.Now:yyyy-MM-dd}.log");

                _traceListener = new TimestampTextWriterTraceListener(logFileName);

                Trace.Listeners.Add(_traceListener);
                Trace.AutoFlush = true;
            }
        }

        string GetNewTemplateName()
        {
            var templates = _templateManager.Config;
            int i = 0;
            string result;

            do
            {
                string suffix = i > 0 ? $" {i}" : string.Empty;
                result = $"{Strings.Get("NewTemplate")}{suffix}";
                i++;
            }
            while (templates.ContainsKey(result));

            return result;
        }

        void OnAppStateChanged()
        {
            if (_openFileItem == null)
            {
                return;
            }

            bool isAppAvailable = !_appManager.IsBusy && !_appManager.IsModalOpen;

            _openFileItem.IsEnabled = isAppAvailable;
            _optionsItem.IsEnabled = isAppAvailable;
            _manageTemplatesItem.IsEnabled = isAppAvailable;

            UpdateTemplateMenuItems();
        }

        void OnSourceSelected(bool isValid)
        {
            UpdateTemplateMenuItems();
        }

        void OnOpenFileClick(object sender, RoutedEventArgs e)
        {
            var browser = new FileBrowser();
            var result = browser.BrowseToOpen().GetAwaiter().GetResult();

            if (result.Confirmed)
            {
                _appManager.RaiseFileOpened(result.FileName);
            }
        }

        void OnOptionsClick(object sender, RoutedEventArgs e)
        {
            _appManager.RaiseModalOpened(Modal.Config);
        }

        void OnAboutClick(object sender, RoutedEventArgs e)
        {
            var window = new AboutWindow()
            {
                Owner = this
            };

            window.ShowDialog();
        }

        void OnPreviewClick(object sender, RoutedEventArgs e)
        {
            _appManager.RaiseModalOpened(Modal.Preview);
        }

        void OnSaveTemplateClick(object sender, RoutedEventArgs e)
        {
            string name = _appManager.Ask(Strings.Get("SaveTemplate"),
                                          Strings.Get("EnterTemplateName"),
                                          GetNewTemplateName());

            if (name != null)
            {
                name = name.Trim();
                bool overwrite = false;

                if (_templateManager.Config?.ContainsKey(name) == true)
                {
                    overwrite = _appManager.Confirm(Strings.Get("OverwriteTemplate"),
                                                    Strings.Get("OverwriteTemplateMessage"));

                    if (!overwrite)
                    {
                        return;
                    }
                }

                _appManager.RaiseTemplateSaved(name);

                if (!overwrite)
                {
                    PopulateTemplateMenu();
                }
            }
        }
    }
}
