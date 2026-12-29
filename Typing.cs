using System;
using System.IO;
using System.Text;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;

class Typing: Form {
 [DllImport("user32.dll")] static extern bool SetWindowDisplayAffinity(IntPtr h,uint value);
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);SetWindowDisplayAffinity(Handle,17);}
 const int SlashKey = 0xBF; // VK_OEM_2, main keyboard
 [DllImport("user32")] static extern bool SetProcessDpiAwarenessContext(IntPtr c);
 [DllImport("user32")] static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint key);
 [DllImport("user32")] static extern bool UnregisterHotKey(IntPtr h,int id);
 [DllImport("user32")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32")] static extern bool IsIconic(IntPtr h);
 [DllImport("user32")] static extern short GetAsyncKeyState(int k);
 [DllImport("user32")] static extern bool GetGUIThreadInfo(int thread,ref Gui g);
 [StructLayout(LayoutKind.Sequential)] struct Gui {public int size,flags;public IntPtr active,focus,capture,menu,move,caret;public LocatePet.Rect rect;}
 [StructLayout(LayoutKind.Explicit,Size=40)] struct Key {
 [FieldOffset(0)]public uint type; [FieldOffset(8)]public ushort vk;[FieldOffset(10)]public ushort scan;[FieldOffset(12)]public uint flags;
 }
 [DllImport("user32",SetLastError=true)]static extern uint SendInput(uint count,Key[] data,int size);
 static IntPtr FocusOf(IntPtr w){int pid;int t=LocatePet.GetWindowThreadProcessId(w,out pid);Gui g=new Gui();g.size=Marshal.SizeOf(g);return GetGUIThreadInfo(t,ref g)?g.focus:IntPtr.Zero;}
 static bool WriteElement(string s){
 var list=new List<Key>();
 foreach(char c in s){
 var k=new Key{type=1,scan=c,flags=4};
 if(c=='\n'){k.scan=0;k.vk=13;k.flags=0;}
 list.Add(k);k.flags|=2;list.Add(k);
 }
 var a=list.ToArray();return SendInput((uint)a.Length,a,40)==a.Length;
 }
 class Badge:Form{
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);SetWindowDisplayAffinity(Handle,17);}
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override CreateParams CreateParams{get{var c=base.CreateParams;c.ExStyle|=0x08000080;return c;}}
 public Badge(){Text="Clawd 离线打字";FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;StartPosition=FormStartPosition.Manual;Cursor=Cursors.Hand;BackColor=Color.FromArgb(45,42,45);ForeColor=Color.White;Font=new Font("Microsoft YaHei UI",9,FontStyle.Bold);}
 protected override void OnPaint(PaintEventArgs e){TextRenderer.DrawText(e.Graphics,Caption,Font,ClientRectangle,ForeColor,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);}
 public string Caption="打字";
 }
 Badge badge=new Badge();NotifyIcon tray=new NotifyIcon();
 TextBox editor=new TextBox();Label status=new Label();NumericUpDown rate=new NumericUpDown();CheckBox code=new CheckBox();Button start;
 Timer follow=new Timer(),pulse=new Timer();
 IntPtr pet,target,focus;int index,mode;string[] units;long due;Stopwatch sw=Stopwatch.StartNew();
 bool quitting,test;int missed;
 static string Normalize(string text,bool isCode){
 string s=text.Replace("\r\n","\n").Replace('\r','\n').Replace("\t","    ");
 if(isCode){
 string[] lines=s.Split('\n');int a=0,b=lines.Length-1;
 while(a<b&&lines[a].Trim()=="")a++;while(b>a&&lines[b].Trim()=="")b--;
 if(a<b&&lines[a].TrimStart().StartsWith(new string((char)96,3))&&lines[b].Trim()==new string((char)96,3))s=string.Join("\n",lines.Skip(a+1).Take(b-a-1));
 }
 return s.TrimEnd('\n');
 }
 static string[] SplitUnits(string s){var e=StringInfo.GetTextElementEnumerator(s);var l=new List<string>();while(e.MoveNext())l.Add(e.GetTextElement());return l.ToArray();}
 Button Btn(string label,int x,int y,int width,Action action,bool primary=false){
 var b=new Button{Text=label,Left=x,Top=y,Width=width,Height=38,FlatStyle=FlatStyle.Flat,BackColor=primary?Color.FromArgb(161,65,38):Color.White,ForeColor=primary?Color.White:ForeColor,Cursor=Cursors.Hand};
 b.FlatAppearance.BorderSize=primary?0:1;b.FlatAppearance.BorderColor=Color.Gainsboro;b.Click+=delegate{action();};Controls.Add(b);return b;
 }
 Label Txt(string s,int x,int y,int width,int height){
 var l=new Label{Left=x,Top=y,Text=s,Width=width,Height=height,TextAlign=ContentAlignment.MiddleLeft};Controls.Add(l);return l;}
 Typing(bool probe){
 test=probe;Font=new Font("Microsoft YaHei UI",10);Text="Clawd  ·  离线打字";BackColor=Color.FromArgb(250,248,244);ForeColor=Color.FromArgb(45,42,45);
 AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.Manual;ClientSize=new Size(600,490);
 Txt("离线打字",22,12,200,44).Font=new Font(Font.FontFamily,16,FontStyle.Bold);
 Btn("从剪贴板读取",340,16,138,delegate{try{if(Clipboard.ContainsText())editor.Text=Clipboard.GetText();else status.Text="剪贴板没有文本";}catch{status.Text="剪贴板正忙，请重试";}});
 Btn("清空",489,16,88,delegate{editor.Clear();});
 editor.SetBounds(22,68,555,222);editor.Multiline=true;editor.AcceptsReturn=true;editor.AcceptsTab=true;editor.ScrollBars=ScrollBars.Both;editor.WordWrap=false;editor.Font=new Font("Consolas",11);editor.MaxLength=100000;Controls.Add(editor);
 Txt("速度",22,302,55,38);rate.SetBounds(80,308,80,35);rate.Minimum=1;rate.Maximum=60;rate.Value=15;Controls.Add(rate);
 Txt("字 / 秒",168,302,85,38);code.Text="代码模式（去掉代码围栏）";code.SetBounds(285,304,290,36);code.Checked=true;Controls.Add(code);
 Txt("准备后，点进目标编辑框，按 / 开始、暂停或继续，Esc 停止。",22,344,560,28);
 Txt("多行会发送回车，请勿用于聊天发送框或命令行。切换焦点自动停止。",22,372,565,28).ForeColor=Color.Sienna;
 status=Txt("内容只在本机内存中处理",22,418,353,50);
 start=Btn("准备输入  →",387,424,190,delegate{Arm();},true);
 float scale=1;using(Graphics g=CreateGraphics()){scale=g.DpiX/96f;}
 scale=Math.Min(scale,Math.Min((Screen.PrimaryScreen.WorkingArea.Height-70)/490f,(Screen.PrimaryScreen.WorkingArea.Width-40)/600f));Scale(new SizeF(scale,scale));badge.Size=new Size((int)(58*scale),(int)(28*scale));
 badge.Click+=delegate{OpenPanel();};var menu=new ContextMenuStrip();menu.Items.Add("打开离线打字",null,delegate{OpenPanel();});menu.Items.Add("退出打字助手",null,delegate{quitting=true;End("已停止");Application.Exit();});badge.ContextMenuStrip=menu;tray.ContextMenuStrip=menu;tray.Icon=SystemIcons.Application;tray.Text="Clawd 离线打字";tray.DoubleClick+=delegate{OpenPanel();};
 FormClosing+=delegate(object o,FormClosingEventArgs e){if(!quitting&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;End("已停止");Hide();}};
 follow.Interval=220;follow.Tick+=delegate{Follow();};pulse.Interval=10;pulse.Tick+=delegate{Step();};
 if(!probe){tray.Visible=true;bool hot=RegisterHotKey(Handle,1,0x4003,84);if(hot)tray.Text+="  Ctrl+Alt+T";else status.Text="快捷键被占用，请用桌宠右键菜单";Follow();follow.Start();}
 }
 void Follow(){
 if(pet==IntPtr.Zero||!LocatePet.IsWindowVisible(pet)||IsIconic(pet)){pet=LocatePet.Find();}
 LocatePet.Rect r;
 if(pet==IntPtr.Zero||!LocatePet.GetWindowRect(pet,out r)||r.x < -20000){badge.Hide();if(mode!=0)End("桌宠已隐藏");if(++missed>20)follow.Interval=2000;return;}
 missed=0;follow.Interval=220;Rectangle a=Screen.FromHandle(pet).WorkingArea;
 int x=r.right-badge.Width,y=r.bottom-badge.Height;
 Point pt=new Point(Math.Max(a.Left,Math.Min(x,a.Right-badge.Width)),Math.Max(a.Top,Math.Min(y,a.Bottom-badge.Height)));
 if(mode==0){badge.Hide();return;}if(badge.Location!=pt)badge.Location=pt;if(!badge.Visible)badge.Show();
 }
 void OpenPanel(){if(mode!=0)End("已停止");if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;
 var anchor=LocatePet.Find();
 var area=(anchor!=IntPtr.Zero&&!IsIconic(anchor)?Screen.FromHandle(anchor):Screen.PrimaryScreen).WorkingArea;
 Location=new Point(area.Left+Math.Max(0,(area.Width-Width)/2),area.Top+Math.Max(0,(area.Height-Height)/2));
 Show();BringToFront();Activate();editor.Focus();
 }
 void Mark(string s){badge.Caption=s;badge.BackColor=mode==0?Color.FromArgb(45,42,45):Color.Sienna;badge.Invalidate();}
 void Arm(){
 string s=Normalize(editor.Text,code.Checked);if(string.IsNullOrWhiteSpace(s)){status.Text="请先输入或粘贴文本";return;}
 if(s.Any(c=>char.IsControl(c)&&c!='\n')){status.Text="请移除不可见控制字符";return;}
 if(!RegisterHotKey(Handle,2,0x4000,SlashKey)||!RegisterHotKey(Handle,3,0x4000,27)){End("/ 或 Esc 被占用，请关闭冲突程序");return;}
 units=SplitUnits(s);index=0;mode=1;due=sw.ElapsedMilliseconds+60000;Mark("按 /");Hide();pulse.Start();
 }
 void End(string s){pulse.Stop();UnregisterHotKey(Handle,2);UnregisterHotKey(Handle,3);mode=0;units=null;status.Text=s;Mark("打字");}
 void Switch(){
 if(mode==0)return;
 if(mode==2){mode=3;Mark("暂停");return;}
 if(mode==1){target=GetForegroundWindow();focus=FocusOf(target);int p;LocatePet.GetWindowThreadProcessId(target,out p);
 if(!test){try{using(var proc=Process.GetProcessById(p)){if(new[]{"windowsterminal","powershell","pwsh","cmd","conhost","openconsole","mintty"}.Contains(proc.ProcessName.ToLowerInvariant())){End("请在文本编辑器中输入");return;}}}catch{End("无法识别目标");return;}}if(focus==IntPtr.Zero||(!test&&(p==Process.GetCurrentProcess().Id||target==pet))){End("未选中编辑框");return;}}
 mode=2;due=sw.ElapsedMilliseconds+180;Mark("输入中");
 }
 void Step(){
 if(mode==0)return;
 if(mode==1){if(sw.ElapsedMilliseconds>due)End("准备超时");return;}
 if(target!=GetForegroundWindow()||focus!=FocusOf(target)){End("焦点变化，已停止");return;}
 if(mode==3||sw.ElapsedMilliseconds<due)return;
 foreach(int k in new int[]{16,17,18,91,92,SlashKey})if(GetAsyncKeyState(k)<0)return;
 if(target!=GetForegroundWindow()||focus!=FocusOf(target)){End("焦点变化，已停止");return;}if(!WriteElement(units[index])){End("输入被目标程序拒绝");return;}
 if(++index==units.Length){End("输入完成");return;}due=sw.ElapsedMilliseconds+(long)(1000/rate.Value);
 }
 protected override void WndProc(ref Message m){if(m.Msg==786){int id=m.WParam.ToInt32();if(id==1)OpenPanel();else if(id==2)Switch();else if(id==3)End("已停止");return;}base.WndProc(ref m);}
 protected override void Dispose(bool disposing){if(disposing&&tray!=null){tray.Visible=false;tray.Dispose();badge.Dispose();follow.Dispose();pulse.Dispose();}base.Dispose(disposing);}
 
 [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int processId);
 static void AllowSetForegroundWindowForPanel(){
  var current=Process.GetCurrentProcess();
  foreach(var peer in Process.GetProcessesByName(current.ProcessName)){
   using(peer){try{if(peer.Id!=current.Id && peer.MainModule.FileName==current.MainModule.FileName)AllowSetForegroundWindow(peer.Id);}catch{}}
  }
 }
 [STAThread]static void Main(string[] args){
 SetProcessDpiAwarenessContext(new IntPtr(-4));Application.EnableVisualStyles();
 bool probe=args.Length>0&&args[0]=="--test";bool first;
 using(var mutex=new System.Threading.Mutex(true,probe?"ClawdTypingTest":"ClawdTypingLocalV1",out first)){
 if(!first){System.Threading.EventWaitHandle ev;if(!probe && System.Threading.EventWaitHandle.TryOpenExisting("ClawdTypingOpenV1",out ev)){AllowSetForegroundWindowForPanel();ev.Set();ev.Dispose();}return;}using(var app=new Typing(probe)){
 if(probe){app.Test();return;}
 using(var ev=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,"ClawdTypingOpenV1")){app.follow.Tick+=delegate{if(ev.WaitOne(0))app.OpenPanel();};if(args.Length>0&&args[0]=="--open")app.OpenPanel();Application.Run();}
 }}}
 void Test(){
 string f=new string((char)96,3);string expected="中文 ABC\n    int a = 8 / 2;";
 if(Normalize(f+"java\r\n中文 ABC\r\n\tint a = 8 / 2;\r\n"+f,true)!=expected)throw new Exception("normalize");
 Console.WriteLine("normalize OK, pet="+LocatePet.Find());
 using(Form sandbox=new Form()){
 var box=new TextBox{Multiline=true,Dock=DockStyle.Fill};sandbox.Controls.Add(box);sandbox.Text="本地输入测试";sandbox.TopMost=true;sandbox.Show();sandbox.Activate();box.Focus();Application.DoEvents();System.Threading.Thread.Sleep(250);Application.DoEvents();Console.WriteLine("foreground="+(GetForegroundWindow()==sandbox.Handle)+" focus="+(FocusOf(sandbox.Handle)==box.Handle));
 long wait=sw.ElapsedMilliseconds+65000;while(sw.ElapsedMilliseconds<wait && GetForegroundWindow()!=sandbox.Handle){Application.DoEvents();System.Threading.Thread.Sleep(30);}box.Focus();Application.DoEvents();if(GetForegroundWindow()!=sandbox.Handle||FocusOf(sandbox.Handle)!=box.Handle){Console.WriteLine("test skipped: no focus");return;}
 editor.Text=expected;rate.Value=60;Arm();if(mode!=1){Console.WriteLine("hotkey conflict");return;}Switch();
 if(target!=sandbox.Handle||focus!=box.Handle){End("cancel");return;}
 long until=sw.ElapsedMilliseconds+3000;while(mode!=0&&sw.ElapsedMilliseconds<until){Application.DoEvents();System.Threading.Thread.Sleep(2);}
 Console.WriteLine("textbox match="+(box.Text.Replace("\r\n","\n")==expected)+" "+status.Text);End("");Arm();Switch();Switch();Console.WriteLine("paused="+(mode==3));focus=IntPtr.Zero;Step();Console.WriteLine("focus stop="+(mode==0));End("");}
 }
}







