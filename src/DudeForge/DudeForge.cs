using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Globalization;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using System.Xml;

namespace DudeForge
{
    // Local preferences and persisted settings
    public sealed class Preferences
    {
        public int Mode = 0, Fixed = 10, Min = 1, Max = 100, Interval = 45, Bg = 100, Card = 100, Scale = 100;
        public int CashMultiplier = 10;
        public int CombatMultiplier = 1;
        public readonly CombatProfile Combat = new CombatProfile();
        public bool Performance = true, CombatEnabled = true;
        public bool CashEnabled = false;
        public bool Enabled = true, Backup = true, Top = false, Stats = true;
        public string Skin = "midnight", Accent = "";
        public double Width = 414, Height = 760, X = double.NaN, Y = double.NaN, SettingsWidth = 660, SettingsHeight = 535;
        public static readonly string Home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DudeForge");
        public static readonly string PathName = Path.Combine(Home, "settings.txt");
        static int Read(Dictionary<string, string> d, string k, int def, int lo, int hi)
        {
            string v;
            int n;
            return d.TryGetValue(k, out v) && int.TryParse(v, out n) ? Math.Max(lo, Math.Min(hi, n)) : def;
        }

        static double Num(Dictionary<string, string> d, string k, double def, double lo, double hi)
        {
            string v;
            double n;
            return d.TryGetValue(k, out v) && double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out n)
                && !double.IsNaN(n) ? Math.Max(lo, Math.Min(hi, n)) : def;
        }

        public static Preferences Load()
        {
            Preferences p = new Preferences();
            string source = File.Exists(PathName) ? PathName : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ForeverDudes", "settings.txt");
            if (!File.Exists(source))
                return p;
            Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string line in File.ReadAllLines(source))
            {
                int i = line.IndexOf('=');
                if (i > 0)
                    d[line.Substring(0, i)] = line.Substring(i + 1);
            }
            p.Mode = Read(d, "mode", 0, 0, 2);
            p.Fixed = Read(d, "fixed", 10, 1, 1000);
            p.Min = Read(d, "min", 1, 1, 1000);
            p.Max = Math.Max(p.Min, Read(d, "max", 100, 1, 1000));
            p.Interval = Read(d, "seconds", 45, 1, 3600);
            p.Performance = Read(d, "performance", 1, 0, 1) == 1;
            p.CombatEnabled = Read(d, "combatEnabled", 1, 0, 1) == 1;
            // Do not migrate old individual values into a much stronger master boost.
            p.CombatMultiplier = Read(d, "combatMultiplier", 1, 1, 10);
            foreach (int stat in CombatProfile.StatIds)
                p.Combat.SetOverride(stat, Read(d, "combatStat" + stat, 0, 0, CombatProfile.Cap(stat)));
            p.CashEnabled = Read(d, "cashEnabled", 0, 0, 1) == 1;
            p.CashMultiplier = Read(d, "cashMultiplier", 10, 1, 1000);
            p.Enabled = Read(d, "enabled", 1, 0, 1) == 1;
            p.Backup = Read(d, "backup", 1, 0, 1) == 1;
            p.Top = Read(d, "top", 0, 0, 1) == 1;
            p.Stats = Read(d, "showStats", 1, 0, 1) == 1;
            p.Bg = Read(d, "backgroundOpacity", 100, 0, 100);
            p.Card = Read(d, "cardOpacity", 100, 0, 100);
            p.Scale = Read(d, "uiScale", 100, 80, 130);
            string val;
            if (d.TryGetValue("skin", out val) && Palette.All.ContainsKey(val))
                p.Skin = val;
            if (d.TryGetValue("accent", out val) && Palette.ValidAccent(val))
                p.Accent = val;
            // Migrate the old oversized WinForms dimensions to the compact new default.
            if (d.ContainsKey("uiVersion"))
            {
                p.Width = Num(d, "width", 414, 365, 1800);
                p.Height = Num(d, "height", 760, 450, 1800);
                p.X = Num(d, "x", double.NaN, -30000, 30000);
                p.Y = Num(d, "y", double.NaN, -30000, 30000);
                p.SettingsWidth = Num(d, "settingsWidth", 660, 590, 1800);
                p.SettingsHeight = Num(d, "settingsHeight", 535, 440, 1800);
            }
            return p;
        }

        static string B(bool b)
        {
            return b ? "1" : "0";
        }

        static string D(double v)
        {
            return v.ToString("0.##", CultureInfo.InvariantCulture);
        }

        public void Save()
        {
            Directory.CreateDirectory(Home);
            List<string> lines = new List<string>(new string[]
            {
                "uiVersion=4",
                "performance=" + B(Performance),
                "combatEnabled=" + B(CombatEnabled),
                "combatMultiplier=" + CombatMultiplier,
                "cashEnabled=" + B(CashEnabled),
                "cashMultiplier=" + CashMultiplier,
                "mode=" + Mode,
                "fixed=" + Fixed,
                "min=" + Min,
                "max=" + Max,
                "seconds=" + Interval,
                "enabled=" + B(Enabled),
                "backup=" + B(Backup),
                "top=" + B(Top),
                "showStats=" + B(Stats),
                "skin=" + Skin,
                "accent=" + Accent,
                "backgroundOpacity=" + Bg,
                "cardOpacity=" + Card,
                "uiScale=" + Scale,
                "width=" + D(Width),
                "height=" + D(Height),
                "x=" + D(X),
                "y=" + D(Y),
                "settingsWidth=" + D(SettingsWidth),
                "settingsHeight=" + D(SettingsHeight)
            });
            foreach (int stat in CombatProfile.StatIds)
                lines.Add("combatStat" + stat + "=" + Combat.GetOverride(stat));
            File.WriteAllLines(PathName, lines.ToArray());
        }

    }

    // Theme palette and live appearance
    public sealed class Palette
    {
        public string Bg, Card, Line, Accent, Muted, Text, Hover;
        public double MainAlpha;
        Palette(string bg, string card, string line, string accent, string muted, string text, string hover, double alpha)
        {
            Bg = bg;
            Card = card;
            Line = line;
            Accent = accent;
            Muted = muted;
            Text = text;
            Hover = hover;
            MainAlpha = alpha;
        }

        public static readonly Dictionary<string, Palette> All = new Dictionary<string, Palette>
        {
            {
                "midnight",
                new Palette("#101319", "#1B2029", "#343C49", "#5AB8FF", "#929BA9", "#E8EDF5", "#263645", .98)
            },
            {
                "glass",
                new Palette("#101824", "#192332", "#40566E", "#78CCFF", "#9CAFC3", "#E8F3FF", "#2C3C52", .66)
            },
            {
                "minimal",
                new Palette("#101319", "#1B2029", "#343C49", "#5AB8FF", "#BAC4D0", "#F1F5FA", "#263645", 1)
            },
            {
                "classic",
                new Palette("#16110B", "#221B11", "#806637", "#F2C35C", "#C4B28E", "#F5ECD6", "#3E321F", .95)
            },
            {
                "bronze",
                new Palette("#1A140F", "#261E15", "#A67D45", "#CC9957", "#A89C8A", "#E2DED6", "#443523", .94)
            },
            {
                "ember",
                new Palette("#160D0C", "#241512", "#75422F", "#FF804C", "#BAA098", "#FAE9E1", "#402620", .94)
            },
            {
                "forest",
                new Palette("#0C140F", "#131F17", "#315840", "#54CC8C", "#9AB4A2", "#E3F2E8", "#24362A", .94)
            }
        };
        public static bool ValidAccent(string s)
        {
            if (string.IsNullOrEmpty(s))
                return true;
            if (s.Length != 7 || s[0] != '#')
                return false;
            for (int i = 1; i < s.Length; i++)
                if (!Uri.IsHexDigit(s[i]))
                    return false;
            return true;
        }

        static Color Parse(string s)
        {
            return (Color)ColorConverter.ConvertFromString(s);
        }

        static void Set(string key, string color, double alpha)
        {
            Color c = Parse(color);
            c.A = (byte)Math.Round(255 * Math.Max(0, Math.Min(1, alpha)));
            Application.Current.Resources[key] = new SolidColorBrush(c);
        }

        public static void Apply(Preferences p)
        {
            Palette t = All[p.Skin];
            string accent = string.IsNullOrEmpty(p.Accent) ? t.Accent : p.Accent;
            Set("Bg", t.Bg, 1);
            Set("MainBg", t.Bg, p.Bg / 100.0 * t.MainAlpha);
            Set("Card", t.Card, 1);
            Set("MainCard", t.Card, p.Card / 100.0);
            Set("Line", t.Line, 1);
            Set("Accent", accent, 1);
            Set("Muted", t.Muted, 1);
            Set("Text", t.Text, 1);
            Set("Hover", t.Hover, 1);
            Color ac = Parse(accent);
            double l = (0.2126 * ac.R + 0.7152 * ac.G + 0.0722 * ac.B) / 255;
            Set("AccentText", l > .52 ? "#101319" : "#FFFFFF", 1);
        }

    }

    // Desktop controller and game sessions
    public sealed class Manager
    {
        readonly string folder;
        readonly byte[] template, cashTemplate, combatTemplate;
        readonly Preferences pref;
        readonly Window main, settings;
        readonly DispatcherTimer timer = new DispatcherTimer();
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly Random rng = new Random();
        HookSession session;
        CashSession cashSession;
        readonly CombatSession[] combatSessions = new CombatSession[CombatSession.Names.Length];
        readonly uint?[] writtenCombat = new uint?[CombatSession.Names.Length];
        readonly bool[] observedCombat = new bool[CombatSession.Names.Length];
        bool combatPending;
        double combatApplyAfter, combatPollAfter;
        string combatObservation = "";
        string combatError = "";
        uint? writtenCash;
        double reportedCashCredits;
        string cashError = "";
        double nextRoll, oldScale = 1;
        int currentRoll = 10;
        bool initializing = true, busy = false, closing = false, syncing = false;
        uint? writtenConfig;
        string lastError = "", logText = "";
        bool saveDirty;
        double saveAfter;
        static readonly string BackupPath = Path.Combine(Preferences.Home, "Backups");
        // Initialize windows and wire controls
        public Manager(string path)
        {
            folder = path;
            template = File.ReadAllBytes(Path.Combine(path, "hook.bin"));
            cashTemplate = File.ReadAllBytes(Path.Combine(path, "cash_hook.bin"));
            combatTemplate = File.ReadAllBytes(Path.Combine(path, "combat_hook.bin"));
            try
            {
                pref = Preferences.Load();
            }
            catch
            {
                pref = new Preferences();
            }
            Palette.Apply(pref);
            main = LoadWindow("MainWindow.xaml");
            settings = LoadWindow("SettingsWindow.xaml");
            settings.Topmost = pref.Top;
            main.Topmost = pref.Top;
            main.Width = pref.Width;
            main.Height = pref.Height;
            settings.Width = pref.SettingsWidth;
            settings.Height = pref.SettingsHeight;
            if (!double.IsNaN(pref.X) && !double.IsNaN(pref.Y) && pref.X >= SystemParameters.VirtualScreenLeft
                && pref.X + 80 < SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth
                && pref.Y >= SystemParameters.VirtualScreenTop && pref.Y + 40 < SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight)
            {
                main.WindowStartupLocation = WindowStartupLocation.Manual;
                main.Left = pref.X;
                main.Top = pref.Y;
            }
            WireWindow(main, "MainHeader", "ResizeMain");
            WireWindow(settings, "SettingsHeader", "ResizeSettings");

            // Window chrome and session commands
            Click(main, "Gear", delegate
            {
                ShowSettings();
            });
            Click(main, "Minimize", delegate
            {
                main.WindowState = WindowState.Minimized;
            });
            Click(main, "CloseMain", delegate
            {
                main.Close();
            });
            Click(settings, "CloseSettings", delegate
            {
                settings.Hide();
            });
            Click(main, "Attach", delegate
            {
                Connect();
            });
            Click(main, "Detach", delegate
            {
                Disconnect();
            });
            Click(main, "Reroll", delegate
            {
                if (pref.Mode == 2)
                {
                    Roll();
                    SendConfig();
                    Refresh();
                }
            });

            // Recruitment presets
            foreach (int n in new int[]
            {
                1, 5, 10, 25, 50, 100
            })
            {
                int k = n;
                Click(main, "Preset" + k, delegate
                {
                    pref.Mode = 0;
                    pref.Fixed = k;
                    pref.Enabled = true;
                    SyncRecruit();
                    SendConfig();
                    Changed();
                });
            }
            Toggle(main, "Enabled", delegate(bool v)
            {
                pref.Enabled = v;
                if (v && pref.Mode == 2)
                    Roll();
                SendConfig();
                Changed();
            });
            string[] pages =
            {
                "Recruit",
                "Combat",
                "Cash",
                "Appearance",
                "General",
                "Diagnostics"
            };
            foreach (string p in pages)
            {
                string n = p;
                F<RadioButton>(settings, "Nav" + p).Checked += delegate
                {
                    SelectPage(n);
                };
            }
            foreach (string m in new string[]
            {
                "Fixed",
                "Random",
                "Timed"
            }) F<RadioButton>(settings, m + "Mode").Checked += delegate
            {
                UpdateModeFields();
            };
            Click(settings, "ApplyRecruit", ApplyRecruit);

            // Cash reward controls
            Toggle(main, "CashEnabled", delegate(bool v)
            {
                pref.CashEnabled = v;
                SendCash(true);
                Changed();
            });
            Click(main, "CashSettings", delegate
            {
                ShowSettings();
                F<RadioButton>(settings, "NavCash").IsChecked = true;
            });
            foreach (int n in new int[]
            {
                1, 5, 10, 25
            })
            {
                int k = n;
                Click(main, "CashPreset" + k, delegate
                {
                    pref.CashMultiplier = k;
                    pref.CashEnabled = true;
                    SyncCash();
                    SendCash(true);
                    Changed();
                });
            }
            Click(settings, "ApplyCash", ApplyCash);

            // Combat and performance controls
            Click(main, "CombatSettings", delegate
            {
                ShowSettings();
                F<RadioButton>(settings, "NavCombat").IsChecked = true;
            });
            Toggle(main, "Performance", delegate(bool v)
            {
                pref.Performance = v;
                SyncCombat();
                Roll();
                SendConfig();
                SendCombat(true);
                Changed();
            });
            Toggle(main, "CombatEnabled", delegate(bool v)
            {
                pref.CombatEnabled = v;
                combatPending = false;
                SyncCombat();
                SendConfig();
                SendCombat(true);
                Changed();
            });
            F<Slider>(main, "CombatMultiplierSlider").ValueChanged += delegate
            {
                if (syncing || initializing)
                    return;
                pref.CombatMultiplier = (int)Math.Round(F<Slider>(main, "CombatMultiplierSlider").Value);
                SyncCombat();
                QueueCombat();
            };
            foreach (int id in CombatProfile.StatIds)
            {
                int stat = id;
                Toggle(settings, "StatOverride" + stat, delegate(bool enabled)
                {
                    pref.Combat.SetOverride(stat, enabled ? pref.Combat.Effective(stat, pref.CombatMultiplier) : 0);
                    SyncCombat();
                    QueueCombat();
                });
                F<Slider>(settings, "StatSlider" + stat).ValueChanged += delegate
                {
                    if (syncing || initializing || pref.Combat.GetOverride(stat) == 0)
                        return;
                    pref.Combat.SetOverride(stat, (int)Math.Round(F<Slider>(settings, "StatSlider" + stat).Value));
                    SyncCombat();
                    QueueCombat();
                };
            }
            Click(settings, "FollowMaster", delegate
            {
                pref.Combat.Reset();
                SyncCombat();
                QueueCombat();
            });
            Click(settings, "ResetCombat", delegate
            {
                pref.CombatMultiplier = 1;
                pref.Combat.Reset();
                SyncCombat();
                combatPending = false;
                bool resetOk = SendCombat(true);
                Changed();
                if (resetOk)
                    Notify("All combat settings reset to 1×; cached stats reset on refresh/restart.");
            });
            F<TextBox>(settings, "CashValue").KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.Key == Key.Enter)
                {
                    ApplyCash();
                    e.Handled = true;
                }
            };
            foreach (string n in new string[]
            {
                "FixedValue",
                "MinValue",
                "MaxValue",
                "IntervalValue"
            }) F<TextBox>(settings, n).KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.Key == Key.Enter)
                {
                    ApplyRecruit();
                    e.Handled = true;
                }
            };

            // Appearance and theme controls
            foreach (string skin in Palette.All.Keys)
            {
                string k = skin;
                F<RadioButton>(settings, SkinName(k)).Checked += delegate
                {
                    if (!initializing && !syncing)
                    {
                        if (k == "minimal")
                        {
                            pref.Bg = 0;
                            pref.Card = 65;
                        }
                        else if (pref.Skin == "minimal")
                        {
                            pref.Bg = 100;
                            pref.Card = 100;
                        }
                        pref.Skin = k;
                        pref.Accent = "";
                        SyncAppearance();
                        Appearance(false);
                    }
                };
            }
            F<Slider>(settings, "BackgroundOpacity").ValueChanged += delegate
            {
                if (!initializing && !syncing)
                {
                    pref.Bg = (int)F<Slider>(settings, "BackgroundOpacity").Value;
                    Appearance(false);
                }
            };
            F<Slider>(settings, "CardOpacity").ValueChanged += delegate
            {
                if (!initializing && !syncing)
                {
                    pref.Card = (int)F<Slider>(settings, "CardOpacity").Value;
                    Appearance(false);
                }
            };
            F<Slider>(settings, "UiScale").ValueChanged += delegate
            {
                if (!initializing && !syncing)
                {
                    pref.Scale = (int)F<Slider>(settings, "UiScale").Value;
                    Appearance(true);
                }
            };
            Click(settings, "ResetLook", delegate
            {
                pref.Skin = "midnight";
                pref.Accent = "";
                pref.Bg = 100;
                pref.Card = 100;
                pref.Scale = 100;
                SyncAppearance();
                Appearance(true);
            });
            Click(settings, "ApplyAccent", ApplyAccent);
            F<TextBox>(settings, "AccentHex").KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.Key == Key.Enter)
                {
                    ApplyAccent();
                    e.Handled = true;
                }
            };
            Click(settings, "ClearAccent", delegate
            {
                pref.Accent = "";
                SyncAppearance();
                Appearance(false);
            });

            // General preferences and diagnostics
            Toggle(settings, "AlwaysTop", delegate(bool v)
            {
                pref.Top = v;
                main.Topmost = v;
                settings.Topmost = v;
                Changed();
            });
            Toggle(settings, "ShowStats", delegate(bool v)
            {
                pref.Stats = v;
                Changed();
            });
            Toggle(settings, "BackupSaves", delegate(bool v)
            {
                pref.Backup = v;
                Changed();
            });
            Click(settings, "OpenBackups", delegate
            {
                try
                {
                    Directory.CreateDirectory(BackupPath);
                    Process.Start("explorer.exe", "\"" + BackupPath + "\"");
                }
                catch (Exception ex)
                {
                    Log(ex.Message);
                }
            });
            Click(settings, "CopyLog", delegate
            {
                try
                {
                    Clipboard.SetText(logText);
                    Notify("Diagnostics copied.");
                }
                catch (Exception ex)
                {
                    Notify(ex.Message);
                }
            });

            // Window lifecycle and settings persistence
            main.Closing += delegate(object sender, System.ComponentModel.CancelEventArgs e)
            {
                if (!Disconnect())
                {
                    e.Cancel = true;
                    return;
                }
                closing = true;
                timer.Stop();
                CaptureSize();
                SaveNow();
                settings.Close();
            };
            settings.Closing += delegate(object sender, System.ComponentModel.CancelEventArgs e)
            {
                if (!closing)
                {
                    e.Cancel = true;
                    settings.Hide();
                }
            };
            main.SizeChanged += delegate
            {
                if (!initializing)
                    MarkSave();
            };
            main.LocationChanged += delegate
            {
                if (!initializing)
                    MarkSave();
            };
            settings.SizeChanged += delegate
            {
                if (!initializing)
                    MarkSave();
            };
            SyncRecruit();
            SyncCash();
            SyncCombat();
            SyncAppearance();
            syncing = true;
            F<CheckBox>(settings, "AlwaysTop").IsChecked = pref.Top;
            F<CheckBox>(settings, "ShowStats").IsChecked = pref.Stats;
            F<CheckBox>(settings, "BackupSaves").IsChecked = pref.Backup;
            syncing = false;
            initializing = false;
            Appearance(false);
            Roll();
            Refresh();
            Log("DudeForge 0.6.0 • Individual combat controls");
            Log("Supported executable SHA-256: " + HookSession.ExpectedHash);
            Log("Use an ordinary offline single-player run.");
            timer.Interval = TimeSpan.FromMilliseconds(250);
            timer.Tick += delegate
            {
                Tick();
            };
            timer.Start();
        }

        // Window loading and shared UI helpers
        Window LoadWindow(string file)
        {
            using (XmlReader r = XmlReader.Create(Path.Combine(folder, file)))
                return (Window)XamlReader.Load(r);
        }

        static T F<T>(Window w, string name) where T : class
        {
            T c = w.FindName(name) as T;
            if (c == null)
                throw new InvalidOperationException("Missing UI element " + name);
            return c;
        }

        static void Click(Window w, string n, Action a)
        {
            F<Button>(w, n).Click += delegate
            {
                a();
            };
        }

        void Toggle(Window w, string n, Action<bool> a)
        {
            CheckBox c = F<CheckBox>(w, n);
            RoutedEventHandler h = delegate
            {
                if (!initializing && !syncing)
                    a(c.IsChecked == true);
            };
            c.Checked += h;
            c.Unchecked += h;
        }

        static void WireWindow(Window w, string header, string resize)
        {
            F<Grid>(w, header).MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
            {
                if (e.LeftButton == MouseButtonState.Pressed)
                {
                    try
                    {
                        w.DragMove();
                    }
                    catch (InvalidOperationException)
                    {
                    }
                }
            };
            F<Thumb>(w, resize).DragDelta += delegate(object sender, DragDeltaEventArgs e)
            {
                w.Width = Math.Max(w.MinWidth, Math.Min(1800, w.Width + e.HorizontalChange));
                w.Height = Math.Max(w.MinHeight, Math.Min(1800, w.Height + e.VerticalChange));
            };
        }

        public void Run()
        {
            Application.Current.Run(main);
        }

        void ShowSettings()
        {
            if (!settings.IsVisible)
            {
                if (settings.Owner == null)
                    settings.Owner = main;
                settings.Show();
            }
            settings.Activate();
        }

        void SelectPage(string s)
        {
            foreach (string p in new string[]
            {
                "Recruit",
                "Combat",
                "Cash",
                "Appearance",
                "General",
                "Diagnostics"
            }) F<FrameworkElement>(settings, p + "Page").Visibility = p == s ? Visibility.Visible : Visibility.Collapsed;
        }

        static string SkinName(string k)
        {
            return "Skin" + char.ToUpperInvariant(k[0]) + k.Substring(1);
        }

        // Recruitment settings
        void SyncRecruit()
        {
            syncing = true;
            F<CheckBox>(main, "Enabled").IsChecked = pref.Enabled;
            F<RadioButton>(settings, "FixedMode").IsChecked = pref.Mode == 0;
            F<RadioButton>(settings, "RandomMode").IsChecked = pref.Mode == 1;
            F<RadioButton>(settings, "TimedMode").IsChecked = pref.Mode == 2;
            F<TextBox>(settings, "FixedValue").Text = pref.Fixed.ToString();
            F<TextBox>(settings, "MinValue").Text = pref.Min.ToString();
            F<TextBox>(settings, "MaxValue").Text = pref.Max.ToString();
            F<TextBox>(settings, "IntervalValue").Text = pref.Interval.ToString();
            syncing = false;
            UpdateModeFields();
        }

        void UpdateModeFields()
        {
            bool f = F<RadioButton>(settings, "FixedMode").IsChecked == true;
            F<TextBox>(settings, "FixedValue").IsEnabled = f;
            F<TextBox>(settings, "MinValue").IsEnabled = !f;
            F<TextBox>(settings, "MaxValue").IsEnabled = !f;
            F<TextBox>(settings, "IntervalValue").IsEnabled = F<RadioButton>(settings, "TimedMode").IsChecked == true;
        }

        static bool Integer(TextBox t, int lo, int hi, out int n)
        {
            return int.TryParse(t.Text.Trim(), out n) && n >= lo && n <= hi;
        }

        void ApplyRecruit()
        {
            int mode = F<RadioButton>(settings, "FixedMode").IsChecked == true ? 0 : F<RadioButton>(settings, "RandomMode").IsChecked == true ? 1 : 2;
            int fix = pref.Fixed, min = pref.Min, max = pref.Max, interval = pref.Interval;
            if ((mode == 0 && !Integer(F<TextBox>(settings, "FixedValue"), 1, 1000, out fix))
                || (mode != 0 && (!Integer(F<TextBox>(settings, "MinValue"), 1, 1000, out min)
                || !Integer(F<TextBox>(settings, "MaxValue"), 1, 1000, out max) || min > max))
                || (mode == 2 && !Integer(F<TextBox>(settings, "IntervalValue"), 1, 3600, out interval)))
            {
                Notify("Use whole numbers: 1–1000; minimum ≤ maximum; interval 1–3600.");
                return;
            }
            pref.Mode = mode;
            pref.Fixed = fix;
            pref.Min = min;
            pref.Max = max;
            pref.Interval = interval;
            Roll();
            SendConfig();
            Changed();
            Notify(pref.Performance ? "Performance mode is on — recruitment stays 1×." : "Recruitment settings applied.");
        }

        // Combat power and performance mode
        void SyncCombat()
        {
            syncing = true;
            F<CheckBox>(main, "Performance").IsChecked = pref.Performance;
            F<CheckBox>(main, "CombatEnabled").IsChecked = pref.CombatEnabled;
            F<Slider>(main, "CombatMultiplierSlider").Value = pref.CombatMultiplier;
            F<TextBlock>(main, "CombatMultiplierValue").Text = pref.CombatMultiplier + "×";
            foreach (int stat in CombatProfile.StatIds)
            {
                bool custom = pref.Combat.GetOverride(stat) != 0;
                int value = pref.Combat.Effective(stat, pref.CombatMultiplier);
                F<CheckBox>(settings, "StatOverride" + stat).IsChecked = custom;
                Slider slider = F<Slider>(settings, "StatSlider" + stat);
                slider.IsEnabled = custom;
                slider.Opacity = custom ? 1 : .55;
                slider.Value = value;
                F<TextBlock>(settings, "StatValue" + stat).Text = value + "×";
            }
            F<TextBlock>(settings, "CustomSummary").Text = "31 controls · " + pref.Combat.CustomCount() +
                " overridden · master " + pref.CombatMultiplier + "×";
            syncing = false;
        }

        void QueueCombat()
        {
            // Coalesce slider moves before writing configuration to the game.
            combatPending = true;
            combatApplyAfter = clock.Elapsed.TotalSeconds + .3;
            Changed();
        }

        bool SendCombat(bool allowAttach)
        {
            if (session == null || !session.Alive)
                return true;
            try
            {
                // Verify every newly requested path before changing any active configuration.
                for (int i = 0; i < combatSessions.Length; i++)
                    if (combatSessions[i] == null)
                {
                    if (pref.Combat.Config(i, pref.CombatMultiplier, pref.CombatEnabled) == 1)
                        continue;
                    if (!allowAttach)
                        return false;
                    combatSessions[i] = CombatSession.Attach(combatTemplate, i, session);
                    observedCombat[i] = false;
                    writtenCombat[i] = null;
                    Log("Verified combat site: " + CombatSession.Names[i] + ".");
                }
                for (int i = 0; i < combatSessions.Length; i++)
                {
                    uint value = pref.Combat.Config(i, pref.CombatMultiplier, pref.CombatEnabled);
                    if (combatSessions[i] != null && writtenCombat[i] != value)
                    {
                        combatSessions[i].SetConfig(value);
                        writtenCombat[i] = value;
                        Log("Combat: " + CombatSession.Names[i] + " · " + value + "×");
                    }
                }
                combatError = "";
                combatPollAfter = 0;
                return true;
            }
            catch (Exception e)
            {
                combatError = e.Message;
                Log("Combat hook: " + e.Message);
                Notify("Combat hook failed; recruitment and cash are independent.");
                // Roll back partial attachment or configuration instead of leaving a half-enabled boost.
                for (int i = 0; i < combatSessions.Length; i++)
                    if (combatSessions[i] != null)
                        try
                {
                    combatSessions[i].Detach();
                    combatSessions[i] = null;
                    writtenCombat[i] = null;
                }
                catch (Exception restore)
                {
                    Log("Combat restore failed: " + restore.Message);
                }
                return false;
            }
        }

        // Battle cash settings
        void SyncCash()
        {
            syncing = true;
            F<CheckBox>(main, "CashEnabled").IsChecked = pref.CashEnabled;
            F<TextBox>(settings, "CashValue").Text = pref.CashMultiplier.ToString();
            syncing = false;
        }

        void ApplyCash()
        {
            int n;
            if (!Integer(F<TextBox>(settings, "CashValue"), 1, 1000, out n))
            {
                Notify("Enter a whole-number multiplier from 1 to 1000.");
                return;
            }
            pref.CashMultiplier = n;
            pref.CashEnabled = true;
            SyncCash();
            bool ok = SendCash(true);
            Changed();
            Notify(ok ? "Cash multiplier saved; applies to the next battle cash credit." : "Cash hook unavailable. See diagnostics.");
        }

        bool SendCash(bool allowAttach)
        {
            if (session == null || !session.Alive)
                return true;
            try
            {
                if (cashSession == null && allowAttach)
                {
                    cashSession = CashSession.Attach(cashTemplate);
                    writtenCash = null;
                    reportedCashCredits = 0;
                    Log("Battle wallet-credit hook verified and attached. Waiting for a cash award.");
                }
                if (cashSession == null)
                    return false;
                uint value = pref.CashEnabled ? (uint)pref.CashMultiplier : 1u;
                if (writtenCash != value)
                {
                    cashSession.SetConfig(value);
                    writtenCash = value;
                    Log("Cash earnings: " + value + "×.");
                }
                cashError = "";
                return true;
            }
            catch (Exception e)
            {
                cashError = e.Message;
                Log("Cash hook: " + e.Message);
                Notify("Cash hook failed. Recruitment remains independent.");
                return false;
            }
        }

        // Appearance and theme customization
        void SyncAppearance()
        {
            syncing = true;
            foreach (string k in Palette.All.Keys)
                F<RadioButton>(settings, SkinName(k)).IsChecked = k == pref.Skin;
            F<Slider>(settings, "BackgroundOpacity").Value = pref.Bg;
            F<Slider>(settings, "CardOpacity").Value = pref.Card;
            F<Slider>(settings, "UiScale").Value = pref.Scale;
            F<TextBox>(settings, "AccentHex").Text = string.IsNullOrEmpty(pref.Accent) ? Palette.All[pref.Skin].Accent : pref.Accent;
            syncing = false;
        }

        void ApplyAccent()
        {
            string c = F<TextBox>(settings, "AccentHex").Text.Trim();
            if (c.Length != 7 || !Palette.ValidAccent(c))
            {
                Notify("Enter a color such as #5AB8FF.");
                return;
            }
            pref.Accent = c.ToUpperInvariant();
            Appearance(false);
            Notify("Custom accent applied.");
        }

        void Appearance(bool fit)
        {
            Palette.Apply(pref);
            F<TextBlock>(settings, "BgPercent").Text = pref.Bg + "%";
            F<TextBlock>(settings, "CardPercent").Text = pref.Card + "%";
            F<TextBlock>(settings, "ScalePercent").Text = pref.Scale + "%";
            double scale = pref.Scale / 100.0;
            F<Grid>(main, "MainLayout").LayoutTransform = new ScaleTransform(scale, scale);
            main.MinWidth = 365 * scale;
            main.MinHeight = 450 * scale;
            if (fit)
            {
                main.Width = Math.Max(main.MinWidth, main.Width * scale / oldScale);
                main.Height = Math.Max(main.MinHeight, main.Height * scale / oldScale);
            }
            oldScale = scale;
            Changed();
        }

        // Status messages, diagnostics, and settings persistence
        void Notify(string text)
        {
            F<TextBlock>(settings, "SettingsStatus").Text = text;
        }

        void Changed()
        {
            Refresh();
            MarkSave();
        }

        void MarkSave()
        {
            saveDirty = true;
            saveAfter = clock.Elapsed.TotalSeconds + .4;
        }

        void CaptureSize()
        {
            if (main.WindowState == WindowState.Normal)
            {
                pref.Width = main.Width;
                pref.Height = main.Height;
                pref.X = main.Left;
                pref.Y = main.Top;
            }
            pref.SettingsWidth = settings.Width;
            pref.SettingsHeight = settings.Height;
        }

        void SaveNow()
        {
            try
            {
                CaptureSize();
                pref.Save();
            }
            catch (Exception e)
            {
                Log("Settings save failed: " + e.Message);
            }
            saveDirty = false;
        }

        void Log(string message)
        {
            logText += DateTime.Now.ToString("HH:mm:ss") + "  " + message + Environment.NewLine;
            F<TextBox>(settings, "LogBox").Text = logText;
            F<TextBox>(settings, "LogBox").ScrollToEnd();
        }

        // Recruitment randomization and configuration
        void Roll()
        {
            currentRoll = rng.Next(pref.Min, pref.Max + 1);
            nextRoll = clock.Elapsed.TotalSeconds + pref.Interval;
        }

        uint Configuration()
        {
            if (pref.Performance || !pref.Enabled)
                return 1;
            if (pref.Mode == 0)
                return (uint)pref.Fixed;
            if (pref.Mode == 1)
                return 0x80000000u | ((uint)pref.Max << 10) | (uint)pref.Min;
            return (uint)currentRoll;
        }

        bool SendConfig()
        {
            if (session == null)
                return true;
            try
            {
                uint cfg = Configuration();
                if (writtenConfig != cfg)
                {
                    session.SetConfig(cfg);
                    writtenConfig = cfg;
                }
                lastError = "";
                return true;
            }
            catch (Exception e)
            {
                lastError = e.Message;
                Log("Apply failed: " + e.Message);
                Notify("Game update failed. See diagnostics.");
                return false;
            }
        }

        // Dashboard state and status polling
        void Refresh()
        {
            bool live = session != null && session.Alive;
            F<TextBlock>(main, "Status").Text = busy ? "Connecting…" : live ? (lastError == "" ? "Connected  ·  PID " + session.Pid : "Connected — update error") : "Not connected";
            F < System.Windows.Shapes.Ellipse > (main, "StatusDot").Fill = (Brush) Application.Current.Resources[live ? "Accent" : "Muted"];
            F<Button>(main, "Attach").IsEnabled = !busy && session == null;
            F<Button>(main, "Detach").IsEnabled = !busy && session != null;
            syncing = true;
            F<CheckBox>(main, "Enabled").IsChecked = pref.Enabled;
            syncing = false;
            F<TextBlock>(main, "Multiplier").Text = pref.Performance ? "1×" : !pref.Enabled ? "1×" : pref.Mode == 0 ? pref.Fixed + "×" : pref.Mode == 1 ? pref.Min + "–" + pref.Max + "×" : currentRoll + "×";
            F<TextBlock>(main, "ModeLabel").Text = pref.Performance ? "Performance mode" : !pref.Enabled ? "Multiplier disabled" : pref.Mode == 0 ? "Fixed multiplier" : pref.Mode == 1 ? "Random per recruit" : "Timed random";
            double remaining = Math.Max(0, nextRoll - clock.Elapsed.TotalSeconds);
            bool timed = !pref.Performance && pref.Mode == 2 && pref.Enabled;
            F<TextBlock>(main, "RollLabel").Text = pref.Performance ? "One recruit per press. Turn off Performance mode to use recruit presets." : !pref.Enabled ? "Normal recruitment; 1×." : pref.Mode == 0 ? "Each standard recruit uses this multiplier." : pref.Mode == 1 ? "A fresh roll between " + pref.Min + "× and " + pref.Max + "×." : "Next roll in " + Math.Ceiling(remaining) + "s  ·  " + pref.Min + "–" + pref.Max + "×";
            ProgressBar progress = F<ProgressBar>(main, "RollProgress");
            progress.Visibility = timed ? Visibility.Visible : Visibility.Collapsed;
            progress.Value = Math.Min(100, 100 * remaining / pref.Interval);
            F<Button>(main, "Reroll").Visibility = timed ? Visibility.Visible : Visibility.Collapsed;
            syncing = true;
            F<CheckBox>(main, "CashEnabled").IsChecked = pref.CashEnabled;
            syncing = false;
            F<CheckBox>(main, "Enabled").IsEnabled = !pref.Performance;
            syncing = true;
            F<CheckBox>(main, "Performance").IsChecked = pref.Performance;
            F<CheckBox>(main, "CombatEnabled").IsChecked = pref.CombatEnabled;
            syncing = false;
            F<TextBlock>(main, "CombatMultiplierValue").Text = pref.CombatMultiplier + "×";
            int activePaths = pref.Combat.ActivePathCount(pref.CombatMultiplier, pref.CombatEnabled);
            int customCount = pref.Combat.CustomCount();
            string combatStatus = live && combatError != "" ? "Combat hook error · diagnostics" :
                activePaths == 0 ? "Normal combat stats · 1×" :
                !live ? "Ready · applies on stat refresh" :
                combatPending ? "Applying multiplier…" : "Waiting for stat refresh";
            if (live && combatError == "" && activePaths > 0 && !combatPending)
            {
                if (clock.Elapsed.TotalSeconds >= combatPollAfter)
                {
                    combatPollAfter = clock.Elapsed.TotalSeconds + 1;
                    try
                    {
                        ulong hits = 0;
                        int seen = 0;
                        for (int i = 0; i < combatSessions.Length; i++)
                        {
                            if (combatSessions[i] == null || pref.Combat.Config(i, pref.CombatMultiplier, pref.CombatEnabled) == 1)
                                continue;
                            uint count = combatSessions[i].Status();
                            hits += count;
                            if (count > 0)
                            {
                                seen++;
                                if (!observedCombat[i])
                                {
                                    observedCombat[i] = true;
                                    Log("Boost observed: " + CombatSession.Names[i] + ".");
                                }
                            }
                        }
                        combatObservation = hits > 0 ? "Boost activity · " + seen + "/" +
                            activePaths + " active paths · " + hits + " cumulative updates" : "Waiting for stat refresh";
                    }
                    catch (Exception ex)
                    {
                        combatError = ex.Message;
                        Log("Combat status: " + ex.Message);
                    }
                }
                combatStatus = combatError != "" ? "Combat hook error · diagnostics" : combatObservation;
            }
            F<TextBlock>(main, "CombatStatus").Text = combatStatus + (customCount > 0 ? " · " + customCount + " custom" : "");
            F<TextBlock>(main, "CashMultiplier").Text = (pref.CashEnabled ? pref.CashMultiplier : 1) + "×";
            string cashStatus = live && cashError != "" ? "Cash hook error · diagnostics" : !pref.CashEnabled ? "Disabled · normal earnings" : !live ? "Waiting for game" : cashSession == null ? "Cash hook not attached" : "Attached · waiting for next wallet credit";
            if (cashSession != null && cashSession.Alive && cashError == "")
                try
            {
                double[] award = cashSession.Status();
                if (award[0] > reportedCashCredits)
                {
                    reportedCashCredits = award[0];
                    Log("Cash credit #" + award[0].ToString("0") + ": " + award[1].ToString("0.##")
                        + " → " + award[2].ToString("0.##") + " (" + award[3].ToString("0") + "×).");
                }
                if (pref.CashEnabled && award[0] > 0 && award[3] == pref.CashMultiplier)
                    cashStatus = "Wallet credit: " + award[1].ToString("0.##") + " → " + award[2].ToString("0.##")
                        + " · " + award[0].ToString("0") + " awards";
            }
            catch (Exception e)
            {
                cashError = e.Message;
                Log("Cash status: " + e.Message);
                cashStatus = "Cash status unavailable · diagnostics";
            }
            F<TextBlock>(main, "CashStatus").Text = cashStatus;
            foreach (int n in new int[]
            {
                1, 5, 10, 25
            }) F<Button>(main, "CashPreset" + n).BorderBrush = (Brush) Application.Current.Resources[pref.CashEnabled && pref.CashMultiplier == n ? "Accent" : "Line"];
            F<Border>(main, "StatsCard").Visibility = pref.Stats ? Visibility.Visible : Visibility.Collapsed;
            foreach (int n in new int[]
            {
                1, 5, 10, 25, 50, 100
            })
            {
                F<Button>(main, "Preset" + n).IsEnabled = !pref.Performance;
                F<Button>(main, "Preset" + n).BorderBrush = (Brush) Application.Current.Resources[!pref.Performance && pref.Enabled && pref.Mode == 0 && pref.Fixed == n ? "Accent" : "Line"];
            }
            string clicks = "—", calls = "—", last = "—";
            if (live && pref.Stats)
                try
            {
                uint[] st = session.Status();
                clicks = st[2].ToString();
                calls = st[3].ToString();
                last = st[2] > 0 ? st[1] + "×" : "—";
            }
            catch (Exception e)
            {
                if (lastError != e.Message)
                {
                    Log("Status: " + e.Message);
                    lastError = e.Message;
                }
            }
            F<TextBlock>(main, "Clicks").Text = clicks;
            F<TextBlock>(main, "Calls").Text = calls;
            F<TextBlock>(main, "LastRoll").Text = last;
        }

        void Tick()
        {
            if (busy)
                return;
            if (session != null && !session.Alive)
            {
                session.Dispose();
                session = null;
                if (cashSession != null)
                {
                    cashSession.Dispose();
                    cashSession = null;
                }
                writtenCash = null;
                cashError = "";
                for (int i = 0; i < combatSessions.Length; i++)
                {
                    if (combatSessions[i] != null)
                        combatSessions[i].Dispose();
                    combatSessions[i] = null;
                    writtenCombat[i] = null;
                }
                combatError = "";
                writtenConfig = null;
                lastError = "";
                Log("Game exited. Memory modification removed.");
            }
            if (combatPending && clock.Elapsed.TotalSeconds >= combatApplyAfter)
            {
                combatPending = false;
                SendCombat(true);
            }
            if (!pref.Performance && pref.Mode == 2 && pref.Enabled && clock.Elapsed.TotalSeconds >= nextRoll)
            {
                Roll();
                SendConfig();
            }
            Refresh();
            if (saveDirty && clock.Elapsed.TotalSeconds >= saveAfter)
                SaveNow();
        }

        // Game attachment and restoration
        void Connect()
        {
            if (session != null || busy)
                return;
            if (MessageBox.Show(main, "Attach at the main menu or stable screen. Use only in an offline single-player run, not Daily Dude or leaderboard runs.", "Attach DudeForge", MessageBoxButton.OKCancel, MessageBoxImage.Warning) != MessageBoxResult.OK)
                return;
            busy = true;
            Refresh();
            try
            {
                if (pref.Backup)
                    Backup();
                session = HookSession.Attach(template);
                writtenConfig = null;
                Roll();
                if (!SendConfig())
                    throw new InvalidOperationException(lastError);
                Log("Attached to verified game build" + (session.ResumedExisting ? " (recovered existing hook)." : "."));
                SendCash(true);
                SendCombat(true);
            }
            catch (Exception e)
            {
                if (session != null)
                {
                    try
                    {
                        session.Detach();
                        session = null;
                    }
                    catch (Exception restore)
                    {
                        Log("Restore failed: " + restore.Message);
                    }
                }
                Log("Attach failed: " + e.Message);
                MessageBox.Show(main, e.Message, "Attach failed", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                busy = false;
                Refresh();
            }
        }

        bool Disconnect()
        {
            if (session == null && cashSession == null)
                return true;
            try
            {
                for (int i = 0; i < combatSessions.Length; i++)
                    if (combatSessions[i] != null)
                {
                    combatSessions[i].Detach();
                    combatSessions[i] = null;
                    writtenCombat[i] = null;
                }
                combatError = "";
                if (cashSession != null)
                {
                    cashSession.Detach();
                    cashSession = null;
                    writtenCash = null;
                    cashError = "";
                    Log("Original cash reward call restored.");
                }
                if (session != null)
                    session.Detach();
                session = null;
                writtenConfig = null;
                lastError = "";
                Log("Original recruit call restored. No game files changed.");
                Refresh();
                return true;
            }
            catch (Exception e)
            {
                Log("Restore failed: " + e.Message);
                MessageBox.Show(main, "Close the game before closing DudeForge. The original call could not be confirmed restored.\n" + e.Message, "Restore warning", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
        }

        // Save snapshots
        static void CopyDir(string source, string dest)
        {
            if ((File.GetAttributes(source) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Unsafe reparse-point directory: " + source);
            Directory.CreateDirectory(dest);
            foreach (string f in Directory.GetFiles(source))
            {
                if ((File.GetAttributes(f) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("Unsafe reparse-point file: " + f);
                File.Copy(f, Path.Combine(dest, Path.GetFileName(f)), false);
            }
            foreach (string d in Directory.GetDirectories(source))
                CopyDir(d, Path.Combine(dest, Path.GetFileName(d)));
        }

        void Backup()
        {
            string source = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HowManyDudes");
            if (!Directory.Exists(source))
            {
                Log("No local save folder; no snapshot made.");
                return;
            }
            string dest = Path.Combine(BackupPath, DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff", CultureInfo.InvariantCulture));
            CopyDir(source, dest);
            Log("Save snapshot: " + dest);
        }

    }

    // Application entry point
    public static class Entry
    {
        [STAThread] public static void Run(string directory)
        {
            if (!Environment.Is64BitProcess)
                throw new InvalidOperationException("Use 64-bit Windows PowerShell.");
            bool created;
            using (Mutex mutex = new Mutex(true, @"Local\ForeverDudesRecruitManager", out created))
            {
                if (!created)
                {
                    MessageBox.Show("DudeForge is already open.");
                    return;
                }
                Application app = new Application();
                app.ShutdownMode = ShutdownMode.OnMainWindowClose;
                using (XmlReader r = XmlReader.Create(Path.Combine(directory, "Theme.xaml")))
                    app.Resources.MergedDictionaries.Add((ResourceDictionary) XamlReader.Load(r));
                Manager manager = new Manager(directory);
                manager.Run();
            }
        }

    }

}
