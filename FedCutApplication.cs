using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.VisualBasic.ApplicationServices;

[assembly: Guid("F1FD31C8-1E7A-4541-8C9B-3127C8056D77")]

sealed class FedCutApplication : WindowsFormsApplicationBase {
    public FedCutApplication(){
        IsSingleInstance=true;
        EnableVisualStyles=true;
    }

    protected override void OnCreateMainForm(){
        Ui.Load();
        MainForm=new Editor();
    }

    [DllImport("user32.dll")]static extern bool ShowWindow(IntPtr window,int command);
    [DllImport("user32.dll")]static extern IntPtr GetLastActivePopup(IntPtr window);
    [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr window);

    protected override void OnStartupNextInstance(StartupNextInstanceEventArgs e){
        base.OnStartupNextInstance(e);
        var window=MainForm.Handle;
        if(MainForm.WindowState==FormWindowState.Minimized)ShowWindow(window,9); // SW_RESTORE
        var popup=GetLastActivePopup(window);
        SetForegroundWindow(IsWindowVisible(popup)?popup:window);
        e.BringToForeground=false;
    }

    [STAThread] static void Main(string[] args){
        Application.SetCompatibleTextRenderingDefault(false);
        new FedCutApplication().Run(args);
    }
}
