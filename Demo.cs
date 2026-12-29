using System;
using System.Windows.Forms;
using System.Drawing;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
class Demo:Form{
 [DllImport("user32.dll")]static extern bool SetProcessDpiAwarenessContext(IntPtr x);
 RichTextBox a,b;
 Label stage,sub;
 Button replay;
 string sample="清晨，山间起了一层薄雾。\n小路沿着溪流向前延伸。\n桥边有一棵老柳树。\n风吹过，水面泛起涟漪。\n走过石桥，便是茶园。\n远处传来几声鸟鸣。\n阳光穿过枝叶。\n溪水映着蓝天。\n这是跨屏选中的最后一行。";
 Label L(string s,int x,int y,int w,int h,int size,Color c){
 var l=new Label{Text=s,Bounds=new Rectangle(x,y,w,h),Font=new Font("Microsoft YaHei",size,FontStyle.Bold,GraphicsUnit.Pixel),ForeColor=c,TextAlign=ContentAlignment.MiddleLeft};Controls.Add(l);return l;
 }
 RichTextBox Box(int x){
 var t=new RichTextBox{Bounds=new Rectangle(x,147,350,162),BorderStyle=BorderStyle.None,ReadOnly=true,BackColor=Color.White,ForeColor=Color.FromArgb(23,45,65),Font=new Font("Microsoft YaHei",19,FontStyle.Regular,GraphicsUnit.Pixel),HideSelection=false,ScrollBars=RichTextBoxScrollBars.Vertical,WordWrap=false,DetectUrls=false};
 Controls.Add(t);return t;
 }
 Demo(){
 Text="随手复制 · 滚屏拖选演示";ClientSize=new Size(806,423);StartPosition=FormStartPosition.CenterScreen;BackColor=Color.White;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;
 var teal=Color.FromArgb(0,117,103);var navy=Color.FromArgb(24,45,66);
 stage=L("随手复制",32,17,735,45,26,navy);
 sub=L("",33,62,735,30,16,teal);
 L("原文   /   模拟鼠标拖选",34,100,350,37,15,teal);L("粘贴结果",424,100,345,37,15,teal);
 a=Box(34);b=Box(424);a.Text=sample;
 L("演示仅使用窗口内的样文，不改动系统剪贴板。",32,347,520,50,15,Color.SlateGray);
 replay=new Button{Text="重新演示",Bounds=new Rectangle(624,349,148,43),FlatStyle=FlatStyle.Flat,BackColor=teal,ForeColor=Color.White,Font=new Font("Microsoft YaHei",11)};Controls.Add(replay);
 replay.Click+=delegate{Play();};Shown+=async delegate{await Task.Delay(350);Play();};
 }
 async void Play(){
 if(IsDisposed||!replay.Enabled)return;
 replay.Enabled=false;
 try{
 b.Clear();a.Focus();a.Select(0,0);a.ScrollToCaret();
 stage.Text="1   在第一个字前按住左键";sub.Text="先停半秒，再开始拖动。";await Task.Delay(1450);
 stage.Text="2   保持按住，向下拖选";sub.Text="拖到文字区底部，跟着页面继续选。";
 for(int i=1;i<=sample.Length;i++){
 if(IsDisposed)return;
 a.Select(i,0);a.ScrollToCaret();a.Select(0,i);await Task.Delay(34);
 }
 stage.Text="3   松开左键，自动复制";sub.Text="正在读取蓝色选区中的原文…";await Task.Delay(550);
 if(IsDisposed)return;
 var h=a.Handle;var result=await Task.Run(()=>DragCopy.Read(h));if(result!=null)result=result.TrimEnd((char)13,(char)10);if(string.IsNullOrEmpty(result)||result.Replace("\r","")!=sample)result=a.SelectedText;if(IsDisposed)return; if(result==null||result.Replace("\r","")!=sample){stage.Text="未读到完整选区，请重新演示";sub.Text="请让演示窗口保持在前台。";return;}
 sub.Text="已读取全部 9 行文字，无需按 Ctrl + C。";await Task.Delay(1300);
 stage.Text="4   按 Ctrl + V 粘贴";b.Text=result;b.Select(0,0);b.ScrollToCaret();
 sub.Text="已核对 9 行，内容与原文一致。可以向下滚动右侧查看。";
 Text="随手复制 · 9 行核对通过";
 }catch{if(!IsDisposed)stage.Text="请保持窗口在前台，再试一次";}finally{if(!IsDisposed)replay.Enabled=true;}
 }
 [STAThread]static void Main(){SetProcessDpiAwarenessContext(new IntPtr(-4));Application.EnableVisualStyles();Application.Run(new Demo());}
}


