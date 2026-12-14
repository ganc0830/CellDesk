using System.IO;
using System.Windows;
namespace CellDesk;
public partial class App:Application {
 System.Threading.Mutex? instance;
 protected override void OnStartup(StartupEventArgs e){base.OnStartup(e);if(e.Args.Length==2&&e.Args[0]=="--self-test"){try{File.WriteAllText(e.Args[1],SelfTests.Run());Shutdown(0);}catch(Exception ex){File.WriteAllText(e.Args[1],ex.ToString());Shutdown(1);}return;}instance=new(true,"Local\\GC.CellDesk.v1",out bool created);if(!created){Ui.Confirm(null,"格算已经打开","请切换到现有窗口。格算有独立存档，不与其他软件混合。",false);Shutdown();return;}try{var w=new MainWindow();MainWindow=w;w.Show();}catch(Exception ex){Ui.Confirm(null,"格算无法打开",ex.Message,false);Shutdown(1);}}
 protected override void OnExit(ExitEventArgs e){instance?.Dispose();base.OnExit(e);}
}
