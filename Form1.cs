#nullable disable

using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace MSCODOGOALConfigEditor
{
    public partial class Form1 : Form
    {
        // ---------- Files ----------
        private string BaseDir => AppDomain.CurrentDomain.BaseDirectory;

        private string TwitchBridgeExe => Path.Combine(BaseDir, "Twitch Bridge.exe");
        private string TikTokBridgeExe => Path.Combine(BaseDir, "Tiktok Bridge.exe");

        private string TwitchConfigPath => Path.Combine(BaseDir, "twitchconfig.json");
        private string TikTokConfigPath => Path.Combine(BaseDir, "tiktokconfig.json");

        private string TwitchCurrentLogPath => Path.Combine(BaseDir, "twitch_bridge.log");
        private string TwitchPreviousLogPath => Path.Combine(BaseDir, "twitch_bridge.previous.log");

        private string TikTokCurrentLogPath => Path.Combine(BaseDir, "tiktok_bridge.log");
        private string TikTokPreviousLogPath => Path.Combine(BaseDir, "tiktok_bridge.previous.log");

        private static readonly HttpClient http = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(2)
        };

        // ---------- UI ----------
        private TabControl tabs;

        // Bottom bar buttons
        private Button btnOpenFolder;
        private Button btnOpenCurrentLog;
        private Button btnOpenPreviousLog;
        private Button btnBridgeStatus;
        private Button btnReload;
        private Button btnSave;

        // Tooltips
        private ToolTip tips;

        // Status labels
        private Label lblTwitchStatus;
        private Label lblTikTokStatus;

        // Twitch controls
        private NumericUpDown twPort;
        private CheckBox twEnableStreamlabs;
        private TextBox twToken;

        private CheckBox twTips;
        private CheckBox twBits;
        private CheckBox twSubs;

        private NumericUpDown twSubValueUsd;
        private NumericUpDown twBitsPerUsd;
        private NumericUpDown twKmPerUsd;

        private CheckBox twVerbose;
        private CheckBox twOpenConfigFirstRun;
        private CheckBox twHeartbeat;
        private NumericUpDown twHeartbeatSeconds;
        private CheckBox twLogEvents;
        private CheckBox twLogStatus;

        private CheckBox twPersist;
        private TextBox twPendingFile;
        private NumericUpDown twMaxQueued;

        private Button twOpenConfigBtn;
        private Button twLaunchBridgeBtn;
        private Button twGetTokenBtn;

        // TikTok controls
        private NumericUpDown ttPort;
        private CheckBox ttEnabled;
        private TextBox ttUsername;
        private CheckBox ttEnableGifts;

        private NumericUpDown ttUsdPerDiamond;
        private NumericUpDown ttKmPerUsd;
        private NumericUpDown ttMinUsd;

        private CheckBox ttVerbose;
        private CheckBox ttOpenConfigFirstRun;
        private CheckBox ttHeartbeat;
        private NumericUpDown ttHeartbeatSeconds;
        private CheckBox ttLogEvents;
        private CheckBox ttLogStatus;

        // v2.0 queue/persist options
        private CheckBox ttPersist;
        private TextBox ttPendingFile;
        private NumericUpDown ttMaxQueued;
        private NumericUpDown tt403Cooldown;
        private CheckBox ttIgnoreUnknownDiamond;

        private NumericUpDown ttRetryGeneral;
        private NumericUpDown ttRetryRoomId;

        private Button ttOpenConfigBtn;
        private Button ttLaunchBridgeBtn;
        private Button ttUsernameHelpBtn;

        // ---------- Data Models ----------
        private class TwitchConfig
        {
            public int local_ws_port = 8765;

            public bool streamlabs_enabled = true;
            public string streamlabs_socket_token = "";

            public bool enable_tips = true;
            public bool enable_bits = true;
            public bool enable_subscriptions = true;

            public double subscription_value_usd = 5.00;
            public double bits_per_usd = 100.0;

            public double km_per_usd = 1.0;

            public bool verbose_streamlabs_logging = false;
            public bool open_config_on_first_run = true;

            public bool enable_status_heartbeat = false;
            public int status_heartbeat_seconds = 5;

            public bool log_broadcast_events = true;
            public bool log_broadcast_status = false;

            public bool persist_events_to_disk = true;
            public string pending_events_file = "twitch_pending_events.json";
            public int max_queued_events = 500;
        }

        private class TikTokConfig
        {
            public int local_ws_port = 8766;

            public bool tiktok_enabled = true;
            public string tiktok_username = "";

            public bool enable_gifts = true;

            public double usd_per_diamond = 0.005;
            public double km_per_usd = 1.0;
            public double min_usd_to_forward = 0.00;

            public bool verbose_tiktok_logging = false;
            public bool open_config_on_first_run = true;

            public bool enable_status_heartbeat = false;
            public int status_heartbeat_seconds = 5;

            public bool log_broadcast_events = true;
            public bool log_broadcast_status = false;

            public int retry_seconds_general = 10;
            public int retry_seconds_roomid = 30;

            public bool persist_events_to_disk = true;
            public string pending_events_file = "tiktok_pending_events.json";
            public int max_queued_events = 500;
            public int gift403_log_cooldown_seconds = 60;
            public bool ignore_gifts_with_unknown_diamond_cost = true;
        }

        private TwitchConfig twCfg = new TwitchConfig();
        private TikTokConfig ttCfg = new TikTokConfig();

        public Form1()
        {
            Text = "MSCODOGOAL Config Editor";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(980, 640);
            ClientSize = new Size(980, 640);
            ShowIcon = false;

            BuildUi();
            InitTooltips();
            ReloadAll();
        }

        // ---------------- UI BUILD ----------------
        private void BuildUi()
        {
            Controls.Clear();

            tabs = new TabControl
            {
                Dock = DockStyle.Fill,
                Padding = new Point(12, 6)
            };

            var tabTwitch = new TabPage("Twitch / Streamlabs");
            var tabTikTok = new TabPage("TikTok");

            tabTwitch.Controls.Add(BuildTwitchTab());
            tabTikTok.Controls.Add(BuildTikTokTab());

            tabs.TabPages.Add(tabTwitch);
            tabs.TabPages.Add(tabTikTok);

            var bottom = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 64,
                Padding = new Padding(10, 10, 10, 12)
            };

            btnOpenFolder = new Button { Text = "Open Folder", AutoSize = true };
            btnOpenCurrentLog = new Button { Text = "Open Current Log", AutoSize = true };
            btnOpenPreviousLog = new Button { Text = "Open Previous Log", AutoSize = true };
            btnBridgeStatus = new Button { Text = "Bridge Status", AutoSize = true };
            btnReload = new Button { Text = "Reload", AutoSize = true };
            btnSave = new Button { Text = "Save All", AutoSize = true };

            btnOpenFolder.Margin = new Padding(8, 6, 0, 0);
            btnOpenCurrentLog.Margin = new Padding(8, 6, 0, 0);
            btnOpenPreviousLog.Margin = new Padding(8, 6, 0, 0);
            btnBridgeStatus.Margin = new Padding(8, 6, 0, 0);
            btnReload.Margin = new Padding(8, 6, 0, 0);
            btnSave.Margin = new Padding(8, 6, 0, 0);

            btnOpenFolder.Click += (_, __) => OpenFolder();
            btnOpenCurrentLog.Click += (_, __) => OpenActiveCurrentLog();
            btnOpenPreviousLog.Click += (_, __) => OpenActivePreviousLog();
            btnBridgeStatus.Click += async (_, __) => await ShowBridgeStatusAsync();
            btnReload.Click += (_, __) => ReloadAll();
            btnSave.Click += (_, __) => SaveAll();

            var flow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = false,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false
            };

            flow.Controls.Add(btnOpenFolder);
            flow.Controls.Add(btnOpenCurrentLog);
            flow.Controls.Add(btnOpenPreviousLog);
            flow.Controls.Add(btnBridgeStatus);
            flow.Controls.Add(btnReload);
            flow.Controls.Add(btnSave);

            bottom.Controls.Add(flow);

            Controls.Add(tabs);
            Controls.Add(bottom);
        }

        private Control BuildTwitchTab()
        {
            var root = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12) };

            lblTwitchStatus = new Label
            {
                Dock = DockStyle.Top,
                Height = 24,
                Font = new Font(Font, FontStyle.Bold),
                Text = ""
            };

            var topButtons = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 36,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false
            };

            twOpenConfigBtn = new Button { Text = "Open Twitch Config", AutoSize = true };
            twLaunchBridgeBtn = new Button { Text = "Launch Twitch Bridge", AutoSize = true };
            twGetTokenBtn = new Button { Text = "Get Streamlabs Token", AutoSize = true };

            twOpenConfigBtn.Click += (_, __) => TryOpenFile(TwitchConfigPath);
            twLaunchBridgeBtn.Click += (_, __) => TryLaunchExe(TwitchBridgeExe);
            twGetTokenBtn.Click += (_, __) => OpenUrl("https://streamlabs.com/dashboard#/settings/api-settings");

            topButtons.Controls.Add(twOpenConfigBtn);
            topButtons.Controls.Add(twLaunchBridgeBtn);
            topButtons.Controls.Add(twGetTokenBtn);

            var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };

            var stack = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 1
            };

            stack.Controls.Add(BuildTwitchConnectionGroup());
            stack.Controls.Add(BuildTwitchEventsGroup());
            stack.Controls.Add(BuildTwitchLoggingGroup());
            stack.Controls.Add(BuildTwitchQueueGroup());

            scroll.Controls.Add(stack);

            root.Controls.Add(scroll);
            root.Controls.Add(topButtons);
            root.Controls.Add(lblTwitchStatus);

            return root;
        }

        private Control BuildTikTokTab()
        {
            var root = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12) };

            lblTikTokStatus = new Label
            {
                Dock = DockStyle.Top,
                Height = 24,
                Font = new Font(Font, FontStyle.Bold),
                Text = ""
            };

            var topButtons = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 36,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false
            };

            ttOpenConfigBtn = new Button { Text = "Open TikTok Config", AutoSize = true };
            ttLaunchBridgeBtn = new Button { Text = "Launch TikTok Bridge", AutoSize = true };
            ttUsernameHelpBtn = new Button { Text = "Username Help", AutoSize = true };

            ttOpenConfigBtn.Click += (_, __) => TryOpenFile(TikTokConfigPath);
            ttLaunchBridgeBtn.Click += (_, __) => TryLaunchExe(TikTokBridgeExe);
            ttUsernameHelpBtn.Click += (_, __) =>
                MessageBox.Show(
                    "Enter your TikTok username WITHOUT the @ symbol.\nExample: if your profile is @blinkryba, enter: blinkryba",
                    "TikTok Username",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

            topButtons.Controls.Add(ttOpenConfigBtn);
            topButtons.Controls.Add(ttLaunchBridgeBtn);
            topButtons.Controls.Add(ttUsernameHelpBtn);

            var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };

            var stack = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 1
            };

            stack.Controls.Add(BuildTikTokConnectionGroup());
            stack.Controls.Add(BuildTikTokEventsGroup());
            stack.Controls.Add(BuildTikTokLoggingGroup());
            stack.Controls.Add(BuildTikTokQueueGroup());

            scroll.Controls.Add(stack);

            root.Controls.Add(scroll);
            root.Controls.Add(topButtons);
            root.Controls.Add(lblTikTokStatus);

            return root;
        }

        // ---------------- GROUPS ----------------
        private GroupBox BuildTwitchConnectionGroup()
        {
            var g = new GroupBox { Text = "Connection", Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(10) };
            var grid = MakeGrid();

            twPort = MakeInt(1, 65535, 8765);
            twEnableStreamlabs = new CheckBox { Text = "Enable Streamlabs", AutoSize = true };
            twToken = new TextBox { Width = 520, Anchor = AnchorStyles.Left | AnchorStyles.Right };

            AddRow(grid, "Local Port", twPort);
            AddRow(grid, "Streamlabs", twEnableStreamlabs);
            AddRow(grid, "Socket Token", twToken);

            g.Controls.Add(grid);
            return g;
        }

        private GroupBox BuildTwitchEventsGroup()
        {
            var g = new GroupBox { Text = "Events / Conversion", Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(10) };
            var grid = MakeGrid();

            var forwardPanel = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
            twTips = new CheckBox { Text = "Tips", AutoSize = true };
            twBits = new CheckBox { Text = "Bits", AutoSize = true };
            twSubs = new CheckBox { Text = "Subs", AutoSize = true };
            forwardPanel.Controls.Add(twTips);
            forwardPanel.Controls.Add(twBits);
            forwardPanel.Controls.Add(twSubs);

            twSubValueUsd = MakeDouble(0, 9999, 5, 2);
            twBitsPerUsd = MakeDouble(1, 999999, 100, 0);
            twKmPerUsd = MakeDouble(0.01m, 9999, 1, 2);

            AddRow(grid, "Forward", forwardPanel);
            AddRow(grid, "Sub Value (USD)", twSubValueUsd);
            AddRow(grid, "Bits Per $1", twBitsPerUsd);
            AddRow(grid, "KM Per $1", twKmPerUsd);

            g.Controls.Add(grid);
            return g;
        }

        private GroupBox BuildTwitchLoggingGroup()
        {
            var g = new GroupBox { Text = "Logging / Heartbeat", Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(10) };
            var grid = MakeGrid();

            twVerbose = new CheckBox { Text = "Verbose logging", AutoSize = true };
            twOpenConfigFirstRun = new CheckBox { Text = "Open config on first run", AutoSize = true };
            twHeartbeat = new CheckBox { Text = "Enable status heartbeat (legacy WS)", AutoSize = true };
            twHeartbeatSeconds = MakeInt(1, 3600, 5);
            twLogEvents = new CheckBox { Text = "Log broadcast events", AutoSize = true };
            twLogStatus = new CheckBox { Text = "Log broadcast status", AutoSize = true };

            AddRow(grid, "Verbose", twVerbose);
            AddRow(grid, "First Run", twOpenConfigFirstRun);
            AddRow(grid, "Heartbeat", twHeartbeat);
            AddRow(grid, "Heartbeat Seconds", twHeartbeatSeconds);
            AddRow(grid, "Log Events", twLogEvents);
            AddRow(grid, "Log Status", twLogStatus);

            g.Controls.Add(grid);
            return g;
        }

        private GroupBox BuildTwitchQueueGroup()
        {
            var g = new GroupBox { Text = "Queue / Reliability (v2.0)", Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(10) };
            var grid = MakeGrid();

            twPersist = new CheckBox { Text = "Persist pending events to disk", AutoSize = true };
            twPendingFile = new TextBox { Width = 320, Anchor = AnchorStyles.Left | AnchorStyles.Right };
            twMaxQueued = MakeInt(10, 5000, 500);

            AddRow(grid, "Persist", twPersist);
            AddRow(grid, "Pending File", twPendingFile);
            AddRow(grid, "Max Queued Events", twMaxQueued);

            g.Controls.Add(grid);
            return g;
        }

        private GroupBox BuildTikTokConnectionGroup()
        {
            var g = new GroupBox { Text = "Connection", Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(10) };
            var grid = MakeGrid();

            ttPort = MakeInt(1, 65535, 8766);
            ttEnabled = new CheckBox { Text = "Enable TikTok", AutoSize = true };
            ttUsername = new TextBox { Width = 320, Anchor = AnchorStyles.Left | AnchorStyles.Right };
            ttEnableGifts = new CheckBox { Text = "Enable gifts", AutoSize = true };

            AddRow(grid, "Local Port", ttPort);
            AddRow(grid, "TikTok", ttEnabled);
            AddRow(grid, "Username", ttUsername);
            AddRow(grid, "Gifts", ttEnableGifts);

            g.Controls.Add(grid);
            return g;
        }

        private GroupBox BuildTikTokEventsGroup()
        {
            var g = new GroupBox { Text = "Events / Conversion", Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(10) };
            var grid = MakeGrid();

            ttUsdPerDiamond = MakeDouble(0.0001m, 100, 0.005m, 4);
            ttKmPerUsd = MakeDouble(0.01m, 9999, 1, 2);
            ttMinUsd = MakeDouble(0, 9999, 0, 2);

            AddRow(grid, "USD Per Diamond", ttUsdPerDiamond);
            AddRow(grid, "KM Per $1", ttKmPerUsd);
            AddRow(grid, "Min USD to Forward", ttMinUsd);

            g.Controls.Add(grid);
            return g;
        }

        private GroupBox BuildTikTokLoggingGroup()
        {
            var g = new GroupBox { Text = "Logging / Heartbeat", Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(10) };
            var grid = MakeGrid();

            ttVerbose = new CheckBox { Text = "Verbose logging", AutoSize = true };
            ttOpenConfigFirstRun = new CheckBox { Text = "Open config on first run", AutoSize = true };
            ttHeartbeat = new CheckBox { Text = "Enable status heartbeat (legacy WS)", AutoSize = true };
            ttHeartbeatSeconds = MakeInt(1, 3600, 5);
            ttLogEvents = new CheckBox { Text = "Log broadcast events", AutoSize = true };
            ttLogStatus = new CheckBox { Text = "Log broadcast status", AutoSize = true };

            AddRow(grid, "Verbose", ttVerbose);
            AddRow(grid, "First Run", ttOpenConfigFirstRun);
            AddRow(grid, "Heartbeat", ttHeartbeat);
            AddRow(grid, "Heartbeat Seconds", ttHeartbeatSeconds);
            AddRow(grid, "Log Events", ttLogEvents);
            AddRow(grid, "Log Status", ttLogStatus);

            g.Controls.Add(grid);
            return g;
        }

        private GroupBox BuildTikTokQueueGroup()
        {
            var g = new GroupBox { Text = "Queue / Reliability (v2.0)", Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(10) };
            var grid = MakeGrid();

            ttPersist = new CheckBox { Text = "Persist pending events to disk", AutoSize = true };
            ttPendingFile = new TextBox { Width = 320, Anchor = AnchorStyles.Left | AnchorStyles.Right };
            ttMaxQueued = MakeInt(10, 5000, 500);
            tt403Cooldown = MakeInt(5, 3600, 60);
            ttIgnoreUnknownDiamond = new CheckBox { Text = "Ignore gifts with unknown diamond cost", AutoSize = true };
            ttRetryGeneral = MakeInt(3, 3600, 10);
            ttRetryRoomId = MakeInt(5, 3600, 30);

            AddRow(grid, "Persist", ttPersist);
            AddRow(grid, "Pending File", ttPendingFile);
            AddRow(grid, "Max Queued Events", ttMaxQueued);
            AddRow(grid, "403 Log Cooldown (s)", tt403Cooldown);
            AddRow(grid, "Retry Seconds (general)", ttRetryGeneral);
            AddRow(grid, "Retry Seconds (RoomId/403)", ttRetryRoomId);
            AddRow(grid, "Unknown Cost", ttIgnoreUnknownDiamond);

            g.Controls.Add(grid);
            return g;
        }

        // ---------------- HELPERS ----------------
        private TableLayoutPanel MakeGrid()
        {
            var grid = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 2
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            return grid;
        }

        private void AddRow(TableLayoutPanel grid, string label, Control control)
        {
            int r = grid.RowCount++;
            grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var lbl = new Label
            {
                Text = label,
                AutoSize = true,
                Padding = new Padding(0, 6, 8, 0)
            };

            control.Margin = new Padding(0, 3, 0, 3);

            grid.Controls.Add(lbl, 0, r);
            grid.Controls.Add(control, 1, r);
        }

        private NumericUpDown MakeInt(int min, int max, int value)
        {
            return new NumericUpDown
            {
                Minimum = min,
                Maximum = max,
                Value = Math.Max(min, Math.Min(max, value)),
                Width = 120
            };
        }

        private NumericUpDown MakeDouble(decimal min, decimal max, decimal value, int decimals)
        {
            return new NumericUpDown
            {
                Minimum = min,
                Maximum = max,
                DecimalPlaces = decimals,
                Increment = decimals >= 3 ? 0.0001m : (decimals == 2 ? 0.01m : 1m),
                Value = Clamp(value, min, max),
                Width = 120
            };
        }

        private decimal Clamp(decimal v, decimal min, decimal max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }

        private void InitTooltips()
        {
            tips = new ToolTip
            {
                AutoPopDelay = 12000,
                InitialDelay = 250,
                ReshowDelay = 100,
                ShowAlways = true
            };

            tips.SetToolTip(btnOpenFolder, "Open the folder containing the bridges and config files.");
            tips.SetToolTip(btnOpenCurrentLog, "Open the current log for the active bridge tab.");
            tips.SetToolTip(btnOpenPreviousLog, "Open the previous log for the active bridge tab.");
            tips.SetToolTip(btnBridgeStatus, "Check bridge status over localhost for Twitch and TikTok.");
            tips.SetToolTip(btnReload, "Reload configs from disk without saving.");
            tips.SetToolTip(btnSave, "Save all available bridge config files.");

            tips.SetToolTip(twToken, "Paste your Streamlabs Socket Token here.");
            tips.SetToolTip(twKmPerUsd, "How many KM get added per $1. Example: 1.0 means $1 = +1km.");
            tips.SetToolTip(twBitsPerUsd, "How many Bits equal $1. Example: 100 bits = $1.");
            tips.SetToolTip(twPersist, "If enabled, pending Twitch events survive bridge restarts until the mod acknowledges them.");
            tips.SetToolTip(twPendingFile, "Filename used to store pending Twitch events.");
            tips.SetToolTip(twMaxQueued, "Safety cap to prevent the Twitch queue growing forever.");

            tips.SetToolTip(ttUsername, "Enter your TikTok username without the @ symbol.");
            tips.SetToolTip(ttUsdPerDiamond, "Diamond-to-USD conversion. Default: 0.005");
            tips.SetToolTip(ttPersist, "If enabled, pending events survive bridge restarts until the mod acknowledges them.");
            tips.SetToolTip(ttPendingFile, "Filename used to store pending TikTok events.");
            tips.SetToolTip(ttMaxQueued, "Safety cap to prevent the queue growing forever.");
            tips.SetToolTip(tt403Cooldown, "How often 403 gift catalog errors are allowed to appear in the log.");
        }

        // ---------------- LOAD / SAVE ----------------
        private void ReloadAll()
        {
            bool hasTwitchBridge = File.Exists(TwitchBridgeExe);
            bool hasTikTokBridge = File.Exists(TikTokBridgeExe);

            if (hasTwitchBridge)
                twCfg = LoadOrCreateJson(TwitchConfigPath, new TwitchConfig());
            else
                twCfg = new TwitchConfig();

            if (hasTikTokBridge)
                ttCfg = LoadOrCreateJson(TikTokConfigPath, new TikTokConfig());
            else
                ttCfg = new TikTokConfig();

            ApplyToUi();
            UpdateStatusLabels();
        }

        private T LoadOrCreateJson<T>(string path, T fallback) where T : class
        {
            try
            {
                if (!File.Exists(path))
                {
                    SaveJson(path, fallback);
                    return fallback;
                }

                var txt = File.ReadAllText(path);
                var obj = JsonConvert.DeserializeObject<T>(txt);
                if (obj == null)
                {
                    SaveJson(path, fallback);
                    return fallback;
                }

                return obj;
            }
            catch
            {
                SaveJson(path, fallback);
                return fallback;
            }
        }

        private void SaveAll()
        {
            bool hasTwitchBridge = File.Exists(TwitchBridgeExe);
            bool hasTikTokBridge = File.Exists(TikTokBridgeExe);

            ReadFromUi();

            int saved = 0;

            if (hasTwitchBridge)
            {
                SaveJson(TwitchConfigPath, twCfg);
                saved++;
            }

            if (hasTikTokBridge)
            {
                SaveJson(TikTokConfigPath, ttCfg);
                saved++;
            }

            UpdateStatusLabels();
            MessageBox.Show($"Saved {saved} config file(s).", "Saved", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void ApplyToUi()
        {
            twPort.Value = ClampIntToNumeric(twCfg.local_ws_port, twPort);
            twEnableStreamlabs.Checked = twCfg.streamlabs_enabled;
            twToken.Text = twCfg.streamlabs_socket_token ?? "";

            twTips.Checked = twCfg.enable_tips;
            twBits.Checked = twCfg.enable_bits;
            twSubs.Checked = twCfg.enable_subscriptions;

            twSubValueUsd.Value = ClampDecimalToNumeric((decimal)twCfg.subscription_value_usd, twSubValueUsd);
            twBitsPerUsd.Value = ClampDecimalToNumeric((decimal)twCfg.bits_per_usd, twBitsPerUsd);
            twKmPerUsd.Value = ClampDecimalToNumeric((decimal)twCfg.km_per_usd, twKmPerUsd);

            twVerbose.Checked = twCfg.verbose_streamlabs_logging;
            twOpenConfigFirstRun.Checked = twCfg.open_config_on_first_run;
            twHeartbeat.Checked = twCfg.enable_status_heartbeat;
            twHeartbeatSeconds.Value = ClampIntToNumeric(twCfg.status_heartbeat_seconds, twHeartbeatSeconds);
            twLogEvents.Checked = twCfg.log_broadcast_events;
            twLogStatus.Checked = twCfg.log_broadcast_status;

            twPersist.Checked = twCfg.persist_events_to_disk;
            twPendingFile.Text = twCfg.pending_events_file ?? "twitch_pending_events.json";
            twMaxQueued.Value = ClampIntToNumeric(twCfg.max_queued_events, twMaxQueued);

            ttPort.Value = ClampIntToNumeric(ttCfg.local_ws_port, ttPort);
            ttEnabled.Checked = ttCfg.tiktok_enabled;
            ttUsername.Text = ttCfg.tiktok_username ?? "";
            ttEnableGifts.Checked = ttCfg.enable_gifts;

            ttUsdPerDiamond.Value = ClampDecimalToNumeric((decimal)ttCfg.usd_per_diamond, ttUsdPerDiamond);
            ttKmPerUsd.Value = ClampDecimalToNumeric((decimal)ttCfg.km_per_usd, ttKmPerUsd);
            ttMinUsd.Value = ClampDecimalToNumeric((decimal)ttCfg.min_usd_to_forward, ttMinUsd);

            ttVerbose.Checked = ttCfg.verbose_tiktok_logging;
            ttOpenConfigFirstRun.Checked = ttCfg.open_config_on_first_run;
            ttHeartbeat.Checked = ttCfg.enable_status_heartbeat;
            ttHeartbeatSeconds.Value = ClampIntToNumeric(ttCfg.status_heartbeat_seconds, ttHeartbeatSeconds);
            ttLogEvents.Checked = ttCfg.log_broadcast_events;
            ttLogStatus.Checked = ttCfg.log_broadcast_status;

            ttPersist.Checked = ttCfg.persist_events_to_disk;
            ttPendingFile.Text = ttCfg.pending_events_file ?? "tiktok_pending_events.json";
            ttMaxQueued.Value = ClampIntToNumeric(ttCfg.max_queued_events, ttMaxQueued);
            tt403Cooldown.Value = ClampIntToNumeric(ttCfg.gift403_log_cooldown_seconds, tt403Cooldown);
            ttIgnoreUnknownDiamond.Checked = ttCfg.ignore_gifts_with_unknown_diamond_cost;
            ttRetryGeneral.Value = ClampIntToNumeric(ttCfg.retry_seconds_general, ttRetryGeneral);
            ttRetryRoomId.Value = ClampIntToNumeric(ttCfg.retry_seconds_roomid, ttRetryRoomId);
        }

        private void ReadFromUi()
        {
            twCfg.local_ws_port = (int)twPort.Value;
            twCfg.streamlabs_enabled = twEnableStreamlabs.Checked;
            twCfg.streamlabs_socket_token = (twToken.Text ?? "").Trim();

            twCfg.enable_tips = twTips.Checked;
            twCfg.enable_bits = twBits.Checked;
            twCfg.enable_subscriptions = twSubs.Checked;

            twCfg.subscription_value_usd = (double)twSubValueUsd.Value;
            twCfg.bits_per_usd = (double)twBitsPerUsd.Value;
            twCfg.km_per_usd = (double)twKmPerUsd.Value;

            twCfg.verbose_streamlabs_logging = twVerbose.Checked;
            twCfg.open_config_on_first_run = twOpenConfigFirstRun.Checked;
            twCfg.enable_status_heartbeat = twHeartbeat.Checked;
            twCfg.status_heartbeat_seconds = (int)twHeartbeatSeconds.Value;
            twCfg.log_broadcast_events = twLogEvents.Checked;
            twCfg.log_broadcast_status = twLogStatus.Checked;

            twCfg.persist_events_to_disk = twPersist.Checked;
            twCfg.pending_events_file = (twPendingFile.Text ?? "").Trim();
            if (string.IsNullOrWhiteSpace(twCfg.pending_events_file))
                twCfg.pending_events_file = "twitch_pending_events.json";
            twCfg.max_queued_events = (int)twMaxQueued.Value;

            ttCfg.local_ws_port = (int)ttPort.Value;
            ttCfg.tiktok_enabled = ttEnabled.Checked;

            string u = (ttUsername.Text ?? "").Trim();
            if (u.StartsWith("@")) u = u.Substring(1);
            ttCfg.tiktok_username = u;

            ttCfg.enable_gifts = ttEnableGifts.Checked;
            ttCfg.usd_per_diamond = (double)ttUsdPerDiamond.Value;
            ttCfg.km_per_usd = (double)ttKmPerUsd.Value;
            ttCfg.min_usd_to_forward = (double)ttMinUsd.Value;

            ttCfg.verbose_tiktok_logging = ttVerbose.Checked;
            ttCfg.open_config_on_first_run = ttOpenConfigFirstRun.Checked;
            ttCfg.enable_status_heartbeat = ttHeartbeat.Checked;
            ttCfg.status_heartbeat_seconds = (int)ttHeartbeatSeconds.Value;
            ttCfg.log_broadcast_events = ttLogEvents.Checked;
            ttCfg.log_broadcast_status = ttLogStatus.Checked;

            ttCfg.persist_events_to_disk = ttPersist.Checked;
            ttCfg.pending_events_file = (ttPendingFile.Text ?? "").Trim();
            if (string.IsNullOrWhiteSpace(ttCfg.pending_events_file))
                ttCfg.pending_events_file = "tiktok_pending_events.json";

            ttCfg.max_queued_events = (int)ttMaxQueued.Value;
            ttCfg.gift403_log_cooldown_seconds = (int)tt403Cooldown.Value;
            ttCfg.ignore_gifts_with_unknown_diamond_cost = ttIgnoreUnknownDiamond.Checked;
            ttCfg.retry_seconds_general = (int)ttRetryGeneral.Value;
            ttCfg.retry_seconds_roomid = (int)ttRetryRoomId.Value;
        }

        private void UpdateStatusLabels()
        {
            bool hasTwitchBridge = File.Exists(TwitchBridgeExe);
            bool hasTikTokBridge = File.Exists(TikTokBridgeExe);

            bool hasTwitchCfg = File.Exists(TwitchConfigPath);
            bool hasTikTokCfg = File.Exists(TikTokConfigPath);

            bool hasTwLog = File.Exists(TwitchCurrentLogPath);
            bool hasTtLog = File.Exists(TikTokCurrentLogPath);

            lblTwitchStatus.Text =
                $"Twitch Bridge: {(hasTwitchBridge ? "FOUND" : "MISSING")}  |  twitchconfig.json: {(hasTwitchCfg ? "FOUND" : "MISSING")}  |  Log: {(hasTwLog ? "FOUND" : "MISSING")}";

            lblTikTokStatus.Text =
                $"TikTok Bridge: {(hasTikTokBridge ? "FOUND" : "MISSING")}  |  tiktokconfig.json: {(hasTikTokCfg ? "FOUND" : "MISSING")}  |  Log: {(hasTtLog ? "FOUND" : "MISSING")}";

            twOpenConfigBtn.Enabled = hasTwitchCfg;
            ttOpenConfigBtn.Enabled = hasTikTokCfg;
        }

        private void SaveJson(string path, object obj)
        {
            try
            {
                var json = JsonConvert.SerializeObject(obj, Formatting.Indented);
                File.WriteAllText(path, json + Environment.NewLine);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to save:\n" + path + "\n\n" + ex.Message, "Save Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ---------------- STATUS / LOG HELPERS ----------------
        private string GetActiveBridgeKind()
        {
            if (tabs?.SelectedTab == null)
                return "twitch";

            if (tabs.SelectedTab.Text.IndexOf("TikTok", StringComparison.OrdinalIgnoreCase) >= 0)
                return "tiktok";

            return "twitch";
        }

        private string GetActiveCurrentLogPath()
        {
            return GetActiveBridgeKind() == "tiktok"
                ? TikTokCurrentLogPath
                : TwitchCurrentLogPath;
        }

        private string GetActivePreviousLogPath()
        {
            return GetActiveBridgeKind() == "tiktok"
                ? TikTokPreviousLogPath
                : TwitchPreviousLogPath;
        }

        private void OpenActiveCurrentLog()
        {
            TryOpenFile(GetActiveCurrentLogPath());
        }

        private void OpenActivePreviousLog()
        {
            TryOpenFile(GetActivePreviousLogPath());
        }

        private async Task<JObject> TryGetBridgeStatusAsync(int port)
        {
            try
            {
                string url = $"http://127.0.0.1:{port}/status";
                string json = await http.GetStringAsync(url);
                return JObject.Parse(json);
            }
            catch
            {
                return null;
            }
        }

        private async Task ShowBridgeStatusAsync()
        {
            try
            {
                btnBridgeStatus.Enabled = false;
                btnBridgeStatus.Text = "Checking...";

                JObject twitchStatus = await TryGetBridgeStatusAsync(8765);
                JObject tiktokStatus = await TryGetBridgeStatusAsync(8766);

                if (twitchStatus == null && tiktokStatus == null)
                {
                    MessageBox.Show(
                        "No bridge appears to be running.\n\nChecked:\n- Twitch bridge on port 8765\n- TikTok bridge on port 8766",
                        "Bridge Status",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }

                string activeKind = GetActiveBridgeKind();

                if (activeKind == "twitch" && twitchStatus != null)
                {
                    string msg =
                        "Twitch Bridge Status\n\n" +
                        "Bridge: " + (twitchStatus["bridge"]?.ToString() ?? "") + "\n" +
                        "Kind: " + (twitchStatus["bridge_kind"]?.ToString() ?? "") + "\n" +
                        "Port: " + (twitchStatus["local_ws_port"]?.ToString() ?? "") + "\n" +
                        "Clients: " + (twitchStatus["clients"]?.ToString() ?? "0") + "\n" +
                        "Queue Count: " + (twitchStatus["queue_count"]?.ToString() ?? "0") + "\n" +
                        "Persist Events: " + (twitchStatus["persist_events_to_disk"]?.ToString() ?? "") + "\n\n" +
                        "Streamlabs Connected: " + (twitchStatus["streamlabs_connected"]?.ToString() ?? "") + "\n" +
                        "Last Event UTC: " + (twitchStatus["streamlabs_last_event_utc"]?.ToString() ?? "") + "\n" +
                        "Last Event Type: " + (twitchStatus["streamlabs_last_event_type"]?.ToString() ?? "") + "\n" +
                        "Last Error: " + (twitchStatus["streamlabs_last_error"]?.ToString() ?? "");

                    MessageBox.Show(msg, "Bridge Status", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                if (activeKind == "tiktok" && tiktokStatus != null)
                {
                    string msg =
                        "TikTok Bridge Status\n\n" +
                        "Bridge: " + (tiktokStatus["bridge"]?.ToString() ?? "") + "\n" +
                        "Kind: " + (tiktokStatus["bridge_kind"]?.ToString() ?? "") + "\n" +
                        "Port: " + (tiktokStatus["local_ws_port"]?.ToString() ?? "") + "\n" +
                        "Clients: " + (tiktokStatus["clients"]?.ToString() ?? "0") + "\n" +
                        "Queue Count: " + (tiktokStatus["queue_count"]?.ToString() ?? "0") + "\n" +
                        "Persist Events: " + (tiktokStatus["persist_events_to_disk"]?.ToString() ?? "") + "\n\n" +
                        "TikTok Connected: " + (tiktokStatus["tiktok_connected"]?.ToString() ?? "") + "\n" +
                        "TikTok Starting: " + (tiktokStatus["tiktok_starting"]?.ToString() ?? "") + "\n" +
                        "Last Event UTC: " + (tiktokStatus["tiktok_last_event_utc"]?.ToString() ?? "") + "\n" +
                        "Last Event Type: " + (tiktokStatus["tiktok_last_event_type"]?.ToString() ?? "") + "\n" +
                        "Last Error: " + (tiktokStatus["tiktok_last_error"]?.ToString() ?? "");

                    MessageBox.Show(msg, "Bridge Status", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                if (twitchStatus != null)
                {
                    MessageBox.Show(
                        "Twitch bridge is running, but the currently selected tab's bridge is not.\n\nSwitch tabs or start the other bridge.",
                        "Bridge Status",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }

                if (tiktokStatus != null)
                {
                    MessageBox.Show(
                        "TikTok bridge is running, but the currently selected tab's bridge is not.\n\nSwitch tabs or start the other bridge.",
                        "Bridge Status",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to check bridge status: " + ex.Message,
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnBridgeStatus.Text = "Bridge Status";
                btnBridgeStatus.Enabled = true;
            }
        }

        private decimal ClampDecimalToNumeric(decimal value, NumericUpDown box)
        {
            if (value < box.Minimum) return box.Minimum;
            if (value > box.Maximum) return box.Maximum;
            return value;
        }

        private decimal ClampIntToNumeric(int value, NumericUpDown box)
        {
            decimal d = value;
            if (d < box.Minimum) return box.Minimum;
            if (d > box.Maximum) return box.Maximum;
            return d;
        }

        // ---------------- UTILS ----------------
        private void OpenFolder()
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = BaseDir,
                    UseShellExecute = true
                });
            }
            catch { }
        }

        private void TryOpenFile(string path)
        {
            try
            {
                if (!File.Exists(path))
                {
                    MessageBox.Show("File not found:\n" + path, "Missing", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to open:\n" + path + "\n\n" + ex.Message, "Open Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void TryLaunchExe(string exePath)
        {
            try
            {
                if (!File.Exists(exePath))
                {
                    MessageBox.Show("Bridge exe not found:\n" + exePath +
                                    "\n\nPut the config editor in the same folder as the bridges.",
                        "Missing Bridge", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                Process.Start(new ProcessStartInfo { FileName = exePath, UseShellExecute = true, WorkingDirectory = BaseDir });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to launch:\n" + exePath + "\n\n" + ex.Message, "Launch Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OpenUrl(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
            }
            catch { }
        }
    }
}