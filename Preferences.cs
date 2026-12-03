using System;
using Microsoft.Win32;

static class Preferences {
    const string Key=@"HKEY_CURRENT_USER\Software\FedCut";
    public static object Read(string name,object fallback){
        try{return Registry.GetValue(Key,name,fallback)??fallback;}
        catch(System.Security.SecurityException){return fallback;}
        catch(UnauthorizedAccessException){return fallback;}
        catch(System.IO.IOException){return fallback;}
    }
    public static int Number(string name,int fallback,int max){
        object stored=Read(name,fallback);
        return stored is int && (int)stored>=0 && (int)stored<=max?(int)stored:fallback;
    }
    public static void Set(string name,object value){
        try{Registry.SetValue(Key,name,value);}
        catch(System.Security.SecurityException){}catch(UnauthorizedAccessException){}catch(System.IO.IOException){}
    }
}
