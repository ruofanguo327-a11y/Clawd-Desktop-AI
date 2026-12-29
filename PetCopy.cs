using System;
using System.Windows.Forms;
using System.Drawing;
using System.Windows.Automation;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Diagnostics;
class DragCopy:Form{
 [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]static extern IntPtr WindowFromPoint(Point p);
 [DllImport("user32.dll")]static extern IntPtr GetAncestor(IntPtr h,uint flags);
 [DllImport("user32.dll")]static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint k);
 [DllImport("user32.dll")]static extern bool SetProcessDpiAwarenessContext(IntPtr v);
 static bool Down(int key){return GetAsyncKeyState(key)<0;}
 static IntPtr Root(Point p){return GetAncestor(WindowFromPoint(p),2);}
 NotifyIcon tray=new NotifyIcon();
 Timer timer=new Timer{Interval=25};
 bool pressed,armed,cancel,paused,busy,once;
 Point origin;
 IntPtr owner;
 Stopwatch clock=new Stopwatch();
 const string help="按住左键约半秒，再拖选文字，松开复制。\n按 Esc 取消本次复制。\nCtrl + Alt + C 复制当前选区。\nCtrl + Alt + S 尝试按起点和终点读取下一次拖选。";
 void Tip(string s){tray.ShowBalloonTip(1800,"随手复制 · 纯文本",s,ToolTipIcon.Info);}
 void Arm(){if(paused||busy)return;once=true;Tip("直接拖过文字，松开读取原文。Esc 取消。");}
 static System.Threading.EventWaitHandle pauseSignal; DragCopy(){
  var menu=new ContextMenuStrip();
  var pause=new ToolStripMenuItem("暂停自动复制"){CheckOnClick=true};
  pause.CheckedChanged+=delegate{paused=pause.Checked;if(paused)pauseSignal.Set();else pauseSignal.Reset();cancel=true;once=false;tray.Text=paused?"随手复制 · 已暂停":"随手复制 · 长按拖选";};
  menu.Items.Add(pause);
  menu.Items.Add("下一次按起止位置读取",null,delegate{Arm();});
  menu.Items.Add("使用说明",null,delegate{MessageBox.Show(help,"随手复制");});
  menu.Items.Add("退出",null,delegate{timer.Stop();tray.Dispose();Application.ExitThread();});
  tray.Icon=SystemIcons.Information;tray.Text="随手复制 · 长按拖选";tray.ContextMenuStrip=menu;tray.Visible=true;
  bool c=RegisterHotKey(Handle,1,0x4003,67),s=RegisterHotKey(Handle,2,0x4003,83);
  timer.Tick+=delegate{bool state=pauseSignal.WaitOne(0);if(state!=paused){pause.Checked=state;Tip(state?"已暂停长按复制。":"已恢复长按复制。");}Poll();};timer.Start();
  Tip("长按左键半秒再拖选，松开复制。右键托盘图标可暂停。"+(!c?" 快捷键 C 被占用。":"")+(!s?" 快捷键 S 被占用。":""));
 }
 protected override void WndProc(ref Message m){
  if(m.Msg==0x312){if(m.WParam.ToInt32()==2)Arm();else Copy(GetForegroundWindow(),Cursor.Position,Cursor.Position,false,true);return;}base.WndProc(ref m);
 }
 static int Dist(Point a,Point b){return Math.Max(Math.Abs(a.X-b.X),Math.Abs(a.Y-b.Y));}
 void Poll(){
  bool left=Down(1);
  if(Down(27)||Down(2)||paused){cancel=true;once=false;pressed=left;return;}
  if(!left&&!pressed)return;
  Point p=Cursor.Position;
  if(left&&!pressed){
   origin=p;owner=Root(p);clock.Restart();cancel=busy||owner==IntPtr.Zero;armed=once;
  }
  if(left&&!armed){
   if(clock.ElapsedMilliseconds>=400)armed=true;
   else if(Dist(origin,p)>7)cancel=true;
  }
  if(!left&&pressed){
   bool byPoint=once;once=false;
   if(!cancel&&armed&&Dist(origin,p)>=8&&owner==GetForegroundWindow())Copy(owner,origin,p,byPoint,false);
  }
  pressed=left;
 }
 static AutomationElement At(Point p){return AutomationElement.FromPoint(new System.Windows.Point(p.X,p.Y));}
 public static string Read(Point from,Point to,bool points,bool manual){
  var focused=AutomationElement.FocusedElement;
  if(focused!=null&&focused.Current.IsPassword)return null;
  var hit=manual?focused:At(to);
  if(hit!=null&&hit.Current.IsPassword)return null;
  for(int pass=0;pass<2;pass++){
   var a=pass==0?hit:focused;
   if(manual&&pass==1)break;
   for(int i=0;a!=null&&i<10;i++,a=TreeWalker.ControlViewWalker.GetParent(a)){
    if(a.Current.IsPassword)return null;
    if(a.Current.ControlType==ControlType.Window||a.Current.ControlType==ControlType.Pane&&a.Current.ProcessId==0)break;
    object obj;
    if(!a.TryGetCurrentPattern(TextPattern.Pattern,out obj))continue;
    var pattern=(TextPattern)obj;
    if(points){
     var r=pattern.RangeFromPoint(new System.Windows.Point(from.X,from.Y));
     var q=pattern.RangeFromPoint(new System.Windows.Point(to.X,to.Y));
     var start=System.Windows.Automation.Text.TextPatternRangeEndpoint.Start;
     var end=System.Windows.Automation.Text.TextPatternRangeEndpoint.End;
     if(r.CompareEndpoints(start,q,start)>0){var temp=q;q=r;r=temp;}
     r.MoveEndpointByRange(end,q,start);
     string text=r.GetText(-1);if(text.Length>0)return text;
    }else{
     foreach(var range in pattern.GetSelection()){
      string text=range.GetText(-1);
      if(!String.IsNullOrEmpty(text))return text;
     }
    }
   }
  }
  return null;
 }
 async void Copy(IntPtr win,Point from,Point to,bool points,bool manual){
  if(busy)return;busy=true;
  try{
   await Task.Delay(95);
   if(win!=GetForegroundWindow()||Down(1)||Down(27))return;
   var task=Task.Run(()=>Read(from,to,points,manual));
   string text=null;
   if(await Task.WhenAny(task,Task.Delay(1500))==task)text=await task;
   if(win!=GetForegroundWindow()||Down(1)||Down(27)||(!manual&&paused))return;
   if(String.IsNullOrEmpty(text)){Tip("未读到选区，剪贴板未更改。"+(points?"":"可按 Ctrl + Alt + S 后再拖选。"));return;}
   Clipboard.SetDataObject(text,true,8,50);
   Tip("已复制 "+text.Length+" 个字符，按 Ctrl + V 粘贴。");
  }catch{Tip("未能复制，请确认应用允许读取选区。");}finally{busy=false;}
 }
 [STAThread]static void Main(string[] args){
  SetProcessDpiAwarenessContext(new IntPtr(-4));bool first;
  using(var mutex=new System.Threading.Mutex(true,"Local\\QuickTextCopy_5491",out first)){
   pauseSignal=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.ManualReset,"Local\\QuickTextCopyPause5491");if(args.Length>0&&args[0]=="--pause"){if(!first)pauseSignal.Set();return;}if(args.Length>0&&args[0]=="--enable"){pauseSignal.Reset();if(!first)return;}if(!first){MessageBox.Show("随手复制已在运行。\n"+help);return;}
   Application.EnableVisualStyles();
   using(var app=new DragCopy())Application.Run();
  }
 }
}

