using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Forms = System.Windows.Forms;

namespace VirtualDJPerformanceOptimizer
{
    public partial class MainWindow : Window
    {
        private readonly AutoEnforceService _enforcer;
        private HardwareInfo _hw;
        private Forms.NotifyIcon? _trayIcon;
        private bool _isInitializing = true;
        private bool _forceExit = false;
        private string _activeProfileName = "En Vivo / Cero Picos";
        private bool _hasUnsavedChanges = false;
        private VdjPerformanceProfile? _baseline;
        private string _baselineExe = "";
        private VdjPerformanceProfile? _pendingXmlProfile = null;
        private string? _pendingXmlPath = null;
        private bool _isSavingPendingXml = false;
        private bool _isCheckingUpdates = false;
        private readonly bool _startedInTray;

        private static bool IsValidPositiveInt(string? text, int minVal, int maxVal, out int value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(text))
                return false;
            if (!int.TryParse(text.Trim(), out int parsed))
                return false;
            if (parsed < minVal || parsed > maxVal)
                return false;
            value = parsed;
            return true;
        }

        private bool ValidateNumericInputs(out int preloadMin, out int stemLenMin, out string? errorMessage)
        {
            preloadMin = 10;
            stemLenMin = 8;
            errorMessage = null;

            var errorBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(239, 68, 68));
            var normalBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(52, 56, 66));

            bool preloadOk = IsValidPositiveInt(TxtPreloadMin.Text, 1, 240, out int pVal);
            bool stemOk = IsValidPositiveInt(TxtStemLenMin.Text, 1, 240, out int sVal);

            TxtPreloadMin.BorderBrush = preloadOk ? normalBrush : errorBrush;
            TxtPreloadMin.BorderThickness = preloadOk ? new Thickness(1) : new Thickness(1.5);

            TxtStemLenMin.BorderBrush = stemOk ? normalBrush : errorBrush;
            TxtStemLenMin.BorderThickness = stemOk ? new Thickness(1) : new Thickness(1.5);

            if (!preloadOk && !stemOk)
            {
                errorMessage = Localization.T("ErrInvalidBoth");
                return false;
            }
            if (!preloadOk)
            {
                errorMessage = Localization.T("ErrInvalidPreload");
                return false;
            }
            if (!stemOk)
            {
                errorMessage = Localization.T("ErrInvalidStemLen");
                return false;
            }

            preloadMin = pVal;
            stemLenMin = sVal;
            return true;
        }

        private void NumericTextBox_PreviewTextInput(object sender, System.Windows.Input.TextCompositionEventArgs e)
        {
            foreach (char ch in e.Text)
            {
                if (!char.IsDigit(ch))
                {
                    e.Handled = true;
                    return;
                }
            }
        }

        private async Task ProcessPendingXmlSaveIfAnyAsync()
        {
            if (_pendingXmlProfile == null || string.IsNullOrWhiteSpace(_pendingXmlPath) || _isSavingPendingXml)
                return;

            if (Process.GetProcessesByName("virtualdj").Length > 0)
                return;

            _isSavingPendingXml = true;
            try
            {
                await Task.Delay(500);
                var profileToSave = _pendingXmlProfile;
                string targetPath = _pendingXmlPath;
                _pendingXmlProfile = null;
                _pendingXmlPath = null;

                string backup = VdjConfigEngine.SaveToXmlWithBackup(targetPath, profileToSave);
                _baseline = profileToSave;
                _baselineExe = TxtVdjExePath.Text.Trim();
                _hasUnsavedChanges = false;
                RefreshProfileVisualState();
                TxtFooterStatus.Text = Localization.TF("StatusPendingSaved", backup);
            }
            catch (Exception ex)
            {
                TxtFooterStatus.Text = Localization.TF("StatusPendingSaveErr", ex.Message);
            }
            finally
            {
                _isSavingPendingXml = false;
            }
        }

        public MainWindow(AutoEnforceService enforcer, bool startInTray = false)
        {
            InitializeComponent();
            _enforcer = enforcer;
            _startedInTray = startInTray;
            Localization.SetLanguage(_enforcer.State.Language);
            _hw = HardwareProfiler.Detect();

            SetupTrayIcon();
            PopulateHardwareUI();
            PopulateThreadSelector();

            TxtXmlPath.Text = _enforcer.State.SettingsXmlPath;
            TxtVdjExePath.Text = _enforcer.State.VdjExePath;
            _baselineExe = TxtVdjExePath.Text;
            ChkAutoWatch.IsChecked = _enforcer.State.AutoWatchEnabled;
            ChkStartWithWindows.IsChecked = _enforcer.State.StartWithWindows;

            _enforcer.StatusUpdated += msg =>
            {
                Dispatcher.Invoke(() =>
                {
                    TxtFooterStatus.Text = msg;
                    RefreshVdjStatusBadge();
                });
            };

            _enforcer.VirtualDjExited += () =>
            {
                Dispatcher.Invoke(async () =>
                {
                    RefreshVdjStatusBadge();
                    await ProcessPendingXmlSaveIfAnyAsync();
                });
            };

            LoadCurrentSettingsIntoUI();

            _isInitializing = false;
            ApplyLanguageToUI();
            RefreshProfileVisualState();

            if (_enforcer.State.AutoWatchEnabled)
                _enforcer.StartWatcher();

            RefreshVdjStatusBadge();
            TxtFooterStatus.Text = Localization.T("StatusReady");

            if (startInTray)
            {
                Hide();
                _trayIcon?.ShowBalloonTip(2500, "VDJ Optimizer v1.0",
                    Localization.TF("TrayActiveBalloon", _enforcer.State.AssignedThreads, _enforcer.State.PriorityName),
                    Forms.ToolTipIcon.Info);
            }

            Loaded += async (_, _) => await CheckForUpdatesOnStartupAsync();
        }

        private async Task CheckForUpdatesOnStartupAsync()
        {
            if (_startedInTray) return;
            await Task.Delay(1200);
            var res = await UpdateService.CheckForUpdatesAsync();
            if (res.Success && res.IsUpdateAvailable)
            {
                await PromptAndInstallUpdateAsync(res);
            }
        }

        private async void BtnCheckUpdates_Click(object sender, RoutedEventArgs e)
        {
            if (_isCheckingUpdates) return;
            _isCheckingUpdates = true;
            BtnCheckUpdates.IsEnabled = false;
            BtnCheckUpdates.Content = Localization.T("BtnCheckingUpdates");
            TxtFooterStatus.Text = Localization.T("UpdChecking");

            try
            {
                var res = await UpdateService.CheckForUpdatesAsync();
                if (!res.Success)
                {
                    string errText = Localization.TF("UpdErrorFmt", res.ErrorMessage ?? "Unknown error");
                    TxtFooterStatus.Text = errText;
                    System.Windows.MessageBox.Show(
                        errText,
                        Localization.T("UpdErrorTitle"),
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                if (!res.IsUpdateAvailable)
                {
                    string upToDateMsg = Localization.TF("UpdUpToDate", UpdateService.CurrentVersion);
                    TxtFooterStatus.Text = upToDateMsg;
                    System.Windows.MessageBox.Show(
                        upToDateMsg,
                        Localization.T("UpdUpToDateTitle"),
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                    return;
                }

                await PromptAndInstallUpdateAsync(res);
            }
            finally
            {
                _isCheckingUpdates = false;
                BtnCheckUpdates.IsEnabled = true;
                BtnCheckUpdates.Content = Localization.T("BtnCheckUpdates");
            }
        }

        private async Task PromptAndInstallUpdateAsync(UpdateCheckResult res)
        {
            string title = Localization.TF("UpdAvailableTitle", res.LatestVersion);
            string body = Localization.TF("UpdAvailableBody",
                UpdateService.CurrentVersion,
                res.LatestVersion,
                res.ReleaseNotes);

            var choice = System.Windows.MessageBox.Show(
                body,
                title,
                MessageBoxButton.YesNo,
                MessageBoxImage.Information,
                MessageBoxResult.Yes);

            if (choice != MessageBoxResult.Yes)
                return;

            BtnCheckUpdates.IsEnabled = false;
            try
            {
                if (string.IsNullOrWhiteSpace(res.DownloadUrl))
                {
                    await UpdateService.DownloadAndInstallUpdateAsync(res);
                    TxtFooterStatus.Text = Localization.T("UpdOpenedBrowser");
                    return;
                }

                TxtFooterStatus.Text = Localization.TF("UpdDownloadingFmt", res.LatestVersion, 0);
                await UpdateService.DownloadAndInstallUpdateAsync(res, pct =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        TxtFooterStatus.Text = Localization.TF("UpdDownloadingFmt", res.LatestVersion, pct);
                    });
                });

                TxtFooterStatus.Text = Localization.T("UpdInstalling");
                _forceExit = true;
                System.Windows.Application.Current.Shutdown();
            }
            catch (Exception ex)
            {
                string err = Localization.TF("UpdInstallErrFmt", ex.Message);
                TxtFooterStatus.Text = err;
                System.Windows.MessageBox.Show(
                    err,
                    Localization.T("UpdErrorTitle"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                BtnCheckUpdates.IsEnabled = true;
            }
        }

        private void BtnToggleLanguage_Click(object sender, RoutedEventArgs e)
        {
            string newLang = Localization.ToggleLanguage();
            _enforcer.SetLanguage(newLang);

            _isInitializing = true;
            _hw = HardwareProfiler.Detect();
            PopulateHardwareUI();

            int currentThreads = (CmbThreads.SelectedItem as ComboBoxItem)?.Tag as int? ?? _enforcer.State.AssignedThreads;
            PopulateThreadSelector();
            SelectThreadCount(currentThreads);

            ApplyLanguageToUI();
            SetupTrayIcon();
            RefreshVdjStatusBadge();
            _isInitializing = false;

            RefreshProfileVisualState();
            TxtFooterStatus.Text = Localization.T("StatusReady");
        }

        private void ApplyLanguageToUI()
        {
            BtnToggleLanguage.Content = Localization.IsEnglish ? "🌐 EN" : "🌐 ES";
            BtnToggleLanguage.ToolTip = Localization.T("TipLanguage");

            BtnChangePath.Content = Localization.T("BtnChangePath");
            BtnRestartVdj.Content = Localization.T("BtnRestartVdj");
            BtnRefreshStatus.Content = Localization.T("BtnStatus");
            BtnCheckUpdates.Content = _isCheckingUpdates
                ? Localization.T("BtnCheckingUpdates")
                : Localization.T("BtnCheckUpdates");
            BtnMinimizeToTray.Content = Localization.T("BtnTray");
            BtnMinimizeToTray.ToolTip = Localization.T("TipTray");

            LblCardCpu.Text = Localization.T("CardCpuTitle");
            LblCardGpu.Text = Localization.T("CardGpuTitle");
            LblCardRam.Text = Localization.T("CardRamTitle");
            LblCardDisk.Text = Localization.T("CardDiskTitle");

            LblSecProfiles.Text = Localization.T("SecProfilesTitle");
            TxtBadgeCustom.Text = Localization.T("BadgeCustom");
            LblSelectedProfile.Text = Localization.T("LblSelectedProfile");

            CmbProfLive.Content = Localization.T("ProfileLive");
            CmbProfBalanced.Content = Localization.T("ProfileBalanced");
            CmbProfBatch.Content = Localization.T("ProfileBatch");
            CmbProfMax.Content = Localization.T("ProfileMax");
            CmbProfMyCustom.Content = Localization.T("ProfileMyCustom");
            CmbProfCustom.Content = Localization.T("ProfileCustom");

            BadgeSyncState.ToolTip = Localization.T("TipSyncBadge");

            TxtTitleLive.Text = Localization.T("ProfileLive");
            TxtTitleBalanced.Text = Localization.T("ProfileBalanced");
            TxtTitleBatch.Text = Localization.T("ProfileBatch");
            TxtTitleMax.Text = Localization.T("ProfileMax");

            TxtBadgeRecLive.Text = Localization.T("BadgeRecommendedCard");
            TxtBadgeRecBalanced.Text = Localization.T("BadgeRecommendedCard");
            TxtBadgeRecBatch.Text = Localization.T("BadgeRecommendedCard");
            TxtBadgeRecMax.Text = Localization.T("BadgeRecommendedCard");

            TxtBadgeActLive.Text = Localization.T("BadgeActiveCard");
            TxtBadgeActBalanced.Text = Localization.T("BadgeActiveCard");
            TxtBadgeActBatch.Text = Localization.T("BadgeActiveCard");
            TxtBadgeActMax.Text = Localization.T("BadgeActiveCard");

            BtnPresetLiveAction.Content = Localization.T("BtnSelectLive");
            BtnPresetBalancedAction.Content = Localization.T("BtnSelectBalanced");
            BtnPresetBatchAction.Content = Localization.T("BtnSelectBatch");
            BtnPresetMaxAction.Content = Localization.T("BtnSelectMax");

            TxtDescLive.Text = Localization.T("DescLive");
            TxtDescBalanced.Text = Localization.T("DescBalanced");
            TxtDescBatch.Text = Localization.T("DescBatch");
            TxtDescMax.Text = Localization.T("DescMax");

            LblSecCpu.Text = Localization.T("SecCpuTitle");
            LblThreads.Text = Localization.T("LblThreads");
            HelpThreads.ToolTip = Localization.T("TipThreads");
            LblPriority.Text = Localization.T("LblPriority");
            HelpPriority.ToolTip = Localization.T("TipPriority");

            CmbPrioAboveNormal.Content = Localization.T("PrioAboveNormal");
            CmbPrioNormal.Content = Localization.T("PrioNormal");
            CmbPrioBelowNormal.Content = Localization.T("PrioBelowNormal");
            CmbPrioHigh.Content = Localization.T("PrioHigh");

            LblVdjExe.Text = Localization.T("LblVdjExe");
            BtnSaveMyProfile.Content = Localization.T("BtnSaveMyProfile");
            BtnLoadMyProfile.Content = Localization.T("BtnLoadMyProfile");
            LblAutoOptions.Text = Localization.T("LblAutoOptions");
            ChkAutoWatch.Content = Localization.T("ChkAutoWatch");
            ChkStartWithWindows.Content = Localization.T("ChkStartWin");
            LblActions.Text = Localization.T("LblActions");
            BtnApplyCpuNow.Content = Localization.T("BtnApplyCpuNow");
            BtnApplyCpuNow.ToolTip = Localization.T("TipApplyCpuNow");
            BtnCreateShortcut.Content = Localization.T("BtnCreateShortcut");
            BtnCreateShortcut.ToolTip = Localization.T("TipCreateShortcut");

            LblSecXml.Text = Localization.T("SecXmlTitle");
            LblCardStems.Text = Localization.T("CardStemsTitle");
            LblStemsRealtime.Text = Localization.T("LblStemsRealtime");
            HelpStemsRealtime.ToolTip = Localization.T("TipStemsRealtime");
            CmbStemsRtPrepared.Content = Localization.T("StemsRtPrepared");
            CmbStemsRtAuto.Content = Localization.T("StemsRtAuto");
            CmbStemsRtDisabled.Content = Localization.T("StemsRtDisabled");

            LblStemsGpu.Text = Localization.T("LblStemsGpu");
            HelpStemsGpu.ToolTip = Localization.T("TipStemsGpu");
            CmbStemsGpuAuto.Content = Localization.T("StemsGpuAuto");
            CmbStemsGpuDisabled.Content = Localization.T("StemsGpuDisabled");

            LblStemsSaved.Text = Localization.T("LblStemsSaved");
            HelpStemsSaved.ToolTip = Localization.T("TipStemsSaved");
            CmbStemsSavedManual.Content = Localization.T("StemsSavedManual");
            CmbStemsSavedAuto.Content = Localization.T("StemsSavedAuto");
            CmbStemsSavedDisabled.Content = Localization.T("StemsSavedDisabled");

            LblStemsFix.Text = Localization.T("LblStemsFix");
            HelpStemsFix.ToolTip = Localization.T("TipStemsFix");

            LblPitchQuality.Text = Localization.T("LblPitchQuality");
            HelpPitchQuality.ToolTip = Localization.T("TipPitchQuality");
            CmbPitch1.Content = Localization.T("Pitch1");
            CmbPitch2.Content = Localization.T("Pitch2");
            CmbPitch3.Content = Localization.T("Pitch3");
            CmbPitch4.Content = Localization.T("Pitch4");

            LblScratchQuality.Text = Localization.T("LblScratchQuality");
            HelpScratchQuality.ToolTip = Localization.T("TipScratchQuality");
            CmbScratch14.Content = Localization.T("Scratch14");
            CmbScratch20.Content = Localization.T("Scratch20");
            CmbScratch32.Content = Localization.T("Scratch32");

            ChkUltraLatency.Content = Localization.T("ChkUltraLatency");
            HelpUltraLatency.ToolTip = Localization.T("TipUltraLatency");

            LblCardTrack.Text = Localization.T("CardTrackTitle");
            LblSongLoadPrio.Text = Localization.T("LblSongLoadPrio");
            HelpSongLoadPrio.ToolTip = Localization.T("TipSongLoadPrio");
            CmbSongLoadIdle.Content = Localization.T("SongLoadIdle");
            CmbSongLoadLow.Content = Localization.T("SongLoadLow");
            CmbSongLoadNormal.Content = Localization.T("SongLoadNormal");
            CmbSongLoadHigh.Content = Localization.T("SongLoadHigh");

            LblPreloadMin.Text = Localization.T("LblPreloadMin");
            HelpPreloadMin.ToolTip = Localization.T("TipPreloadMin");
            LblStemLenMin.Text = Localization.T("LblStemLenMin");
            HelpStemLenMin.ToolTip = Localization.T("TipStemLenMin");

            LblSkinGpu.Text = Localization.T("LblSkinGpu");
            HelpSkinGpu.ToolTip = Localization.T("TipSkinGpu");
            CmbSkinGpuLow.Content = Localization.T("SkinGpuLow");
            CmbSkinGpuAuto.Content = Localization.T("SkinGpuAuto");
            CmbSkinGpuHigh.Content = Localization.T("SkinGpuHigh");

            LblSkinFps.Text = Localization.T("LblSkinFps");
            HelpSkinFps.ToolTip = Localization.T("TipSkinFps");
            CmbSkinFps30.Content = Localization.T("SkinFps30");
            CmbSkinFps60.Content = Localization.T("SkinFps60");
            CmbSkinFps144.Content = Localization.T("SkinFps144");

            LblCoverDownload.Text = Localization.T("LblCoverDownload");
            HelpCoverDownload.ToolTip = Localization.T("TipCoverDownload");
            CmbCoverNo.Content = Localization.T("CoverNo");
            CmbCoverYes.Content = Localization.T("CoverYes");

            ChkGetTagsAuto.Content = Localization.T("ChkGetTagsAuto");
            HelpGetTagsAuto.ToolTip = Localization.T("TipGetTagsAuto");
            ChkAnalyzeOnView.Content = Localization.T("ChkAnalyzeOnView");
            HelpAnalyzeOnView.ToolTip = Localization.T("TipAnalyzeOnView");
            ChkFasterStartup.Content = Localization.T("ChkFasterStartup");
            HelpFasterStartup.ToolTip = Localization.T("TipFasterStartup");

            BtnReloadXml.Content = Localization.T("BtnReloadXml");
            BtnReloadXml.ToolTip = Localization.T("TipReloadXml");
            BtnRestoreBackup.Content = Localization.T("BtnRestoreBackup");
            BtnRestoreBackup.ToolTip = Localization.T("TipRestoreBackup");
            BtnSaveChanges.Content = Localization.T("BtnSaveChanges");
            BtnSaveAndLaunch.Content = Localization.T("BtnSaveAndLaunch");
        }

        private void SetupTrayIcon()
        {
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
                _trayIcon = null;
            }

            System.Drawing.Icon appIcon = System.Drawing.SystemIcons.Application;
            try
            {
                var uri = new Uri("pack://application:,,,/app_icon.ico", UriKind.Absolute);
                var streamInfo = System.Windows.Application.GetResourceStream(uri);
                if (streamInfo?.Stream != null)
                {
                    appIcon = new System.Drawing.Icon(streamInfo.Stream);
                }
                else
                {
                    string? exePath = Environment.ProcessPath;
                    if (!string.IsNullOrWhiteSpace(exePath) && File.Exists(exePath))
                    {
                        appIcon = System.Drawing.Icon.ExtractAssociatedIcon(exePath) ?? System.Drawing.SystemIcons.Application;
                    }
                }
            }
            catch { }

            var menu = new Forms.ContextMenuStrip();
            menu.Items.Add(Localization.T("TrayOpen"), null, (_, _) => ShowFromTray());
            menu.Items.Add(Localization.T("TrayApplyNow"), null, (_, _) =>
            {
                var res = _enforcer.ApplyToRunningInstances();
                string trayMsg = res.ProcessCount > 0
                    ? res.FormatSummary(_enforcer.State.AssignedThreads, _enforcer.State.PriorityName)
                    : Localization.T("TrayVdjNotOpen");
                if (trayMsg.Length > 240) trayMsg = trayMsg.Substring(0, 237) + "...";
                _trayIcon?.ShowBalloonTip(2000, "VDJ Optimizer", trayMsg, Forms.ToolTipIcon.Info);
            });
            menu.Items.Add(Localization.T("TrayLaunchVdj"), null, async (_, _) => await RestartOrStartVdjAsync());
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add(Localization.T("TrayExit"), null, (_, _) =>
            {
                _forceExit = true;
                System.Windows.Application.Current.Shutdown();
            });

            _trayIcon = new Forms.NotifyIcon
            {
                Icon = appIcon,
                Text = "VDJ Optimizer v1.0",
                ContextMenuStrip = menu,
                Visible = true
            };
            _trayIcon.DoubleClick += (_, _) => ShowFromTray();
        }

        private void ShowFromTray()
        {
            Show();
            WindowState = WindowState.Normal;
            Activate();
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            if (!_forceExit && ChkAutoWatch.IsChecked == true)
            {
                e.Cancel = true;
                Hide();
                _trayIcon?.ShowBalloonTip(2200,
                    Localization.T("TrayBgTitle"),
                    Localization.T("TrayBgBody"),
                    Forms.ToolTipIcon.Info);
                return;
            }

            _trayIcon?.Dispose();
            _enforcer.Dispose();
            base.OnClosing(e);
        }

        private void PopulateHardwareUI()
        {
            TxtCpuInfo.Text = Localization.TF("CpuInfoFmt", _hw.CpuName, _hw.PhysicalCores, _hw.LogicalThreads);
            TxtGpuInfo.Text = _hw.GpuName;
            TxtRamInfo.Text = Localization.TF("RamInfoFmt", _hw.TotalRamGb, _hw.AvailableRamGb);
            TxtDiskInfo.Text = Localization.TF("DiskInfoFmt", _hw.SystemDriveLetter, _hw.FreeSpaceGb);
            SetRichRecommendation(_hw.Recommendation);
            TxtRecommendedBadge.Text = Localization.TF("RecommendedBadge", Localization.LocalizeProfileName(_hw.RecommendedProfileName));

            BadgeRecLive.Visibility = _hw.RecommendedProfileName == "En Vivo / Cero Picos" ? Visibility.Visible : Visibility.Collapsed;
            BadgeRecBalanced.Visibility = _hw.RecommendedProfileName == "Equilibrado / Stream" ? Visibility.Visible : Visibility.Collapsed;
            BadgeRecBatch.Visibility = _hw.RecommendedProfileName == "Preparación Batch" ? Visibility.Visible : Visibility.Collapsed;
            BadgeRecMax.Visibility = _hw.RecommendedProfileName == "Calidad Máxima" ? Visibility.Visible : Visibility.Collapsed;

            int liveT = Math.Max(2, (int)Math.Round(_hw.LogicalThreads * 0.25));
            int balT = Math.Max(4, (int)Math.Round(_hw.LogicalThreads * 0.50));
            int batT = Math.Max(4, (int)Math.Round(_hw.LogicalThreads * 0.75));
            int maxT = _hw.LogicalThreads;

            TxtSubLive.Text = Localization.TF("SubLiveFmt", liveT, maxT);
            TxtSubBalanced.Text = Localization.TF("SubBalancedFmt", balT, maxT);
            TxtSubBatch.Text = Localization.TF("SubBatchFmt", batT, maxT);
            TxtSubMax.Text = Localization.TF("SubMaxFmt", maxT, maxT);
        }

        private void SetRichRecommendation(string rec)
        {
            TxtHardwareRec.Inlines.Clear();
            var emph = new SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 255, 255));
            string[] lines = rec.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                if (i > 0) TxtHardwareRec.Inlines.Add(new LineBreak());
                foreach (string part in Regex.Split(lines[i], @"('[^']+'|\d+%)"))
                {
                    if (part.Length == 0) continue;
                    var run = new Run(part);
                    if (Regex.IsMatch(part, @"^('[^']+'|\d+%)$"))
                    {
                        run.FontWeight = FontWeights.Bold;
                        run.Foreground = emph;
                    }
                    TxtHardwareRec.Inlines.Add(run);
                }
            }
        }

        private void PopulateThreadSelector()
        {
            CmbThreads.Items.Clear();
            int max = Math.Min(64, _hw.LogicalThreads);
            for (int i = 2; i <= max; i += (max > 16 ? 2 : 1))
            {
                int pct = (int)Math.Round((i / (double)max) * 100);
                CmbThreads.Items.Add(new ComboBoxItem
                {
                    Tag = i,
                    Content = Localization.TF("ThreadsItemFmt", i, pct)
                });
            }
            SelectThreadCount(_enforcer.State.AssignedThreads);
            SelectComboByTag(CmbPriority, _enforcer.State.PriorityName);
        }

        private void SelectThreadCount(int target)
        {
            ComboBoxItem? best = null;
            int bestDiff = int.MaxValue;
            foreach (ComboBoxItem item in CmbThreads.Items)
            {
                if (item.Tag is int val)
                {
                    int diff = Math.Abs(val - target);
                    if (diff < bestDiff)
                    {
                        bestDiff = diff;
                        best = item;
                    }
                }
            }
            if (best != null)
                CmbThreads.SelectedItem = best;
        }

        private static void SelectComboByTag(System.Windows.Controls.ComboBox cmb, string tagValue)
        {
            foreach (ComboBoxItem item in cmb.Items)
            {
                if (string.Equals(item.Tag?.ToString(), tagValue, StringComparison.OrdinalIgnoreCase))
                {
                    cmb.SelectedItem = item;
                    return;
                }
            }
            if (cmb.Items.Count > 0)
                cmb.SelectedIndex = 0;
        }

        private static bool ProfilesEqual(VdjPerformanceProfile a, VdjPerformanceProfile b)
        {
            return a.AssignedThreads == b.AssignedThreads &&
                   string.Equals(a.PriorityName, b.PriorityName, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(a.StemsRealtimeSeparation, b.StemsRealtimeSeparation, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(a.StemsGPU, b.StemsGPU, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(a.StemsSavedStems, b.StemsSavedStems, StringComparison.OrdinalIgnoreCase) &&
                   a.StemsFixDontUseGpu == b.StemsFixDontUseGpu &&
                   a.StemsFixLowerPriority == b.StemsFixLowerPriority &&
                   a.StemsFixReducedQuality == b.StemsFixReducedQuality &&
                   string.Equals(a.PitchQuality, b.PitchQuality, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(a.ScratchFilterQuality, b.ScratchFilterQuality, StringComparison.OrdinalIgnoreCase) &&
                   a.UltraLatency == b.UltraLatency &&
                   string.Equals(a.SongLoadPriority, b.SongLoadPriority, StringComparison.OrdinalIgnoreCase) &&
                   a.MaxPreloadLength == b.MaxPreloadLength &&
                   a.MaxStemLength == b.MaxStemLength &&
                   string.Equals(a.SkinUseLowPowerGPU, b.SkinUseLowPowerGPU, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(a.SkinFPS, b.SkinFPS, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(a.CoverDownload, b.CoverDownload, StringComparison.OrdinalIgnoreCase) &&
                   a.GetTagsAuto == b.GetTagsAuto &&
                   a.AnalyzeSongsOnView == b.AnalyzeSongsOnView &&
                   a.ExperimentalFasterStartup == b.ExperimentalFasterStartup;
        }

        private string? DetectMatchingPresetName(VdjPerformanceProfile current)
        {
            if (ProfilesEqual(current, VdjConfigEngine.CreatePresetLive(_hw.LogicalThreads)))
                return "En Vivo / Cero Picos";
            if (ProfilesEqual(current, VdjConfigEngine.CreatePresetBalanced(_hw.LogicalThreads)))
                return "Equilibrado / Stream";
            if (ProfilesEqual(current, VdjConfigEngine.CreatePresetBatch(_hw.LogicalThreads)))
                return "Preparación Batch";
            if (ProfilesEqual(current, VdjConfigEngine.CreatePresetMaxQuality(_hw.LogicalThreads)))
                return "Calidad Máxima";
            return null;
        }

        private void RefreshProfileVisualState()
        {
            if (_isInitializing) return;

            var current = ReadProfileFromUI();
            var diff = BuildDiffLines(current);
            _hasUnsavedChanges = diff.Count > 0;
            string? exactPreset = DetectMatchingPresetName(current);

            if (exactPreset != null)
            {
                _activeProfileName = exactPreset;
            }
            else if (string.IsNullOrWhiteSpace(_activeProfileName) ||
                     _activeProfileName == "En Vivo / Cero Picos" ||
                     _activeProfileName == "Equilibrado / Stream" ||
                     _activeProfileName == "Preparación Batch" ||
                     _activeProfileName == "Calidad Máxima")
            {
                _activeProfileName = "Configuración Personalizada";
            }

            SelectComboByTag(CmbProfileSelector, _activeProfileName);

            var defaultBorder = new SolidColorBrush(System.Windows.Media.Color.FromRgb(42, 45, 54));
            var activeBorder = new SolidColorBrush(System.Windows.Media.Color.FromRgb(225, 29, 72));
            var neutralBtnBg = new SolidColorBrush(System.Windows.Media.Color.FromRgb(35, 38, 47));
            var neutralBtnBorder = new SolidColorBrush(System.Windows.Media.Color.FromRgb(56, 60, 71));
            var activeBtnBg = new SolidColorBrush(System.Windows.Media.Color.FromRgb(225, 29, 72));
            var activeBtnBorder = new SolidColorBrush(System.Windows.Media.Color.FromRgb(251, 113, 133));
            var whiteFg = new SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 255, 255));
            var lightFg = new SolidColorBrush(System.Windows.Media.Color.FromRgb(244, 244, 246));

            bool isLive = exactPreset == "En Vivo / Cero Picos";
            bool isBalanced = exactPreset == "Equilibrado / Stream";
            bool isBatch = exactPreset == "Preparación Batch";
            bool isMax = exactPreset == "Calidad Máxima";

            var defaultBg = new SolidColorBrush(System.Windows.Media.Color.FromRgb(25, 27, 32));
            var activeBg = new SolidColorBrush(System.Windows.Media.Color.FromRgb(36, 21, 27));
            CardPresetLive.Background = isLive ? activeBg : defaultBg;
            CardPresetBalanced.Background = isBalanced ? activeBg : defaultBg;
            CardPresetBatch.Background = isBatch ? activeBg : defaultBg;
            CardPresetMax.Background = isMax ? activeBg : defaultBg;

            CardPresetLive.BorderBrush = isLive ? activeBorder : defaultBorder;
            CardPresetBalanced.BorderBrush = isBalanced ? activeBorder : defaultBorder;
            CardPresetBatch.BorderBrush = isBatch ? activeBorder : defaultBorder;
            CardPresetMax.BorderBrush = isMax ? activeBorder : defaultBorder;

            BadgeActiveLive.Visibility = isLive ? Visibility.Visible : Visibility.Collapsed;
            BadgeActiveBalanced.Visibility = isBalanced ? Visibility.Visible : Visibility.Collapsed;
            BadgeActiveBatch.Visibility = isBatch ? Visibility.Visible : Visibility.Collapsed;
            BadgeActiveMax.Visibility = isMax ? Visibility.Visible : Visibility.Collapsed;

            BtnPresetLiveAction.Background = isLive ? activeBtnBg : neutralBtnBg;
            BtnPresetLiveAction.BorderBrush = isLive ? activeBtnBorder : neutralBtnBorder;
            BtnPresetLiveAction.Foreground = isLive ? whiteFg : lightFg;

            BtnPresetBalancedAction.Background = isBalanced ? activeBtnBg : neutralBtnBg;
            BtnPresetBalancedAction.BorderBrush = isBalanced ? activeBtnBorder : neutralBtnBorder;
            BtnPresetBalancedAction.Foreground = isBalanced ? whiteFg : lightFg;

            BtnPresetBatchAction.Background = isBatch ? activeBtnBg : neutralBtnBg;
            BtnPresetBatchAction.BorderBrush = isBatch ? activeBtnBorder : neutralBtnBorder;
            BtnPresetBatchAction.Foreground = isBatch ? whiteFg : lightFg;

            BtnPresetMaxAction.Background = isMax ? activeBtnBg : neutralBtnBg;
            BtnPresetMaxAction.BorderBrush = isMax ? activeBtnBorder : neutralBtnBorder;
            BtnPresetMaxAction.Foreground = isMax ? whiteFg : lightFg;

            bool isCustom = exactPreset == null;
            BadgeCustomProfile.Visibility = isCustom ? Visibility.Visible : Visibility.Collapsed;
            TxtProfileHint.Text = isCustom
                ? Localization.T("HintCustomProfile")
                : Localization.TF("HintActiveProfile", Localization.LocalizeProfileName(exactPreset!));

            var amber = System.Windows.Media.Color.FromRgb(245, 158, 11);
            var green = System.Windows.Media.Color.FromRgb(16, 185, 129);
            if (_hasUnsavedChanges)
            {
                BadgeSyncState.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(69, 26, 3));
                BadgeSyncState.BorderBrush = new SolidColorBrush(amber);
                TxtSyncState.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(253, 230, 138));
                TxtSyncState.Text = Localization.T("SyncUnsaved");
                DotDirty.Fill = new SolidColorBrush(amber);
                TxtDirty.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(253, 230, 138));
                TxtDirty.Text = diff.Count == 1
                    ? Localization.T("DirtyOne")
                    : Localization.TF("DirtyManyFmt", diff.Count);
                DotDiff.Fill = new SolidColorBrush(amber);
                TxtDiffHeader.Text = Localization.TF("DiffPendingFmt", diff.Count);
                TxtDiffBody.Text = string.Join("\n", diff);
                Title = "VDJ Optimizer v1.0 *";
            }
            else
            {
                BadgeSyncState.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(6, 78, 59));
                BadgeSyncState.BorderBrush = new SolidColorBrush(green);
                TxtSyncState.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(110, 231, 183));
                TxtSyncState.Text = Localization.T("SyncSaved");
                DotDirty.Fill = new SolidColorBrush(green);
                TxtDirty.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(110, 231, 183));
                TxtDirty.Text = Localization.T("DirtyAllSaved");
                DotDiff.Fill = new SolidColorBrush(green);
                TxtDiffHeader.Text = Localization.T("DiffNone");
                TxtDiffBody.Text = "";
                Title = "VDJ Optimizer v1.0";
            }
            BtnSaveChanges.IsEnabled = _hasUnsavedChanges;

            bool usingRecommended = exactPreset == _hw.RecommendedProfileName;
            BtnApplyRecommended.IsEnabled = !usingRecommended;
            BtnApplyRecommended.Content = usingRecommended
                ? Localization.T("BtnRecommendedInUse")
                : Localization.T("BtnUseRecommended");
        }

        private static string Fmt(object? v) => v switch
        {
            bool b => b ? (Localization.IsEnglish ? "Yes" : "Sí") : "No",
            null => "—",
            _ => v.ToString() ?? "—"
        };

        private List<string> BuildDiffLines(VdjPerformanceProfile cur)
        {
            var list = new List<string>();
            if (_baseline == null) return list;
            var b = _baseline;
            bool en = Localization.IsEnglish;

            void D(string label, object? before, object? after)
            {
                if (!string.Equals(Fmt(before), Fmt(after), StringComparison.OrdinalIgnoreCase))
                    list.Add($"• {label}: {Fmt(before)} → {Fmt(after)}");
            }

            D(en ? "Assigned threads" : "Hilos asignados", b.AssignedThreads, cur.AssignedThreads);
            D(en ? "Process priority" : "Prioridad de proceso", b.PriorityName, cur.PriorityName);
            D("stemsRealtimeSeparation", b.StemsRealtimeSeparation, cur.StemsRealtimeSeparation);
            D("stemsGPU", b.StemsGPU, cur.StemsGPU);
            D("stemsSavedStems", b.StemsSavedStems, cur.StemsSavedStems);
            D("stemsFix · Don't use GPU", b.StemsFixDontUseGpu, cur.StemsFixDontUseGpu);
            D("stemsFix · Lower priority", b.StemsFixLowerPriority, cur.StemsFixLowerPriority);
            D("stemsFix · Reduced quality", b.StemsFixReducedQuality, cur.StemsFixReducedQuality);
            D("pitchQuality", b.PitchQuality, cur.PitchQuality);
            D("scratchFilterQuality", b.ScratchFilterQuality, cur.ScratchFilterQuality);
            D("ultraLatency", b.UltraLatency, cur.UltraLatency);
            D("songLoadPriority", b.SongLoadPriority, cur.SongLoadPriority);
            D(en ? "RAM preload limit (min)" : "Límite precarga RAM (min)", b.MaxPreloadLength, cur.MaxPreloadLength);
            D(en ? "Stems max length (min)" : "Límite longitud Stems (min)", b.MaxStemLength, cur.MaxStemLength);
            D("skinUseLowPowerGPU", b.SkinUseLowPowerGPU, cur.SkinUseLowPowerGPU);
            D("skinFPS", b.SkinFPS, cur.SkinFPS);
            D("coverDownload", b.CoverDownload, cur.CoverDownload);
            D("getTagsAuto", b.GetTagsAuto, cur.GetTagsAuto);
            D("analyzeSongsOnView", b.AnalyzeSongsOnView, cur.AnalyzeSongsOnView);
            D("experimentalFasterStartup", b.ExperimentalFasterStartup, cur.ExperimentalFasterStartup);

            if (!string.Equals(_baselineExe, TxtVdjExePath.Text, StringComparison.OrdinalIgnoreCase))
                list.Add(en
                    ? $"• virtualdj.exe path: {_baselineExe} → {TxtVdjExePath.Text}"
                    : $"• Ruta de virtualdj.exe: {_baselineExe} → {TxtVdjExePath.Text}");

            return list;
        }

        private void AnySettingChanged(object sender, RoutedEventArgs e)
        {
            if (_isInitializing) return;
            RefreshProfileVisualState();
        }

        private void AnySettingChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isInitializing) return;
            RefreshProfileVisualState();
        }

        private void AnySettingChanged(object sender, TextChangedEventArgs e)
        {
            if (_isInitializing) return;
            if (!ValidateNumericInputs(out _, out _, out string? err) && !string.IsNullOrWhiteSpace(err))
                TxtFooterStatus.Text = err;
            RefreshProfileVisualState();
        }

        private void CmbProfileSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isInitializing) return;
            string? selected = (CmbProfileSelector.SelectedItem as ComboBoxItem)?.Tag?.ToString();
            if (string.IsNullOrWhiteSpace(selected) || selected == _activeProfileName)
                return;

            if (selected == "En Vivo / Cero Picos")
                ApplyPreset(VdjConfigEngine.CreatePresetLive(_hw.LogicalThreads));
            else if (selected == "Equilibrado / Stream")
                ApplyPreset(VdjConfigEngine.CreatePresetBalanced(_hw.LogicalThreads));
            else if (selected == "Preparación Batch")
                ApplyPreset(VdjConfigEngine.CreatePresetBatch(_hw.LogicalThreads));
            else if (selected == "Calidad Máxima")
                ApplyPreset(VdjConfigEngine.CreatePresetMaxQuality(_hw.LogicalThreads));
            else if (selected == "Mi Perfil Personalizado")
            {
                var custom = _enforcer.LoadCustomProfile();
                if (custom != null)
                {
                    ApplyProfileToUI(custom);
                    RefreshProfileVisualState();
                    TxtFooterStatus.Text = Localization.T("StatusCustomLoaded");
                }
                else
                {
                    TxtFooterStatus.Text = Localization.T("StatusNoCustom");
                    SelectComboByTag(CmbProfileSelector, _activeProfileName);
                }
            }
        }

        private void LoadCurrentSettingsIntoUI()
        {
            var profile = VdjConfigEngine.LoadFromXml(TxtXmlPath.Text, _hw.LogicalThreads);
            profile.AssignedThreads = _enforcer.State.AssignedThreads;
            profile.PriorityName = _enforcer.State.PriorityName;
            profile.Name = _enforcer.State.ActiveProfileName;
            ApplyProfileToUI(profile);
            _baseline = ReadProfileFromUI();
            _baselineExe = TxtVdjExePath.Text;
            RefreshProfileVisualState();
        }

        private void ApplyProfileToUI(VdjPerformanceProfile p)
        {
            _activeProfileName = p.Name;

            SelectThreadCount(p.AssignedThreads);
            SelectComboByTag(CmbPriority, p.PriorityName);

            SelectComboByTag(CmbStemsRealtime, p.StemsRealtimeSeparation);
            SelectComboByTag(CmbStemsGpu, p.StemsGPU);
            SelectComboByTag(CmbStemsSaved, p.StemsSavedStems);

            ChkFixNoGpu.IsChecked = p.StemsFixDontUseGpu;
            ChkFixLowerPrio.IsChecked = p.StemsFixLowerPriority;
            ChkFixReducedQual.IsChecked = p.StemsFixReducedQuality;

            SelectComboByTag(CmbPitchQuality, p.PitchQuality);
            SelectComboByTag(CmbScratchQuality, p.ScratchFilterQuality);
            ChkUltraLatency.IsChecked = p.UltraLatency;

            SelectComboByTag(CmbSongLoadPriority, p.SongLoadPriority);
            TxtPreloadMin.Text = p.MaxPreloadLength.ToString();
            TxtStemLenMin.Text = p.MaxStemLength.ToString();
            ValidateNumericInputs(out _, out _, out _);
            SelectComboByTag(CmbSkinGpu, p.SkinUseLowPowerGPU);
            SelectComboByTag(CmbSkinFps, p.SkinFPS);
            SelectComboByTag(CmbCoverDownload, p.CoverDownload);

            ChkGetTagsAuto.IsChecked = p.GetTagsAuto;
            ChkAnalyzeOnView.IsChecked = p.AnalyzeSongsOnView;
            ChkFasterStartup.IsChecked = p.ExperimentalFasterStartup;

            RefreshProfileVisualState();
        }

        private VdjPerformanceProfile ReadProfileFromUI()
        {
            int threads = (CmbThreads.SelectedItem as ComboBoxItem)?.Tag as int? ?? 6;
            string prio = (CmbPriority.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "AboveNormal";

            int preload = IsValidPositiveInt(TxtPreloadMin.Text, 1, 240, out int pParsed) ? pParsed : -1;
            int stemLen = IsValidPositiveInt(TxtStemLenMin.Text, 1, 240, out int sParsed) ? sParsed : -1;

            return new VdjPerformanceProfile
            {
                Name = _activeProfileName,
                AssignedThreads = threads,
                PriorityName = prio,
                StemsRealtimeSeparation = (CmbStemsRealtime.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "Prepared",
                StemsGPU = (CmbStemsGpu.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "Automatic",
                StemsSavedStems = (CmbStemsSaved.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "Manual",
                StemsFixDontUseGpu = ChkFixNoGpu.IsChecked == true,
                StemsFixLowerPriority = ChkFixLowerPrio.IsChecked == true,
                StemsFixReducedQuality = ChkFixReducedQual.IsChecked == true,
                PitchQuality = (CmbPitchQuality.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "1",
                ScratchFilterQuality = (CmbScratchQuality.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "14",
                UltraLatency = ChkUltraLatency.IsChecked == true,
                SongLoadPriority = (CmbSongLoadPriority.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "idle",
                MaxPreloadLength = preload,
                MaxStemLength = stemLen,
                SkinUseLowPowerGPU = (CmbSkinGpu.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "Low Power",
                SkinFPS = (CmbSkinFps.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "30",
                CoverDownload = (CmbCoverDownload.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "no",
                GetTagsAuto = ChkGetTagsAuto.IsChecked == true,
                AnalyzeSongsOnView = ChkAnalyzeOnView.IsChecked == true,
                ExperimentalFasterStartup = ChkFasterStartup.IsChecked == true
            };
        }

        private void RefreshVdjStatusBadge()
        {
            var procs = Process.GetProcessesByName("virtualdj");
            if (procs.Length > 0)
            {
                BadgeVdjStatus.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(47, 17, 26));
                BadgeVdjStatus.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(225, 29, 72));
                TxtVdjStatus.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(253, 164, 175));
                TxtVdjStatus.Text = Localization.TF("VdjRunningBadge", procs[0].Id);
                foreach (var p in procs) p.Dispose();
            }
            else
            {
                BadgeVdjStatus.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(6, 78, 59));
                BadgeVdjStatus.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(16, 185, 129));
                TxtVdjStatus.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(110, 231, 183));
                TxtVdjStatus.Text = Localization.T("VdjClosedBadge");
            }
        }

        private bool SaveAllSettings(out string statusMessage, bool queueIfVdjRunning = false)
        {
            if (!ValidateNumericInputs(out int preloadMin, out int stemLenMin, out string? valErr))
            {
                statusMessage = valErr ?? Localization.T("ErrFixNumeric");
                return false;
            }

            var profile = ReadProfileFromUI();
            profile.MaxPreloadLength = preloadMin;
            profile.MaxStemLength = stemLenMin;

            ApplyResult applyRes = _enforcer.UpdateRule(
                profile.AssignedThreads,
                profile.PriorityName,
                profile.Name,
                TxtVdjExePath.Text,
                TxtXmlPath.Text,
                ChkAutoWatch.IsChecked == true);

            string enforceSummary = applyRes.FormatSummary(profile.AssignedThreads, profile.PriorityName);
            bool en = Localization.IsEnglish;

            try
            {
                if (Process.GetProcessesByName("virtualdj").Length > 0)
                {
                    if (queueIfVdjRunning)
                    {
                        _pendingXmlProfile = profile;
                        _pendingXmlPath = TxtXmlPath.Text;
                        statusMessage = en
                            ? $"{enforceSummary} | XML save queued: will be written automatically when VirtualDJ closes."
                            : $"{enforceSummary} | Guardado XML pendiente: se escribirá automáticamente cuando cierres VirtualDJ.";
                        return true;
                    }

                    var answer = System.Windows.MessageBox.Show(
                        Localization.T("VdjRunningQueueMsg"),
                        Localization.T("VdjRunningTitle"),
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Question);

                    if (answer == MessageBoxResult.Yes)
                    {
                        _pendingXmlProfile = profile;
                        _pendingXmlPath = TxtXmlPath.Text;
                        statusMessage = en
                            ? $"{enforceSummary} | XML save queued: will save when VirtualDJ closes."
                            : $"{enforceSummary} | Guardado XML en espera: se guardará al cerrar VirtualDJ.";
                        return true;
                    }

                    statusMessage = en
                        ? $"{enforceSummary} | XML not written because VirtualDJ is still running."
                        : $"{enforceSummary} | XML no escrito porque VirtualDJ sigue abierto.";
                    return false;
                }

                _pendingXmlProfile = null;
                _pendingXmlPath = null;
                string backup = VdjConfigEngine.SaveToXmlWithBackup(TxtXmlPath.Text, profile);
                _baseline = profile;
                _baselineExe = TxtVdjExePath.Text.Trim();
                _hasUnsavedChanges = false;
                RefreshProfileVisualState();
                statusMessage = en
                    ? $"{enforceSummary} | XML saved (Backup: {backup})."
                    : $"{enforceSummary} | XML guardado (Respaldo: {backup}).";
                return true;
            }
            catch (Exception ex)
            {
                statusMessage = en
                    ? $"{enforceSummary} | Error saving XML: {ex.Message}"
                    : $"{enforceSummary} | Error al guardar XML: {ex.Message}";
                return false;
            }
        }

        private void ApplyPreset(VdjPerformanceProfile preset)
        {
            ApplyProfileToUI(preset);
            RefreshProfileVisualState();
            TxtFooterStatus.Text = Localization.TF("StatusProfileSelected", Localization.LocalizeProfileName(preset.Name));
        }

        private void BtnApplyRecommended_Click(object sender, RoutedEventArgs e)
        {
            if (_hw.RecommendedProfileName.Contains("Calidad", StringComparison.OrdinalIgnoreCase))
                ApplyPreset(VdjConfigEngine.CreatePresetMaxQuality(_hw.LogicalThreads));
            else if (_hw.RecommendedProfileName.Contains("Batch", StringComparison.OrdinalIgnoreCase))
                ApplyPreset(VdjConfigEngine.CreatePresetBatch(_hw.LogicalThreads));
            else if (_hw.RecommendedProfileName.Contains("Equilibrado", StringComparison.OrdinalIgnoreCase))
                ApplyPreset(VdjConfigEngine.CreatePresetBalanced(_hw.LogicalThreads));
            else
                ApplyPreset(VdjConfigEngine.CreatePresetLive(_hw.LogicalThreads));
        }

        private void BtnPresetLive_Click(object sender, RoutedEventArgs e) =>
            ApplyPreset(VdjConfigEngine.CreatePresetLive(_hw.LogicalThreads));

        private void BtnPresetBalanced_Click(object sender, RoutedEventArgs e) =>
            ApplyPreset(VdjConfigEngine.CreatePresetBalanced(_hw.LogicalThreads));

        private void BtnPresetBatch_Click(object sender, RoutedEventArgs e) =>
            ApplyPreset(VdjConfigEngine.CreatePresetBatch(_hw.LogicalThreads));

        private void BtnPresetMax_Click(object sender, RoutedEventArgs e) =>
            ApplyPreset(VdjConfigEngine.CreatePresetMaxQuality(_hw.LogicalThreads));

        private void ChkAutoWatch_Changed(object sender, RoutedEventArgs e)
        {
            if (_isInitializing) return;
            var p = ReadProfileFromUI();
            _enforcer.UpdateRule(p.AssignedThreads, p.PriorityName, p.Name, TxtVdjExePath.Text, TxtXmlPath.Text, ChkAutoWatch.IsChecked == true);
            TxtFooterStatus.Text = ChkAutoWatch.IsChecked == true
                ? Localization.T("StatusAutoWatchOn")
                : Localization.T("StatusAutoWatchOff");
        }

        private void ChkStartWithWindows_Changed(object sender, RoutedEventArgs e)
        {
            if (_isInitializing) return;
            bool enabled = ChkStartWithWindows.IsChecked == true;
            _enforcer.SetStartWithWindows(enabled);
            TxtFooterStatus.Text = enabled
                ? Localization.T("StatusStartWinOn")
                : Localization.T("StatusStartWinOff");
        }

        private void BtnApplyCpuNow_Click(object sender, RoutedEventArgs e)
        {
            var p = ReadProfileFromUI();
            ApplyResult res = _enforcer.UpdateRule(p.AssignedThreads, p.PriorityName, p.Name, TxtVdjExePath.Text, TxtXmlPath.Text, ChkAutoWatch.IsChecked == true);
            TxtFooterStatus.Text = res.FormatSummary(p.AssignedThreads, p.PriorityName);
        }

        private void BtnCreateShortcut_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var p = ReadProfileFromUI();
                _enforcer.UpdateRule(p.AssignedThreads, p.PriorityName, p.Name, TxtVdjExePath.Text, TxtXmlPath.Text, ChkAutoWatch.IsChecked == true);
                string shortcut = _enforcer.CreateOptimizedDesktopShortcut();
                TxtFooterStatus.Text = Localization.TF("StatusShortcutCreated", Path.GetFileName(shortcut));
                System.Windows.MessageBox.Show(
                    Localization.T("ShortcutBoxBody"),
                    Localization.T("ShortcutBoxTitle"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show(
                    Localization.TF("ShortcutErrBody", ex.Message),
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void BtnMinimizeToTray_Click(object sender, RoutedEventArgs e)
        {
            Hide();
            _trayIcon?.ShowBalloonTip(2000, "VDJ Optimizer v1.0",
                Localization.T("TrayMinBody"),
                Forms.ToolTipIcon.Info);
        }

        private void BtnSaveOnly_Click(object sender, RoutedEventArgs e)
        {
            SaveAllSettings(out string msg);
            TxtFooterStatus.Text = msg;
            RefreshVdjStatusBadge();
        }

        private bool ConfirmCloseVdjIfRunning()
        {
            var procs = Process.GetProcessesByName("virtualdj");
            int n = procs.Length;
            foreach (var p in procs) p.Dispose();
            if (n == 0) return true;

            return System.Windows.MessageBox.Show(
                Localization.T("ConfirmCloseVdjMsg"),
                Localization.T("VdjRunningTitle"),
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning,
                MessageBoxResult.No) == MessageBoxResult.Yes;
        }

        private async void BtnSaveAndLaunch_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateNumericInputs(out _, out _, out string? valErr))
            {
                TxtFooterStatus.Text = valErr ?? Localization.T("ErrFixNumericLaunch");
                return;
            }

            if (!ConfirmCloseVdjIfRunning()) return;

            bool en = Localization.IsEnglish;
            if (Process.GetProcessesByName("virtualdj").Length > 0)
            {
                var closeRes = await AutoEnforceService.CloseVirtualDjGracefullyAsync(
                    4000,
                    prog => Dispatcher.Invoke(() => TxtFooterStatus.Text = prog));

                if (!closeRes.CleanExit && closeRes.Errors.Count > 0)
                {
                    TxtFooterStatus.Text = en
                        ? $"Warning closing VDJ: {string.Join("; ", closeRes.Errors)}"
                        : $"Aviso al cerrar VDJ: {string.Join("; ", closeRes.Errors)}";
                }
                else if (closeRes.ForcedKills > 0)
                {
                    TxtFooterStatus.Text = en
                        ? $"VirtualDJ did not respond in time; forced closure of {closeRes.ForcedKills} process(es)."
                        : $"VirtualDJ no respondió a tiempo; se forzó el cierre de {closeRes.ForcedKills} proceso(s).";
                }
            }

            await Task.Delay(350);
            SaveAllSettings(out string msg, queueIfVdjRunning: false);
            TxtFooterStatus.Text = msg;
            await RestartOrStartVdjAsync();
        }

        private async void BtnRestartVdj_Click(object sender, RoutedEventArgs e)
        {
            if (!ConfirmCloseVdjIfRunning()) return;
            await RestartOrStartVdjAsync();
        }

        private async Task RestartOrStartVdjAsync()
        {
            bool en = Localization.IsEnglish;
            string exePath = TxtVdjExePath.Text.Trim();
            if (!File.Exists(exePath))
            {
                System.Windows.MessageBox.Show(
                    en ? $"virtualdj.exe was not found at:\n{exePath}" : $"No se encontró virtualdj.exe en:\n{exePath}",
                    en ? "Invalid Path" : "Ruta no válida",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            if (Process.GetProcessesByName("virtualdj").Length > 0)
            {
                var closeRes = await AutoEnforceService.CloseVirtualDjGracefullyAsync(
                    4000,
                    prog => Dispatcher.Invoke(() => TxtFooterStatus.Text = prog));

                if (!closeRes.CleanExit && closeRes.Errors.Count > 0)
                {
                    TxtFooterStatus.Text = en
                        ? $"Warning closing VDJ: {string.Join("; ", closeRes.Errors)}"
                        : $"Aviso al cerrar VDJ: {string.Join("; ", closeRes.Errors)}";
                    return;
                }
            }

            Process.Start(new ProcessStartInfo(exePath)
            {
                UseShellExecute = true,
                WorkingDirectory = Path.GetDirectoryName(exePath) ?? ""
            });

            ApplyResult? lastApply = null;
            for (int i = 0; i < 6; i++)
            {
                await Task.Delay(700);
                var res = _enforcer.ApplyToRunningInstances();
                if (res.ProcessCount > 0)
                {
                    lastApply = res;
                    if (res.FullSuccess)
                        break;
                }
            }

            RefreshVdjStatusBadge();
            if (lastApply != null)
            {
                string summary = lastApply.FormatSummary(_enforcer.State.AssignedThreads, _enforcer.State.PriorityName);
                TxtFooterStatus.Text = en
                    ? $"VirtualDJ started — {summary}"
                    : $"VirtualDJ iniciado — {summary}";
            }
            else
            {
                TxtFooterStatus.Text = en
                    ? $"VirtualDJ started (waiting for process to apply {_enforcer.State.AssignedThreads} threads / {_enforcer.State.PriorityName})."
                    : $"VirtualDJ iniciado (esperando proceso para aplicar {_enforcer.State.AssignedThreads} hilos / {_enforcer.State.PriorityName}).";
            }
        }

        private void BtnRefreshStatus_Click(object sender, RoutedEventArgs e)
        {
            RefreshVdjStatusBadge();
            TxtFooterStatus.Text = Localization.T("StatusRefreshed");
        }

        private void BtnReloadXml_Click(object sender, RoutedEventArgs e)
        {
            if (_hasUnsavedChanges &&
                System.Windows.MessageBox.Show(
                    Localization.T("ReloadConfirmMsg"),
                    Localization.T("ReloadConfirmTitle"),
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question,
                    MessageBoxResult.No) != MessageBoxResult.Yes)
                return;

            LoadCurrentSettingsIntoUI();
            RefreshProfileVisualState();
            TxtFooterStatus.Text = Localization.T("StatusReloaded");
        }

        private void BtnRestoreBackup_Click(object sender, RoutedEventArgs e)
        {
            bool en = Localization.IsEnglish;
            string dir = Path.GetDirectoryName(TxtXmlPath.Text) ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                InitialDirectory = Directory.Exists(dir) ? dir : "",
                Filter = en
                    ? "XML Backups (settings_backup_*.xml)|settings_backup_*.xml|XML Files (*.xml)|*.xml"
                    : "Respaldos XML (settings_backup_*.xml)|settings_backup_*.xml|Archivos XML (*.xml)|*.xml"
            };

            if (dlg.ShowDialog() == true)
            {
                string vdjWarning = Process.GetProcessesByName("virtualdj").Length > 0
                    ? (en
                        ? "\n\nVirtualDJ is currently running: it may overwrite the restored file when closing. Closing it first is recommended."
                        : "\n\nVirtualDJ está abierto: podría sobrescribir el archivo restaurado al cerrarse. Lo ideal es cerrarlo antes.")
                    : "";

                string msg = en
                    ? $"You are about to replace your current settings.xml with:\n{Path.GetFileName(dlg.FileName)}\n\nA backup of your current file will be created first so you can revert.{vdjWarning}\n\nRestore this backup?"
                    : $"Vas a reemplazar tu settings.xml actual con:\n{Path.GetFileName(dlg.FileName)}\n\nAntes se guardará una copia del archivo actual, así que podrás volver atrás.{vdjWarning}\n\n¿Restaurar este respaldo?";

                var confirm = System.Windows.MessageBox.Show(
                    msg,
                    en ? "Restore Backup" : "Restaurar respaldo",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning,
                    MessageBoxResult.No);
                if (confirm != MessageBoxResult.Yes) return;

                try
                {
                    if (File.Exists(TxtXmlPath.Text))
                    {
                        string safety = Path.Combine(dir, $"settings_backup_prerestore_{DateTime.Now:yyyyMMdd_HHmmss}.xml");
                        File.Copy(TxtXmlPath.Text, safety, overwrite: false);
                    }
                }
                catch (Exception ex)
                {
                    TxtFooterStatus.Text = en
                        ? $"Restore aborted: could not back up current file ({ex.Message})."
                        : $"No se restauró: no se pudo copiar el archivo actual ({ex.Message}).";
                    return;
                }

                File.Copy(dlg.FileName, TxtXmlPath.Text, overwrite: true);
                LoadCurrentSettingsIntoUI();
                RefreshProfileVisualState();
                TxtFooterStatus.Text = en
                    ? $"Backup restored: {Path.GetFileName(dlg.FileName)}"
                    : $"Respaldo restaurado: {Path.GetFileName(dlg.FileName)}";
            }
        }

        private void BtnBrowseXml_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "VirtualDJ settings.xml|settings.xml|XML (*.xml)|*.xml"
            };
            if (dlg.ShowDialog() == true)
            {
                TxtXmlPath.Text = dlg.FileName;
                LoadCurrentSettingsIntoUI();
                RefreshProfileVisualState();
            }
        }

        private void BtnBrowseExe_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "VirtualDJ (virtualdj.exe)|virtualdj.exe|Executable (*.exe)|*.exe"
            };
            if (dlg.ShowDialog() == true)
            {
                TxtVdjExePath.Text = dlg.FileName;
            }
        }

        private void BtnSaveCustomProfile_Click(object sender, RoutedEventArgs e)
        {
            var p = ReadProfileFromUI();
            p.Name = "Mi Perfil Personalizado";
            _enforcer.SaveCustomProfile(p);
            _activeProfileName = "Mi Perfil Personalizado";
            RefreshProfileVisualState();
            TxtFooterStatus.Text = Localization.T("StatusCustomSaved");
        }

        private void BtnLoadCustomProfile_Click(object sender, RoutedEventArgs e)
        {
            var p = _enforcer.LoadCustomProfile();
            if (p == null)
            {
                TxtFooterStatus.Text = Localization.T("StatusNoCustom");
                return;
            }
            ApplyProfileToUI(p);
            RefreshProfileVisualState();
            TxtFooterStatus.Text = Localization.T("StatusCustomLoaded");
        }
    }
}
