// PoE2 Pocket 1.0.1, Windows / .NET Framework 4.x
// Build in a Framework developer prompt: csc /target:winexe /optimize+ /out:PoE2-Pocket.exe PoE2-Pocket.cs
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyVersion("1.0.1.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.0.1.0")]

public class PocketItems {
    public readonly List<string> Items = new List<string>();
    public static bool IsGame(string proc) {
        return Regex.IsMatch(proc ?? "", @"^PathOfExile(?:2)?(?:_?x64)?(?:Steam|EGS|Epic|Kakao|Client)?(?:_?x64)?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }
    public static string Parse(string raw) {
        if (String.IsNullOrEmpty(raw) || raw.Length > 24000 || raw.Contains("\0")) return null;
        string t=raw.Replace("\r\n","\n").Replace('\r','\n').Trim();
        // Strip a leading clipboard byte-order mark using .NET Framework 4.x APIs.
        int offset=0;
        while(offset<t.Length && (t[offset]=='\ufeff' || Char.IsWhiteSpace(t[offset]))) offset++;
        if(offset!=0)t=t.Substring(offset);
        if (!Regex.IsMatch(t,@"\A(?:(?:Item Class|Класс предмета|Класс предметов|Класс):[ \t]*[^\n]+\n)?(?:Rarity|Редкость):[ \t]*[^\n]+\n",RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))return null;
        if(!Regex.IsMatch(t,@"(?m)^-{6,}[ \t]*$"))return null;
        return t.Replace("\n","\r\n");
    }
    public int Add(string text) {
        string t=Parse(text);
        if(t==null)return -1;
        if(Items.Contains(t))return 0;
        Items.Add(t);return 1;
    }
    public string Summary() {
        return Items.Count==0 ? "" : "PoE 2 / Предметы для сравнения ("+Items.Count+")\r\n\r\n"+String.Join("\r\n\r\n",Items.ToArray());
    }
}

public sealed class Pocket : Form {
    [DllImport("user32.dll")] static extern bool AddClipboardFormatListener(IntPtr window);
    [DllImport("user32.dll")] static extern bool RemoveClipboardFormatListener(IntPtr window);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out int id);
    [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr window,int id,uint mod,uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr window,int id);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    const int HotID=415, WM_CLIPBOARDUPDATE=0x31D, WM_HOTKEY=0x312;
    readonly PocketItems bag=new PocketItems();
    readonly Label state=new Label(), count=new Label(), status=new Label();
    readonly Button start=new Button(), copy=new Button(), clear=new Button(), undo=new Button();
    readonly CheckBox sound=new CheckBox();
    readonly TextBox preview=new TextBox();
    readonly Timer limit=new Timer(), retry=new Timer();
    bool active=false,hot=false;
    uint seq;
    int attempts;
    static Color bg=Color.FromArgb(21,27,36),fg=Color.FromArgb(242,246,250),dim=Color.FromArgb(182,196,212),teal=Color.FromArgb(112,229,199),panel=Color.FromArgb(35,45,59);
    void Place(Control w, int x,int y,int width,int h, string s,float size,Color ink,bool bold) {
        w.SetBounds(x,y,width,h);w.Text=s;w.ForeColor=ink;
        w.Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular);
        Controls.Add(w);
    }
    void Btn(Button b,int x,int width,string s,bool prim,EventHandler action) {
        Place(b,x,452,width,42,s,10,prim?bg:fg,true);
        b.BackColor=prim?teal:panel;b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;b.Click+=action;
    }
    public Pocket() {
        Text="PoE 2 Pocket  •  1.0.1"; BackColor=bg; ForeColor=fg;
        StartPosition=FormStartPosition.CenterScreen; FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
        AutoScaleMode=AutoScaleMode.None;ClientSize=new Size(694,555);
        Place(new Label(),24,16,430,42,"PoE 2   /   Рюкзак",19,fg,true);
        Place(count,455,24,213,30,"Предметов   0",11,teal,true);count.TextAlign=ContentAlignment.TopRight;
        Place(new Label(),26,68,652,28,"1. Нажми «Начать». В игре наводи на вещи и нажимай Ctrl + C на каждой.",10,fg,false);
        Place(new Label(),26,95,652,28,"2. Нажми F8 в игре. Вставь весь список в чат через Ctrl + V.",10,fg,false);
        Place(state,26,135,438,27,"Сбор выключен",10,teal,true);
        Place(sound,465,130,205,30,"Звук при добавлении",9,dim,false);sound.Checked=true;
        preview.Multiline=true; preview.ReadOnly=true; preview.ScrollBars=ScrollBars.Vertical;
        preview.BorderStyle=BorderStyle.FixedSingle;preview.BackColor=panel;preview.WordWrap=true;
        Place(preview,26,168,642,230,"",10,fg,false);
        Place(status,26,405,648,43,"В списке остаются только карточки вещей из PoE. Точные повторы пропускаются.",9,dim,false);
        Btn(start,26,134,"Начать",true,delegate{if(active)Pause();else Begin();});
        Btn(copy,170,214,"Скопировать всё",false,delegate{Finish();});
        Btn(undo,394,154,"Убрать последн.",false,delegate{if(bag.Items.Count>0){bag.Items.RemoveAt(bag.Items.Count-1);RefreshList();status.Text="Последний предмет убран."; }});
        Btn(clear,558,110,"Очистить",false,delegate{if(bag.Items.Count==0)return;if(MessageBox.Show(this,"Очистить список предметов?","PoE 2 Pocket",MessageBoxButtons.YesNo)==DialogResult.Yes){bag.Items.Clear();RefreshList();status.Text="Список очищен."; }});
        Place(new Label(),26,508,648,42,"Только локально. При сборе программа проверяет новый текст в буфере, пока активна игра.\r\nПауза через 10 минут. Копирование заменяет содержимое буфера обмена.",9,dim,false);
        limit.Interval=600000;limit.Tick+=delegate{Pause();status.Text="Прошло 10 минут. Список на месте, можно продолжить сбор.";};
        retry.Interval=35;retry.Tick+=delegate{retry.Stop();ReadItem();};
        FormClosing+=delegate{Pause();};
        using(Graphics g=CreateGraphics()){float f=g.DpiX/96f;if(f>1.01f)Scale(new SizeF(f,f));}
    }
    static bool IsPoE() {
        try {
            int id;GetWindowThreadProcessId(GetForegroundWindow(),out id);
            if(id<=0)return false;
            using(Process p=Process.GetProcessById(id))return PocketItems.IsGame(p.ProcessName);
        }catch{return false;}
    }
    void Begin() {
        if(active)return;
        seq=GetClipboardSequenceNumber();
        if(!AddClipboardFormatListener(Handle)){status.Text="Не удалось подключиться к буферу обмена. Перезапусти программу.";return;}
        active=true;hot=RegisterHotKey(Handle,HotID,0x4000,0x77);
        state.Text=hot?"Сбор включён   /   F8 завершит сбор":"Сбор включён   /   F8 занята";
        status.Text=hot?"Можно свернуть окно и перейти в игру. F8 остановит сбор и скопирует список.":"Для завершения вернись сюда и нажми «Скопировать всё».";
        start.Text="Пауза";copy.Text="Скопировать всё";limit.Start();
    }
    void Pause() {
        if(active){active=false;RemoveClipboardFormatListener(Handle);}
        if(hot){UnregisterHotKey(Handle,HotID);hot=false;}
        limit.Stop();retry.Stop();state.Text="Сбор выключен";start.Text=bag.Items.Count==0?"Начать":"Продолжить";
    }
    void RefreshList() {
        count.Text="Предметов   "+bag.Items.Count;
        preview.Text=bag.Summary();preview.SelectionStart=preview.TextLength;preview.ScrollToCaret();
        if(!active)start.Text=bag.Items.Count==0?"Начать":"Продолжить";
    }
    void ReadItem() {
        if(!active || seq!=GetClipboardSequenceNumber() || !IsPoE())return;
        try {
            string item=Clipboard.GetText(TextDataFormat.UnicodeText);
            if(!IsPoE() || seq!=GetClipboardSequenceNumber())return;
            int result=bag.Add(item);
            if(result==1){
                RefreshList();status.Text="Добавлено. Точные совпадения считаются одним предметом.";
                if(sound.Checked)System.Media.SystemSounds.Asterisk.Play();
            }else if(result==0)status.Text="Этот предмет уже есть в списке.";
            else status.Text="Не похоже на карточку предмета. Наведи на предмет в игре и нажми Ctrl + C.";
        }catch(ExternalException){
            if(++attempts<5)retry.Start();else status.Text="Буфер занят. Скопируй последний предмет ещё раз.";
        }
    }
    void Finish(){
        if(bag.Items.Count==0){status.Text="Список пуст. Проверь, что игра запущена и Ctrl + C копирует карточку.";System.Media.SystemSounds.Hand.Play();return;}
        Pause();
        try{
            Clipboard.SetDataObject(bag.Summary(),true,8,45);
            state.Text="Список скопирован   /   Ctrl + V в чате";
            status.Text="Сбор остановлен. Нажми «Очистить» перед следующим рюкзаком.";
            System.Media.SystemSounds.Exclamation.Play();
        }catch(ExternalException){status.Text="Буфер занят. Нажми «Скопировать всё» ещё раз.";}
    }
    protected override void WndProc(ref Message m){
        if(active && m.Msg==WM_CLIPBOARDUPDATE){
            uint n=GetClipboardSequenceNumber();
            if(n!=seq){seq=n;retry.Stop();attempts=0;ReadItem();}
        }
        if(active && m.Msg==WM_HOTKEY && m.WParam.ToInt32()==HotID){
            uint n=GetClipboardSequenceNumber();
            if(n!=seq || retry.Enabled){seq=n;retry.Stop();attempts=0;ReadItem();}
            if(!retry.Enabled)Finish();
        }
        base.WndProc(ref m);
    }
    [STAThread] public static void Main(){
        SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new Pocket());
    }
}
