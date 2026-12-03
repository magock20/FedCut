using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

sealed class Player : IDisposable {
    const string Lib="libvlc";
    [DllImport("kernel32",CharSet=CharSet.Unicode)] static extern bool SetDllDirectory(string path);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern IntPtr libvlc_new(int argc,IntPtr argv);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern IntPtr libvlc_media_new_path(IntPtr instance,byte[] path);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern void libvlc_media_add_option(IntPtr media,byte[] option);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern IntPtr libvlc_media_player_new_from_media(IntPtr media);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern void libvlc_media_player_set_hwnd(IntPtr player,IntPtr window);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int libvlc_media_player_play(IntPtr player);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern void libvlc_media_player_stop(IntPtr player);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int libvlc_audio_set_volume(IntPtr player,int volume);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern long libvlc_media_player_get_time(IntPtr player);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int libvlc_media_player_get_state(IntPtr player);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern void libvlc_media_player_release(IntPtr player);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern void libvlc_media_release(IntPtr media);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern void libvlc_release(IntPtr instance);
    IntPtr instance,player;
    static byte[] Utf8(string s){return Encoding.UTF8.GetBytes(s+"\0");}
    public void Play(string path,IntPtr window,double start,double end,int volume){
        Stop();
        if(instance==IntPtr.Zero){
            var vlc=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"vlc");
            if(!File.Exists(Path.Combine(vlc,"libvlc.dll")))
                vlc=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"VideoLAN","VLC");
            if(!File.Exists(Path.Combine(vlc,"libvlc.dll")))throw new Exception(Ui.T("Install VLC 3 for Windows x64 to play videos."));
            SetDllDirectory(vlc);instance=libvlc_new(0,IntPtr.Zero);
            if(instance==IntPtr.Zero)throw new Exception(Ui.T("Could not start VLC."));
        }
        var media=libvlc_media_new_path(instance,Utf8(path));
        if(media==IntPtr.Zero)throw new Exception(Ui.T("Could not open the video."));
        try {
            libvlc_media_add_option(media,Utf8(":start-time="+Engine.Number(start)));
            libvlc_media_add_option(media,Utf8(":stop-time="+Engine.Number(end)));
            player=libvlc_media_player_new_from_media(media);
        } finally {libvlc_media_release(media);}
        if(player==IntPtr.Zero)throw new Exception(Ui.T("Could not create the player."));
        libvlc_media_player_set_hwnd(player,window);Volume(volume);
        if(libvlc_media_player_play(player)!=0){Stop();throw new Exception(Ui.T("Could not start playback."));}
    }
    public bool Active {get{return player!=IntPtr.Zero;}}
    public int State {get{return Active?libvlc_media_player_get_state(player):0;}}
    public double Time {get{return Active?libvlc_media_player_get_time(player)/1000.0:-1;}}
    public void Volume(int value){if(Active)libvlc_audio_set_volume(player,value);}
    public void Stop(){if(Active){libvlc_media_player_stop(player);libvlc_media_player_release(player);player=IntPtr.Zero;}}
    public void Dispose(){Stop();if(instance!=IntPtr.Zero){libvlc_release(instance);instance=IntPtr.Zero;}}
}
