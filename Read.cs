using System;using System.Windows.Automation;
class DragCopy{
 public static string Read(IntPtr h){
 var a=AutomationElement.FromHandle(h);
 var pattern=(TextPattern)a.GetCurrentPattern(TextPattern.Pattern);
 foreach(var range in pattern.GetSelection()){var s=range.GetText(-1);if(!String.IsNullOrEmpty(s))return s;}return null;
 }
}
