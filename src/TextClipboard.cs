using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
namespace CellDesk;
// Standard Unicode clipboard API. No clipboard monitoring or background reads.
public static class TextClipboard {
 const uint UnicodeText=13,Moveable=2;
 [DllImport("user32.dll",SetLastError=true)]static extern bool OpenClipboard(IntPtr owner);
 [DllImport("user32.dll")]static extern bool CloseClipboard();
 [DllImport("user32.dll",SetLastError=true)]static extern bool EmptyClipboard();
 [DllImport("user32.dll",SetLastError=true)]static extern IntPtr SetClipboardData(uint format,IntPtr data);
 [DllImport("user32.dll")]static extern IntPtr GetClipboardData(uint format);
 [DllImport("kernel32.dll",SetLastError=true)]static extern IntPtr GlobalAlloc(uint flags,nuint bytes);
 [DllImport("kernel32.dll")]static extern IntPtr GlobalLock(IntPtr memory);
 [DllImport("kernel32.dll")]static extern bool GlobalUnlock(IntPtr memory);
 [DllImport("kernel32.dll")]static extern IntPtr GlobalFree(IntPtr memory);
 [DllImport("kernel32.dll")]static extern nuint GlobalSize(IntPtr memory);
 static void Open(IntPtr owner){for(int i=0;i<8;i++){if(OpenClipboard(owner))return;System.Threading.Thread.Sleep(25);}throw new InvalidOperationException("剪贴板正被其他程序占用，请稍后再试。");}
 public static void Write(IntPtr owner,string text){byte[] bytes=Encoding.Unicode.GetBytes(text+'\0');IntPtr memory=GlobalAlloc(Moveable,(nuint)bytes.Length);if(memory==IntPtr.Zero)throw new Win32Exception();bool transferred=false;try{IntPtr target=GlobalLock(memory);if(target==IntPtr.Zero)throw new Win32Exception();try{Marshal.Copy(bytes,0,target,bytes.Length);}finally{GlobalUnlock(memory);}Open(owner);try{if(!EmptyClipboard()||SetClipboardData(UnicodeText,memory)==IntPtr.Zero)throw new Win32Exception();transferred=true;}finally{CloseClipboard();}}finally{if(!transferred)GlobalFree(memory);}}
 public static string Read(IntPtr owner){Open(owner);try{IntPtr memory=GetClipboardData(UnicodeText);if(memory==IntPtr.Zero)return "";nuint size=GlobalSize(memory);if(size>20*1024*1024)throw new InvalidOperationException("剪贴板文本超过10MB字符限制。");IntPtr source=GlobalLock(memory);if(source==IntPtr.Zero)throw new Win32Exception();try{string text=Marshal.PtrToStringUni(source,(int)size/2)??"";int end=text.IndexOf('\0');return end>=0?text[..end]:text;}finally{GlobalUnlock(memory);}}finally{CloseClipboard();}}
}
