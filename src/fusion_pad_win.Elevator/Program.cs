using System.ComponentModel;
using System.Diagnostics;
using System.IO;

string appDirectory = AppContext.BaseDirectory;
ProcessStartInfo processInfo = new ProcessStartInfo
{
    UseShellExecute = true,
    FileName = Path.Combine(appDirectory, "fusion_pad_win.exe"),
    WorkingDirectory = appDirectory,
    Arguments = "FromElevator"
};
try{
    Process.Start(processInfo);
}catch(Win32Exception ex){
    Debug.WriteLine(ex);
}
