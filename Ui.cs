using System;
using System.IO;
using System.Collections.Generic;

static class Ui {
    public static readonly string[] Languages={"EN","RU","简体中文"};
    public static readonly string[] Codes={"en","ru","zh-CN"};
    static readonly string Pref=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FedCut","language.txt");
    public static int Language {get; private set;}
    static readonly Dictionary<string,string[]> translations=new Dictionary<string,string[]> {
        {"Could not read the video track or duration.",new[]{"Не удалось прочитать видеодорожку или длительность файла.","无法读取视频轨道或时长。"}},
        {"Export",new[]{"Экспорт","导出"}},
        {"Open video",new[]{"Открыть видео","打开视频"}},
        {"Drop a video here",new[]{"Перетащите видео сюда","将视频拖到这里"}},
        {"Play",new[]{"Воспроизвести","播放"}},
        {"Pause",new[]{"Пауза","暂停"}},
        {"Could not play this file.",new[]{"Не удалось воспроизвести файл.","无法播放此文件。"}},
        {"Please wait for the operation to finish.",new[]{"Дождитесь завершения операции.","请等待操作完成。"}},
        {"Opening video…",new[]{"Открываем видео…","正在打开视频…"}},
        {"The video is too short.",new[]{"Файл слишком короткий.","视频太短。"}},
        {"Could not open the file.",new[]{"Не удалось открыть файл.","无法打开文件。"}},
        {"Preview error: ",new[]{"Ошибка предпросмотра: ","预览错误："}},
        {"Export clip",new[]{"Экспорт фрагмента","导出片段"}},
        {"Duration   ",new[]{"Длительность   ","时长   "}},
        {"File type",new[]{"Тип файла","文件类型"}},
        {"Quality",new[]{"Качество","画质"}},
        {"Frame rate",new[]{"Частота кадров","帧率"}},
        {"File name",new[]{"Название файла","文件名"}},
        {"Save folder",new[]{"Папка сохранения","保存位置"}},
        {"Choose folder",new[]{"Выбрать папку","选择文件夹"}},
        {"Cancel",new[]{"Отмена","取消"}},
        {"Enter a valid file name.",new[]{"Введите допустимое название файла.","请输入有效的文件名。"}},
        {"Choose an existing folder.",new[]{"Выберите существующую папку.","请选择已有的文件夹。"}},
        {"A file with this name exists. Choose another name.",new[]{"Файл с таким именем уже есть. Измените имя.","文件名已存在，请更改名称。"}},
        {"Saving clip…",new[]{"Сохраняем фрагмент…","正在保存片段…"}},
        {"Saved: ",new[]{"Сохранено: ","已保存："}},
        {"Export error: ",new[]{"Ошибка экспорта: ","导出错误："}},
        {"Choose a save folder",new[]{"Выберите папку для сохранения","选择保存文件夹"}},
        {"Install VLC 3 for Windows x64 to play videos.",new[]{"Для воспроизведения установите VLC 3 для Windows x64.","请安装 Windows x64 版 VLC 3 以播放视频。"}},
        {"Could not start VLC.",new[]{"Не удалось запустить VLC.","无法启动 VLC。"}},
        {"Could not open the video.",new[]{"Не удалось открыть видео.","无法打开视频。"}},
        {"Could not create the player.",new[]{"Не удалось создать плеер.","无法创建播放器。"}},
        {"Could not start playback.",new[]{"Не удалось начать воспроизведение.","无法开始播放。"}},
        {"Volume",new[]{"Громкость","音量"}},
        {"Timeline",new[]{"Таймлайн","时间线"}},
        {"Clear editor",new[]{"Очистить редактор","清空编辑器"}},
        {"Export volume",new[]{"Громкость экспорта","导出音量"}},
        {"Link volumes",new[]{"Связать уровни громкости","联动音量"}},
        {"Unlink volumes",new[]{"Разделять уровни громкости","取消音量联动"}},
        {"Language",new[]{"Язык","语言"}},
        {"Videos",new[]{"Видео","视频"}},
        {"All files",new[]{"Все файлы","所有文件"}},
        {"Selected {0} of {1}",new[]{"Выбрано {0} из {1}","已选 {0}，总时长 {1}"}},
        {" s",new[]{" с"," 秒"}},
        {" min",new[]{" мин"," 分"}},
        {" h",new[]{" ч"," 小时"}},
    };
    public static string T(string english){return Language==0?english:translations[english][Language-1];}
    public static void Load(){
        try{Language=Math.Max(0,Array.IndexOf(Codes,File.ReadAllText(Pref).Trim()));}
        catch(IOException){Language=0;}catch(UnauthorizedAccessException){Language=0;}
    }
    public static void Select(int index){
        Language=index;
        try{Directory.CreateDirectory(Path.GetDirectoryName(Pref));File.WriteAllText(Pref,Codes[index]);}
        catch(IOException){}catch(UnauthorizedAccessException){}
    }
}
