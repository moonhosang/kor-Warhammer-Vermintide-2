// 워해머: 버민타이드 2 한글 덧자막 설치기. 윈도우 10에 들어 있는 것(.NET 4.5 이상, C# 5)만 쓴다
// exe를 나눠 주지 않는다. 함께 받은 C# 소스를 윈도우에 들어 있는 컴파일러로 이 컴퓨터에서 만들어 넣는다
// 게임 파일은 고치지 않는다. 게임 폴더에 VT2_Korean_Overlay 폴더 하나를 더할 뿐이고, 제거하면 그대로 없어진다
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace VT2Ko
{
    public class Oops : Exception { public Oops(string s) : base(s) { } }

    static class Util
    {
        // 백신이 처음 보는 파일을 잠시 붙잡는 일이 있어, 막히면 조금 기다렸다 다시 한다
        public static void Try(Action a) { for (int i = 0; ; i++) try { a(); return; } catch (Exception e) { if (!(e is IOException || e is UnauthorizedAccessException) || i >= 20) throw; Thread.Sleep(250); } }
        public static void Delete(string p) { if (File.Exists(p)) Try(delegate { File.SetAttributes(p, FileAttributes.Normal); File.Delete(p); }); }
        public static void Wipe(string d) { if (Directory.Exists(d)) Try(delegate { Directory.Delete(d, true); }); }
    }

    // ---- 소스를 exe로 만든다 ----
    static class Maker
    {
        // 앞의 것부터 해 본다. 윈도우 10에는 노란 테두리를 숨기는 기능이, 더 옛날 윈도우 10에는 커서를 숨기는 기능도 없어 그 부분을 빼고 만든다
        static readonly string[] Ways = { "", "NOBORDER", "NOBORDER;NOCURSOR" };
        public static void Build(string home, string exe)
        {
            string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows), net = Path.Combine(win, @"Microsoft.NET\Framework64\v4.0.30319"), meta = Path.Combine(win, Environment.Is64BitProcess ? @"System32\WinMetadata" : @"Sysnative\WinMetadata");
            if (!File.Exists(Path.Combine(net, "csc.exe"))) throw new Oops("윈도우의 C# 컴파일러를 찾지 못했습니다. 64비트 윈도우 10이나 11이 필요합니다.");
            if (!File.Exists(Path.Combine(meta, "Windows.Graphics.winmd"))) throw new Oops("이 윈도우에서는 쓸 수 없습니다. 윈도우 10(1903 이상)이나 11이 필요합니다.");
            // 경로에 한글이 있어도 탈이 없게, 임시 폴더에 소스를 모아 그 안에서 짧은 이름으로 만든다
            string dir = Path.Combine(Path.GetTempPath(), "vt2ko-" + Guid.NewGuid().ToString("N")), said = ""; Directory.CreateDirectory(dir);
            try
            {
                foreach (var f in Setup.Code) File.Copy(Path.Combine(home, f), Path.Combine(dir, f));
                var refs = new[] { "System.Runtime.WindowsRuntime", "System.Runtime", "System.Runtime.InteropServices.WindowsRuntime", "System.Threading.Tasks" }.Select(x => Path.Combine(net, x + ".dll")).Concat(new[] { "Foundation", "Graphics", "Media", "Globalization", "Storage", "Security" }.Select(x => Path.Combine(meta, "Windows." + x + ".winmd")));
                foreach (var way in Ways)
                {
                    var i = new ProcessStartInfo(Path.Combine(net, "csc.exe"), "/nologo /noconfig /codepage:65001 /utf8output /o+ /target:winexe /platform:x64 /out:VT2KoreanOverlay.exe " + (way == "" ? "" : "/define:" + way + " ") + "/r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll " + string.Join(" ", refs.Select(x => "/r:\"" + x + "\"")) + " " + string.Join(" ", Setup.Code)) { WorkingDirectory = dir, UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8 };
                    using (var p = Process.Start(i)) { said = p.StandardOutput.ReadToEnd(); p.WaitForExit(); if (p.ExitCode == 0) { Setup.Made = way; break; } }
                }
                var made = Path.Combine(dir, "VT2KoreanOverlay.exe"); if (!File.Exists(made)) throw new Oops("덧자막을 만들지 못했습니다. 윈도우 10(1903 이상)이나 11이 필요합니다.\n\n" + string.Join("\n", said.Split('\n').Take(3)));
                Util.Try(delegate { File.Copy(made, exe, true); });
            }
            catch (FileNotFoundException) { throw new Oops("백신이 방금 만든 VT2KoreanOverlay.exe를 격리했습니다. 백신의 보호 기록에서 이 파일을 허용한 뒤 다시 설치해 주십시오."); }
            finally { try { Util.Wipe(dir); } catch { } }
        }
    }

    // ---- 게임 폴더 ----
    class Game
    {
        public const string Exe = "start_protected_game.exe", Folder = "VT2_Korean_Overlay", List = "KO_installed.txt"; public readonly string Dir, To;
        public Game(string d) { try { d = Path.GetFullPath(d); } catch (ArgumentException) { } Dir = d; To = Path.Combine(d, Folder); }
        public string Program { get { return Path.Combine(To, "VT2KoreanOverlay.exe"); } }
        // Steam 실행 옵션에 넣을 한 줄
        public string Line { get { return "\"" + Program + "\" %command%"; } }
        public static bool Is(string d) { try { return !string.IsNullOrEmpty(d) && File.Exists(Path.Combine(d, Exe)) && Directory.Exists(Path.Combine(d, "bundle")); } catch { return false; } }
        static List<string> Roots()
        {
            var roots = new List<string>();
            foreach (var k in new[] { @"HKEY_CURRENT_USER\Software\Valve\Steam|SteamPath", @"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam|InstallPath", @"HKEY_LOCAL_MACHINE\SOFTWARE\Valve\Steam|InstallPath" }) { var p = k.Split('|'); var v = Registry.GetValue(p[0], p[1], null) as string; if (!string.IsNullOrEmpty(v)) roots.Add(v.Replace('/', '\\')); }
            roots.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam"));
            foreach (var s in roots.ToArray())
                try { var f = Path.Combine(s, @"steamapps\libraryfolders.vdf"); if (File.Exists(f)) foreach (Match m in Regex.Matches(File.ReadAllText(f), "\"(?:path|\\d+)\"\\s+\"([^\"]*[\\\\/][^\"]*)\"")) roots.Add(m.Groups[1].Value.Replace(@"\\", @"\")); } catch { }
            return roots;
        }
        public static string Find() { foreach (var s in Roots()) { var d = Path.Combine(s, @"steamapps\common\Warhammer Vermintide 2"); if (Is(d)) return d; } return null; }
        // 설치 목록: 첫 줄 "VT2K 1", 둘째 줄 버전. 1.2.11까지는 손으로 넣었으므로 목록이 없다
        public string Installed { get { var p = Path.Combine(To, List); if (File.Exists(p)) { var l = File.ReadAllLines(p, Encoding.UTF8); if (l.Length > 1 && l[0].StartsWith("VT2K ")) return l[1]; } return File.Exists(Program) ? "예전" : null; } }
        public bool Running()
        {
            foreach (var p in Process.GetProcessesByName("VT2KoreanOverlay")) using (p) { string at = null; try { at = p.MainModule.FileName; } catch { } if (at == null || at.StartsWith(To + "\\", StringComparison.OrdinalIgnoreCase)) return true; }
            return false;
        }
        public bool Writable() { try { var p = Path.Combine(Dir, "vt2ko" + Guid.NewGuid().ToString("N") + ".tmp"); File.WriteAllText(p, ""); File.Delete(p); return true; } catch { return false; } }
        void Ready() { if (!Is(Dir)) throw new Oops("게임 폴더가 아닙니다: " + Dir); if (Running()) throw new Oops("덧자막이 켜져 있습니다. 게임을 끄고 10초쯤 기다린 뒤 다시 눌러 주십시오.\n\n그래도 이 창이 나오면 작업 표시줄 오른쪽의 덧자막 아이콘을 오른쪽 단추로 눌러 \"끝내기\"를 고르십시오."); }

        public void Install(string home, string ver, Action<string, double> say)
        {
            Ready(); say("덧자막을 만들고 있습니다", .1); var tmp = Path.Combine(Dir, Folder + ".new");
            try
            {
                // 옆 폴더에 모두 갖춘 다음에 옮긴다. 여기서 멈추면 쓰던 것이 그대로 남는다
                Util.Wipe(tmp); Directory.CreateDirectory(tmp); Maker.Build(home, Path.Combine(tmp, "VT2KoreanOverlay.exe")); say("파일을 넣고 있습니다", .8);
                foreach (var f in Setup.Files) File.Copy(Path.Combine(home, f), Path.Combine(tmp, f));
                Ready(); Directory.CreateDirectory(To); Put(Path.Combine(To, List), "VT2K 1", ver + "?");
                foreach (var f in Setup.Files.Concat(new[] { "VT2KoreanOverlay.exe" })) { string at = Path.Combine(To, f); Util.Delete(at); Util.Try(delegate { File.Move(Path.Combine(tmp, f), at); }); }
                Thread.Sleep(300); if (!File.Exists(Program)) throw new Oops("백신이 VT2KoreanOverlay.exe를 격리했습니다. 백신의 보호 기록에서 이 파일을 허용한 뒤 다시 설치해 주십시오.");
                Put(Path.Combine(To, List), "VT2K 1", ver); say("마쳤습니다", 1);
            }
            finally { try { Util.Wipe(tmp); } catch { } }
        }
        static void Put(string p, params string[] l) { Util.Try(delegate { File.WriteAllLines(p, l, new UTF8Encoding(false)); }); }
        // 우리가 넣은 이름만 지운다. 사용자가 넣어 둔 다른 파일이 있으면 폴더째 남긴다
        public void Remove(Action<string, double> say)
        {
            Ready(); say("덧자막을 지우고 있습니다", .3); foreach (var f in Setup.Files.Concat(new[] { "VT2KoreanOverlay.exe", List })) Util.Delete(Path.Combine(To, f));
            if (Directory.Exists(To) && !Directory.EnumerateFileSystemEntries(To).Any()) try { Directory.Delete(To); } catch (IOException) { } say("마쳤습니다", 1);
        }
    }

    // ---- 창 ----
    class Window : Form
    {
        readonly string home, ver; string game; bool busy; readonly Label where, state; readonly Button go, del, pick, copy; readonly ProgressBar bar;
        static readonly Color Ink = Color.FromArgb(38, 30, 22), Paper = Color.FromArgb(247, 242, 232), Gold = Color.FromArgb(150, 108, 36);
        Font F(float s, FontStyle b = FontStyle.Regular) { return new Font("맑은 고딕", s, b); }
        public Window(string dir, string v)
        {
            home = dir; ver = v; Text = "버민타이드 2 한글 덧자막 " + v; Font = F(9.5f); AutoScaleDimensions = new SizeF(96, 96); AutoScaleMode = AutoScaleMode.Dpi; ClientSize = new Size(520, 300); BackColor = Paper; ForeColor = Ink; FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
            Controls.Add(new Label { Text = "워해머: 버민타이드 2", Font = F(15, FontStyle.Bold), ForeColor = Gold, AutoSize = true, Location = new Point(22, 20) });
            Controls.Add(new Label { Text = "한글 덧자막 " + v, Font = F(10.5f), AutoSize = true, Location = new Point(25, 54) });
            where = new Label { UseMnemonic = false, AutoEllipsis = true, Location = new Point(25, 92), Size = new Size(360, 40) }; pick = Btn("폴더 고르기", 392, 88, 102, 30);
            state = new Label { Location = new Point(25, 136), Size = new Size(472, 62) };
            bar = new ProgressBar { Location = new Point(28, 208), Size = new Size(466, 12), Maximum = 1000, Visible = false }; go = Btn("설치", 318, 238, 176, 42); go.Font = F(11, FontStyle.Bold); go.BackColor = Gold; go.ForeColor = Color.White; del = Btn("제거", 222, 238, 86, 42); copy = Btn("Steam에 넣을 줄 복사", 28, 238, 184, 42);
            Controls.AddRange(new Control[] { where, pick, state, bar, go, del, copy }); AcceptButton = go; ActiveControl = go;
            pick.Click += delegate { using (var d = new OpenFileDialog { Title = "게임 폴더의 start_protected_game.exe를 고르십시오", Filter = "게임 실행 파일|start_protected_game.exe", CheckFileExists = true, InitialDirectory = game ?? "" }) if (d.ShowDialog(this) == DialogResult.OK) { string p = Path.GetDirectoryName(d.FileName); if (Game.Is(p)) { game = p; Show2(); } else MessageBox.Show(this, "이 폴더에는 버민타이드 2가 없습니다.", Text); } };
            copy.Click += delegate { try { Clipboard.SetText(new Game(game).Line); state.Text = "복사했습니다. Steam에서 게임을 오른쪽 단추로 눌러\n속성 > 일반 > 실행 옵션 칸에 Ctrl+V로 붙여 넣으십시오."; } catch (System.Runtime.InteropServices.ExternalException) { state.Text = "복사하지 못했습니다. 한 번 더 눌러 주십시오."; } };
            go.Click += delegate { Work(false); };
            del.Click += delegate { if (MessageBox.Show(this, "Steam 실행 옵션에 덧자막을 넣어 두었다면 먼저 지워야 합니다.\n그대로 두면 게임이 켜지지 않습니다.\n\nSteam > 게임의 속성 > 일반 > 실행 옵션 칸을 비우셨습니까?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes) Work(true); };
            FormClosing += delegate(object o, FormClosingEventArgs e) { if (busy) e.Cancel = true; };
            game = Game.Find(); Show2();
        }
        Button Btn(string t, int x, int y, int w, int h) { var b = new Button { Text = t, Location = new Point(x, y), Size = new Size(w, h), FlatStyle = FlatStyle.Flat, BackColor = Color.White }; b.FlatAppearance.BorderColor = Gold; return b; }
        static Version V(string s) { Version v; return Version.TryParse(s ?? "", out v) ? v : null; }
        void Show2()
        {
            pick.Enabled = !busy; if (game == null) { where.Text = "게임을 찾지 못했습니다. 게임 폴더를 골라 주십시오."; state.Text = ""; go.Enabled = del.Enabled = copy.Enabled = false; return; }
            where.Text = game; var was = new Game(game).Installed; go.Enabled = !busy; del.Enabled = copy.Enabled = !busy && was != null; Version a = V(was), b = V(ver);
            if (was == null) { go.Text = "설치"; state.Text = "게임의 원본 파일은 고치지 않습니다.\n게임 폴더에 덧자막 폴더 하나를 더할 뿐입니다."; }
            else if (was == ver) { go.Text = "다시 설치"; state.Text = was + " 버전이 설치되어 있습니다."; }
            else if (was == "예전") { go.Text = "새 버전 설치"; state.Text = "예전 버전이 들어 있습니다. 지우지 않고 바로 바꿀 수 있습니다."; }
            else if (a == null || b == null) { go.Text = "다시 설치"; state.Text = "설치가 도중에 멈춘 흔적이 있습니다. 다시 설치하면 바로잡힙니다."; }
            else { go.Text = b > a ? "새 버전 설치" : "이 버전으로 바꾸기"; state.Text = was + " 버전이 설치되어 있습니다. 제거하지 않고 바로 바꿀 수 있습니다."; }
        }
        void Work(bool remove)
        {
            var g = new Game(game); if (!g.Writable()) { Setup.Admin(home, this); return; }
            busy = true; Show2(); bar.Value = 0; bar.Visible = true; Exception bad = null;
            Action<string, double> say = (s, x) => BeginInvoke((Action)delegate { state.Text = s + "..."; bar.Value = (int)(x * 1000); });
            new Thread(delegate()
            {
                try { if (remove) g.Remove(say); else g.Install(home, ver, say); } catch (Exception e) { bad = e; }
                BeginInvoke((Action)delegate
                {
                    busy = false; bar.Visible = false; Show2();
                    if (bad != null) { state.Text = "마치지 못했습니다."; MessageBox.Show(this, bad is Oops ? bad.Message : "문제가 생겼습니다.\n\n" + bad.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); Show2(); }
                    else state.Text = remove ? "제거했습니다." : "설치했습니다. 이제 Steam과 함께 켜지게 해 둡니다.\n왼쪽 아래 \"Steam에 넣을 줄 복사\"를 누르십시오.\n(이미 넣어 두었다면 그대로 게임을 켜면 됩니다.)";
                });
            }) { IsBackground = true }.Start();
        }
    }

    public static class Setup
    {
        public static readonly string[] Code = { "App.cs", "Reader.cs", "Capture.cs", "Scene.cs", "Matcher.cs", "GameText.cs", "Zstd.cs" };
        public static readonly string[] Files = { "SongMyung-Regular.ttf", "OFL-SongMyung.txt", "korean_base.tsv", "korean_extra.tsv", "korean_fix.tsv", "korean_terms.tsv", "README.txt" };
        internal static string Made = "-";
        // 인자가 없으면 창을 연다. -install 폴더, -remove 폴더는 창 없이 일한다(성공 0, 실패 1)
        public static int Run(string home, string ver, string[] a)
        {
            a = (a ?? new string[0]).Select((x, i) => i == 0 ? "/" + x.TrimStart((char)45, (char)47) : x).ToArray(); Action<string, double> say = (s, x) => { };
            if (a.Length > 0)
                try { var g = new Game(a.Length > 1 ? a[1] : Game.Find() ?? ""); if (a[0] == "/remove") g.Remove(say); else if (a[0] == "/install") g.Install(home, ver, say); else throw new Oops("모르는 명령: " + a[0]); Console.WriteLine("OK " + (g.Installed ?? "-") + " [" + Made + "]"); return 0; }
                catch (Exception e) { Console.WriteLine(e is Oops ? e.Message : e.ToString()); return 1; }
            try { Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); } catch (InvalidOperationException) { } // ISE처럼 이미 창이 있는 곳
            using (var w = new Window(home, ver)) w.ShowDialog(); return 0;
        }
        internal static void Admin(string home, Form w)
        {
            try { Process.Start(new ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -File \"" + Path.Combine(home, "install.ps1") + "\"") { Verb = "runas", UseShellExecute = true }); w.Close(); }
            catch (System.ComponentModel.Win32Exception) { MessageBox.Show(w, "이 폴더에 쓰려면 관리자 권한이 필요합니다.", w.Text); }
        }
    }
}
