using System;
using System.IO;
using System.Diagnostics;
using System.Windows.Forms;
using System.Runtime.InteropServices;
class ChatKey : NativeWindow {
 [DllImport("user32.dll",SetLastError=true)] static extern bool RegisterHotKey(IntPtr h,int id,uint mods,uint key);
 [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
 static string app=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Programs\Clawd on Desk\Clawd on Desk.exe");
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindow(string cls,string title);
 [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int index);
 [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
 [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int ht,uint flags);
 [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h,int cmd);
 static IntPtr Chat(bool typing=false){
   IntPtr h=FindWindow(null,typing?"Clawd  ·  离线打字":"AI 对话 · Qwen 3.5 Fast");
   if(h!=IntPtr.Zero){
     int pid; GetWindowThreadProcessId(h,out pid);
     try{using(var p=Process.GetProcessById(pid)){
       if(p.ProcessName==(typing?"ClawdTyping":"Clawd on Desk"))return h;
     }}catch(ArgumentException){}
   }
   return IntPtr.Zero;
 }
 static bool pinned=true, typingPinned=true;
 static void Pin(IntPtr h,bool top){
   SetWindowPos(h,new IntPtr(top?-1:-2),0,0,0,0,0x0013|0x4000);
 }
 [StructLayout(LayoutKind.Sequential)] struct Rect {public int l,t,r,b;}
 [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Rect r);
 [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h,uint cmd);
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,System.Text.StringBuilder s,int n);
 [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int id,out int value,int size);
 static int Owner(IntPtr h){int id;GetWindowThreadProcessId(h,out id);return id;}
 static IntPtr Assistant(){
   var h=FindWindow(null,"桌宠模型助手 · Qwen 3.5 Fast");
   if(h!=IntPtr.Zero)try{using(var p=Process.GetProcessById(Owner(h)))if(p.ProcessName=="PetModelCare")return h;}catch(ArgumentException){}
   return IntPtr.Zero;
 }
 static bool Visible(IntPtr h){
   int v;
   return h!=IntPtr.Zero && IsWindowVisible(h)&&!IsIconic(h)&&(DwmGetWindowAttribute(h,14,out v,4)!=0||v==0);
 }
 static IntPtr last,front;
 static long next;
 static System.Diagnostics.Stopwatch clock=System.Diagnostics.Stopwatch.StartNew();
 static readonly int selfId=Process.GetCurrentProcess().Id;
 static bool enhanced=true;
 static void Maintain(){
   var t=Chat(true);
   if(typingPinned && Visible(t) && (GetWindowLong(t,-20)&8)==0)Pin(t,true);
   var c=Chat();var a=Assistant();
   bool chat=pinned&&Visible(c),panel=Visible(a)&&(GetWindowLong(a,-20)&8)!=0;
   if(chat&&(GetWindowLong(c,-20)&8)==0)Pin(c,true);
   if(!enhanced||(!chat&&!panel))return;
   var fg=GetForegroundWindow();
   if(fg==c||fg==a)last=fg;
   if(fg!=front){front=fg;next=0;}
   if(clock.ElapsedMilliseconds<next)return;
   var primary=panel&&(!chat||last==a)?a:c;
   var other=primary==a?c:a;
   bool also=chat&&panel;
   bool raise=Covered(primary,c,a,t),second=also&&Covered(other,c,a,t);
   if(!raise&&!second)return;
   if(second)Pin(other,true);
   Pin(primary,true);
   next=clock.ElapsedMilliseconds+850;
 }
 static bool Covered(IntPtr h,IntPtr c,IntPtr a,IntPtr t){
   Rect box,r;if(!GetWindowRect(h,out box))return false;
   int limit=90;
   for(IntPtr above=GetWindow(h,3);above!=IntPtr.Zero&&limit-->0;above=GetWindow(above,3)){
     if(above==h)break;
     if(above==c||above==a||above==t||!Visible(above))continue;
     int style=GetWindowLong(above,-20);
     if((style&8)==0||(style&0x20)!=0)continue;
     if(!GetWindowRect(above,out r)||Math.Min(r.r,box.r)-Math.Max(r.l,box.l)<24||Math.Min(r.b,box.b)-Math.Max(r.t,box.t)<24)continue;
     int id=Owner(above);
     if(id==Owner(c)||id==Owner(a)||id==Owner(t)||id==selfId)continue;
     var name=new System.Text.StringBuilder(128);GetClassName(above,name,128);
     string k=name.ToString();
     if(k.StartsWith("Shell_")||k.StartsWith("Windows.UI.")||k=="#32768"||k=="tooltips_class32"||k=="#32770"||k=="NotifyIconOverflowWindow"||k.Contains("DropShadow"))continue;
     if((style&0x80)!=0 && above!=GetForegroundWindow() && r.r-r.l<350)continue;
     return true;
   }
   return false;
 }

 static void OpenChat(){
   var h=Chat();
   if(h!=IntPtr.Zero && IsWindowVisible(h)){
     last=h;if(IsIconic(h))ShowWindowAsync(h,9);
     if(pinned)Pin(h,true);
     SetForegroundWindow(h);return;
   }
   try {Process.Start(new ProcessStartInfo(app,"--open-qwen-chat"){WorkingDirectory=Path.GetDirectoryName(app),UseShellExecute=false});}
   catch(Exception e){MessageBox.Show(e.Message,"Clawd AI");}
 }
 protected override void WndProc(ref Message m){
   if(m.Msg==0x312 && m.WParam.ToInt32()==1){OpenChat();return;}
   base.WndProc(ref m);
 }
 [STAThread] static int Main(string[] args){
   var w=new ChatKey();w.CreateHandle(new CreateParams());
   if(!RegisterHotKey(w.Handle,1,0x400E,0x5A)){
     int err=Marshal.GetLastWin32Error();
     if(args.Length==0)MessageBox.Show("Ctrl + Shift + Win + Z 已被占用。","Clawd AI");
     return err;
   }
   try{
     if(args.Length>0)return 0;
     var menu=new ContextMenuStrip();     var toggle=new ToolStripMenuItem("AI 聊天框持续置顶"){Checked=true,CheckOnClick=true};
     toggle.CheckedChanged+=(s,e)=>{pinned=toggle.Checked;var h=Chat();if(h!=IntPtr.Zero)Pin(h,pinned);};
     menu.Items.Add(toggle);
     var typeToggle=new ToolStripMenuItem("离线打字持续置顶"){Checked=true,CheckOnClick=true};
     typeToggle.CheckedChanged+=(s,e)=>{typingPinned=typeToggle.Checked;var t=Chat(true);if(t!=IntPtr.Zero)Pin(t,typingPinned);};
     menu.Items.Add(typeToggle);
     var strong=new ToolStripMenuItem("聊天和模型助手防遮挡"){Checked=true,CheckOnClick=true};strong.CheckedChanged+=(s,e)=>enhanced=strong.Checked;menu.Items.Add(strong);var timer=new Timer(){Interval=150};timer.Tick+=(s,e)=>Maintain();timer.Start();
     Application.ApplicationExit+=(s,e)=>{timer.Stop();var t=Chat(true);if(t!=IntPtr.Zero && typingPinned)Pin(t,false);var h=Chat();if(h!=IntPtr.Zero && pinned)Pin(h,false);};
     menu.Items.Add("打开 AI 聊天框",null,(s,e)=>OpenChat());
     menu.Items.Add("退出快捷键程序",null,(s,e)=>Application.Exit());
     using(var tray=new NotifyIcon()){
       tray.Icon=System.Drawing.Icon.ExtractAssociatedIcon(app);
       tray.Text="Clawd AI · Ctrl + Shift + Win + Z";tray.ContextMenuStrip=menu;
       tray.DoubleClick+=(s,e)=>OpenChat();tray.Visible=true;Application.Run();tray.Visible=false;
     }
   }finally{UnregisterHotKey(w.Handle,1);w.DestroyHandle();}
   return 0;
 }
}



