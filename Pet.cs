using System;
using System.Text;
using System.Runtime.InteropServices;
public class LocatePet{
public delegate bool Callback(IntPtr h,IntPtr l);
[DllImport("user32")]public static extern bool EnumWindows(Callback cb,IntPtr l);
[DllImport("user32")]public static extern bool IsWindowVisible(IntPtr h);
[DllImport("user32")]public static extern int GetWindowThreadProcessId(IntPtr h,out int pid);
[DllImport("user32",CharSet=CharSet.Unicode)]public static extern int GetWindowText(IntPtr h,StringBuilder b,int n);
[DllImport("user32")]public static extern bool GetWindowRect(IntPtr h,out Rect r);
public struct Rect{public int x,y,right,bottom;}
public static IntPtr Find(){
IntPtr found=IntPtr.Zero;
EnumWindows(delegate(IntPtr h,IntPtr l){
if(!IsWindowVisible(h))return true;
var b=new StringBuilder(64);GetWindowText(h,b,64);
if(b.ToString()!="Clawd")return true;
int pid;GetWindowThreadProcessId(h,out pid);
try{using(var p=System.Diagnostics.Process.GetProcessById(pid)){if(p.ProcessName=="Clawd on Desk"){found=h;return false;}}}catch{}
return true;},IntPtr.Zero);
return found;
}
}
