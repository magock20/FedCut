using System;
using System.Runtime.InteropServices;

// Windows Shell folder picker, using the same Explorer dialog as Open File.
static class FolderPicker {
    [ComImport,Guid("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7")]
    class FileOpenDialog {}

    [ComImport,Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItem {
        void BindToHandler(IntPtr context,ref Guid handler,ref Guid iid,out IntPtr result);
        void GetParent(out IShellItem parent);
        void GetDisplayName(uint kind,[MarshalAs(UnmanagedType.LPWStr)]out string name);
    }

    [ComImport,Guid("42F85136-DB7E-439C-85F1-E4075D135FC8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IFileDialog {
        [PreserveSig]int Show(IntPtr owner);
        void SetFileTypes(uint count,IntPtr specs);
        void SetFileTypeIndex(uint index);
        void GetFileTypeIndex(out uint index);
        void Advise(IntPtr events,out uint cookie);
        void Unadvise(uint cookie);
        void SetOptions(uint flags);
        void GetOptions(out uint flags);
        void SetDefaultFolder(IShellItem item);
        void SetFolder(IShellItem item);
        void GetFolder(out IShellItem item);
        void GetCurrentSelection(out IShellItem item);
        void SetFileName([MarshalAs(UnmanagedType.LPWStr)]string name);
        void GetFileName([MarshalAs(UnmanagedType.LPWStr)]out string name);
        void SetTitle([MarshalAs(UnmanagedType.LPWStr)]string title);
        void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)]string label);
        void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)]string label);
        void GetResult(out IShellItem item);
    }

    [DllImport("shell32.dll",CharSet=CharSet.Unicode,PreserveSig=false)]
    static extern void SHCreateItemFromParsingName(string path,IntPtr context,ref Guid iid,out IShellItem item);

    public static string Choose(IntPtr owner,string folder){
        const uint pickFolders=0x20,forceFileSystem=0x40,pathMustExist=0x800;
        const uint fileSystemPath=0x80058000;
        var dialog=(IFileDialog)new FileOpenDialog();
        IShellItem start=null,result=null;
        try {
            uint flags;dialog.GetOptions(out flags);
            dialog.SetOptions(flags|pickFolders|forceFileSystem|pathMustExist);
            dialog.SetTitle(Ui.T("Choose a save folder"));
            if(System.IO.Directory.Exists(folder)){
                var iid=typeof(IShellItem).GUID;
                SHCreateItemFromParsingName(folder,IntPtr.Zero,ref iid,out start);
                dialog.SetFolder(start);
            }
            int status=dialog.Show(owner);
            if(status==unchecked((int)0x800704C7))return null;
            Marshal.ThrowExceptionForHR(status);
            dialog.GetResult(out result);
            string path;result.GetDisplayName(fileSystemPath,out path);return path;
        } finally {
            if(result!=null)Marshal.ReleaseComObject(result);
            if(start!=null)Marshal.ReleaseComObject(start);
            Marshal.ReleaseComObject(dialog);
        }
    }
}
