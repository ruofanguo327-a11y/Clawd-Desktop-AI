using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using System.Net.Http;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using D=System.Collections.Generic.Dictionary<string,object>;
class Care:Form {
 const string api="http://127.0.0.1:11434/api", model="qwen35-fast:latest", backup="petcare-qwen35-fast:latest";
 const string digest="e392ac52174ad156b8313e391158ca5902e435c5cc523381c205cacb48d9393b";
 static string root=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
 static string fp=root+@"\WinHelper\ModelProviders\connection.bin", dir=root+@"\Programs\PetModelCare\";
 static JavaScriptSerializer json=new JavaScriptSerializer(){MaxJsonLength=16000000};
 static HttpClient client=new HttpClient(new HttpClientHandler{UseProxy=false,AllowAutoRedirect=false});
 static string Request(string path,object data=null,int sec=6){
   using(var cancel=new System.Threading.CancellationTokenSource(sec*1000))
   using(var r=(data==null?client.GetAsync(api+path,cancel.Token):client.PostAsync(api+path,new StringContent(json.Serialize(data),Encoding.UTF8,"application/json"),cancel.Token)).GetAwaiter().GetResult()){
     r.EnsureSuccessStatusCode();return r.Content.ReadAsStringAsync().Result;
   }
 }
 static D Tags(){var d=new D();foreach(D m in (System.Collections.IEnumerable)json.Deserialize<D>(Request("/tags"))["models"])d[(string)m["name"]]=m["digest"];return d;}
 static bool Clawd(){
   using(var b=new BinaryReader(File.Open(root+@"\Programs\Clawd on Desk\resources\app.asar",FileMode.Open,FileAccess.Read,FileShare.ReadWrite))){
     b.BaseStream.Position=4;long start=8L+b.ReadUInt32();b.ReadInt32();
     D h=json.Deserialize<D>(Encoding.UTF8.GetString(b.ReadBytes(b.ReadInt32())));
     foreach(string key in new[]{"files","src","files","qwen.js"})h=(D)h[key];
     b.BaseStream.Position=start+Convert.ToInt64(h["offset"]);
     string s=Encoding.UTF8.GetString(b.ReadBytes(Convert.ToInt32(h["size"])));
     return s.Contains(api+"/chat")&&s.Contains(model);
   }
 }
 static bool FloatOK(string path){
   try{var d=json.Deserialize<D>(Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(path),null,DataProtectionScope.CurrentUser)));
     return (string)d["Protocol"]=="Ollama"&&(string)d["Model"]==model&&(string)d["Url"]==api;
   }catch{return false;}
 }
 static void RestoreFP(){
   Directory.CreateDirectory(Path.GetDirectoryName(fp));
   string tmp=fp+Guid.NewGuid().ToString("N");
   var data=new {ProviderId=Guid.NewGuid().ToString("N"),Protocol="Ollama",Url=api,Key="",Model=model,Models=new[]{model},Label="Qwen3.5 Fast",TestCode=false,Saved=new object[0]};
   File.WriteAllBytes(tmp,ProtectedData.Protect(Encoding.UTF8.GetBytes(json.Serialize(data)),null,DataProtectionScope.CurrentUser));
   if(!FloatOK(tmp))throw new Exception("浮点配置校验失败");
   if(File.Exists(fp))File.Replace(tmp,fp,fp+"."+DateTime.Now.ToString("yyyyMMddHHmmssfff")+".bak");else File.Move(tmp,fp);
 }
 static D Online(bool fix){
   try{return Tags();}catch(HttpRequestException){if(!fix)throw;}
   var info=new ProcessStartInfo(root+@"\Programs\Ollama\ollama.exe","serve"){UseShellExecute=false,CreateNoWindow=true};
   info.EnvironmentVariables["OLLAMA_HOST"]="127.0.0.1:11434";
   using(var proc=Process.Start(info)){
     for(int i=0;i<24;i++){System.Threading.Thread.Sleep(500);try{return Tags();}catch{if(proc.HasExited)break;}}
   }
   throw new Exception("未能启动 Ollama，请检查安装和端口 11434");
 }
 static void Infer(){
   string result=Request("/chat",new {model=model,messages=new[]{new {role="user",content="Reply only with OK."}},stream=true,think=false,options=new {num_ctx=32768,num_predict=24}},95);
   bool done=false;string answer="";
   foreach(var line in result.Split('\n').Where(x=>x.Trim()!="")){
     var d=json.Deserialize<D>(line);
     if(d.ContainsKey("error"))throw new Exception("模型加载失败，请检查内存和模型文件");
     if(d.ContainsKey("message"))answer+=((D)d["message"])["content"];
     done=(bool)d["done"];
   }
   if(!done||String.IsNullOrWhiteSpace(answer))throw new Exception("未收到完整回复");
 }
 [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,uint mods,uint key);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindow(string c,string t);
 [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h,int m,IntPtr a,IntPtr b);
 Label[] rows=new Label[5]; Label footer;Button test,fix;bool busy,exit;
 const string title="桌宠模型助手 · Qwen 3.5 Fast";
 Label LabelAt(string text,int x,int y,int width,int height,float size,bool bold){
   var l=new Label{Text=text,Left=x,Top=y,Width=width,Height=height,TextAlign=ContentAlignment.MiddleLeft,Font=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular)};
   Controls.Add(l);return l;
 }
 Button ActionButton(string s,int x,Color bg){
   var b=new Button{Text=s,Left=x,Top=369,Width=260,Height=44,FlatStyle=FlatStyle.Flat,BackColor=bg,ForeColor=Color.White,Cursor=Cursors.Hand};b.FlatAppearance.BorderSize=0;Controls.Add(b);return b;
 }
 Care(){
   Text=title;Font=new Font("Microsoft YaHei UI",10);AutoScaleMode=AutoScaleMode.None;
   ClientSize=new Size(600,439);BackColor=Color.White;ForeColor=Color.FromArgb(27,45,66);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
   LabelAt("桌宠模型助手",28,14,310,44,17,true);
   LabelAt("Ctrl + Alt + X",443,17,140,36,10,true).ForeColor=Color.Teal;
   LabelAt("Qwen 3.5 Fast   /   127.0.0.1:11434   /   本地检测",30,58,530,30,10,false);
   var names=new[]{"Clawd on Desk","浮点","Ollama","Fast 模型","对话测试"};
   for(int i=0;i<5;i++){LabelAt(names[i],30,98+43*i,156,41,10,true);rows[i]=LabelAt("等待检测",190,98+43*i,390,41,10,false);}
   footer=LabelAt("",30,311,545,53,9,false);
   test=ActionButton("重新检测",30,ForeColor);fix=ActionButton("一键恢复并复检",310,Color.Teal);
   test.Click+=(s,e)=>Run(false);fix.Click+=(s,e)=>Run(true);
   FormClosing+=(s,e)=>{if(!exit&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();}};
 }
 void Row(int i,string s,bool good){rows[i].Text=s;rows[i].ForeColor=good?Color.Teal:Color.SaddleBrown;}
 static string Status(string n){return Process.GetProcessesByName(n).Length>0?"运行中":"未启动";}
 async void Run(bool repair){
   if(busy)return;busy=true;test.Enabled=fix.Enabled=false;
   bool changed=false;int step=0;
   try{
     foreach(var l in rows)l.Text="等待检测";
     footer.Text="只发送固定短句，不读取聊天内容。";
     bool c=false;try{c=Clawd();}catch{}
     Row(0,(c?"Fast 接口匹配":"无法确认内置接口")+"  ·  "+Status("Clawd on Desk"),c);
     bool f=FloatOK(fp);
     if(repair&&!f&&(!File.Exists(fp)||MessageBox.Show(this,"浮点配置与 Fast 不同。是否备份原配置并重建为本地 Fast？其他供应商仅保留在备份中。","恢复浮点",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes)){
       step=1;RestoreFP();changed=true;f=FloatOK(fp);
     }
     Row(1,(f?"Fast 配置匹配":"配置缺失或不匹配")+"  ·  "+Status("浮点"),f);
     step=2;rows[2].Text=repair?"正在检测或启动服务":"正在连接";
     D tags=await Task.Run(()=>Online(repair));Row(2,"本地服务在线",true);
     step=3;
     if(!tags.ContainsKey(model)&&repair&&tags.ContainsKey(backup)&&(string)tags[backup]==digest){
       tags=await Task.Run(()=>{if(!Tags().ContainsKey(model))Request("/copy",new {source=backup,destination=model});return Tags();});
     }
     if(!tags.ContainsKey(model))throw new Exception("Fast 标签缺失，请点击恢复。若仍失败，请检查恢复副本。");
     Row(3,model,true);
     step=4;rows[4].Text="正在测试流式回复…";
     footer.Text="首次加载可能需要两分钟，关闭面板可在后台继续。";
     await Task.Run(()=>Infer());Row(4,"已收到完整流式回复",true);
     footer.Text=changed?"浮点配置已恢复，请重启浮点。":c&&f?"两项配置匹配，共用接口测试通过。关闭窗口后可用快捷键再次打开。":"本地接口正常。请检查上方未匹配项，助手不会改写 Clawd 安装包。";
   }catch(Exception e){
     Row(step,step==2?"服务不可用，请点击恢复":step==4?"推理未通过": "需要处理",false);
     footer.Text=(changed?"请重启浮点。 ":"")+(e is TaskCanceledException?"请求超时，请检查模型负载。":e.Message);
   }finally{busy=false;test.Enabled=fix.Enabled=true;}
 }
 bool pinned=true;
 void Reveal(){Show();WindowState=FormWindowState.Normal;TopMost=pinned;BringToFront();Activate();Run(false);}
 protected override void WndProc(ref Message m){if(m.Msg==0x312||m.Msg==0x8051){Reveal();return;}base.WndProc(ref m);}
 [STAThread] static int Main(string[] args){
   Directory.CreateDirectory(dir);
   if(args.Contains("--verify")){
     try{
       var t=Online(false);if(!Clawd()||!FloatOK(fp)||(string)t[model]!=digest)throw new Exception("Mismatch");
       Infer();
       if(!t.ContainsKey(backup))Request("/copy",new {source=model,destination=backup});
       if((string)Tags()[backup]!=digest)throw new Exception("backup mismatch");
       File.WriteAllText(dir+"check.txt","Clawd + FloatingPoint + Ollama + stream + recovery tag OK");return 0;
     }catch(Exception e){File.WriteAllText(dir+"check.txt",e.Message);return 1;}
   }
   Application.EnableVisualStyles();
   var other=FindWindow(null,title);if(other!=IntPtr.Zero){PostMessage(other,0x8051,IntPtr.Zero,IntPtr.Zero);return 0;}
   var w=new Care();
   if(!RegisterHotKey(w.Handle,1,0x4003,88)){MessageBox.Show("Ctrl + Alt + X 已被其他程序占用。");return 2;}
   var menu=new ContextMenuStrip();menu.Items.Add("打开桌宠模型助手",null,(s,e)=>w.Reveal());
   var toggle=new ToolStripMenuItem("模型助手持续置顶"){Checked=true,CheckOnClick=true};
   toggle.CheckedChanged+=(s,e)=>{w.pinned=toggle.Checked;w.TopMost=w.pinned;};
   menu.Items.Add(toggle);
   var timer=new Timer{Interval=300};
   timer.Tick+=(s,e)=>{if(w.pinned&&w.Visible&&w.WindowState!=FormWindowState.Minimized&&!w.TopMost)w.TopMost=true;};
   timer.Start();
   menu.Items.Add("退出助手",null,(s,e)=>{w.exit=true;Application.Exit();});
   using(var tray=new NotifyIcon{Icon=SystemIcons.Information,Visible=true,Text="桌宠模型助手 · Ctrl + Alt + X",ContextMenuStrip=menu}){
     tray.DoubleClick+=(s,e)=>w.Reveal();
     if(!args.Contains("--tray"))w.Reveal();
     Application.Run();
   }return 0;
 }
}
