using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Drawing;
using System.Windows.Forms;

[assembly: AssemblyTitle("AOT3 VRAM Residency Fix")]
[assembly: AssemblyProduct("AOT3 VRAM Residency Fix")]
[assembly: AssemblyVersion("8.0.0.0")]
[assembly: AssemblyFileVersion("8.0.0.0")]

internal sealed class App : Form {
    static readonly Color ink = Color.FromArgb(25,42,58), teal = Color.FromArgb(0,104,95),
        gray = Color.FromArgb(65,83,99), pale = Color.FromArgb(232,245,241);
    const string Title = "AOT3 VRAM Residency Fix";
    readonly Label heading, caption, prompt, path, status, details, notice;
    readonly Button language, browse, check, apply, restore;
    int state = -1;
    bool busy;
    string exe;
    static string T(string en, string zh) { return Files.T(en, zh); }

    Label Line(int x, int y, int w, int h, float size, Color color, bool bold) {
        var box = new Label { Left=x, Top=y, Width=w, Height=h, ForeColor=color,
            Font=new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
            TextAlign=ContentAlignment.MiddleLeft, UseMnemonic=false };
        Controls.Add(box);
        return box;
    }
    Button Btn(int x, int y, int width, int height, bool main) {
        var b = new Button { Left=x, Top=y, Width=width, Height=height, FlatStyle=FlatStyle.Flat,
            BackColor=main ? teal : Color.FromArgb(235,240,244), ForeColor=main ? Color.White : ink,
            Cursor=Cursors.Hand, UseVisualStyleBackColor=false };
        b.FlatAppearance.BorderSize=0;
        Controls.Add(b);
        return b;
    }
    internal App(string selected) {
        SuspendLayout();
        AutoScaleDimensions=new SizeF(96,96);
        AutoScaleMode=AutoScaleMode.Dpi;
        ClientSize=new Size(660,444);
        Font=new Font("Segoe UI",10);
        BackColor=Color.White;
        StartPosition=FormStartPosition.CenterScreen;
        Text=Title+"  v8";
        FormBorderStyle=FormBorderStyle.FixedDialog;
        MaximizeBox=false;
        ShowIcon=false;
        AllowDrop=true;
        Controls.Add(new Panel { Left=0, Top=0, Width=660, Height=5, BackColor=teal });
        heading=Line(26,17,484,42,17,ink,true);
        caption=Line(27,60,602,28,10,teal,true);
        prompt=Line(27,98,602,28,10,ink,true);
        path=Line(28,128,467,40,9.5f,gray,false);
        path.AutoEllipsis=true;
        path.BackColor=Color.FromArgb(245,247,249);
        path.Padding=new Padding(9,0,6,0);
        status=Line(28,187,604,44,11,teal,true);
        details=Line(28,231,604,58,10,gray,false);
        status.Padding=new Padding(12,5,10,0);
        details.Padding=new Padding(12,0,10,6);
        status.BackColor=details.BackColor=pale;
        notice=Line(28,297,604,70,9.5f,gray,false);
        browse=Btn(505,128,127,40,false);
        check=Btn(28,379,126,40,false);
        restore=Btn(301,379,161,40,false);
        apply=Btn(472,379,160,40,true);
        language=Btn(530,24,102,32,false);
        language.Click+=async delegate { Files.Chinese=!Files.Chinese; Localize(); await Inspect(exe); };
        browse.Click+=async delegate {
            using (var pick=new OpenFileDialog {
                Filter="AOT3.exe|AOT3.exe", Title=T("Select AOT3.exe","选择 AOT3.exe"),
                CheckFileExists=true, RestoreDirectory=true, Multiselect=false, DereferenceLinks=false }) {
                if (pick.ShowDialog(this)==DialogResult.OK) await Inspect(pick.FileName);
            }
        };
        check.Click+=async delegate { await Inspect(exe); };
        apply.Click+=async delegate { await Change(true); };
        restore.Click+=async delegate { await Change(false); };
        DragEnter+=delegate(object sender, DragEventArgs e) {
            e.Effect=(!busy && e.Data.GetDataPresent(DataFormats.FileDrop)) ? DragDropEffects.Copy : DragDropEffects.None;
        };
        DragDrop+=async delegate(object sender, DragEventArgs e) {
            var a=e.Data.GetData(DataFormats.FileDrop) as string[];
            if (!busy && a!=null && a.Length==1) await Inspect(a[0]);
        };
        FormClosing+=(s,e)=>{ if (busy && e.CloseReason==CloseReason.UserClosing) e.Cancel=true; };
        Shown+=async delegate { await Inspect(selected); };
        Localize();
        Enable(false,false);
        ResumeLayout(true);
    }
    void Localize() {
        heading.Text=T(Title,"AOT3 显存驻留修复");
        caption.Text=T("v8.0.0    /    STEAM 26917873    /    EXPERIMENTAL","v8.0.0    /    STEAM 26917873    /    实验版");
        prompt.Text=T("Game executable","游戏主程序");
        language.Text=T("简体中文","English");
        browse.Text=T("Browse…","浏览…");
        check.Text=T("Check again","重新检测");
        restore.Text=T("Restore backup","从备份恢复");
        apply.Text=T("Apply v8","应用 v8");
        notice.Text=T("Raises D3D12 heap residency priority without resizing the pool. Applying v8 changes AOT3.exe and invalidates its original signature. Keep the backup next to the game.",
            "提高 D3D12 显存驻留优先级，保留原资源池容量。应用 v8 会修改 AOT3.exe，原始签名将失效。请保留游戏目录中的备份。");
    }
    void Enable(bool running, bool ready) {
        busy=running;
        UseWaitCursor=running;
        language.Enabled=browse.Enabled=AllowDrop=!busy;
        check.Enabled=!busy && !String.IsNullOrEmpty(exe);
        apply.Enabled=!busy && ready && state>=0 && state<2;
        restore.Enabled=!busy && ready && state>=2;
    }
    void Info(string title, string text, bool error) {
        status.ForeColor=error ? Color.FromArgb(142,65,19) : teal;
        status.BackColor=details.BackColor=error ? Color.FromArgb(255,243,228) : pale;
        status.Text=title;
        details.Text=text;
    }
    async Task Inspect(string file) {
        if (busy) return;
        state=-1; exe=file;
        bool ok=false;
        Enable(true,false);
        try {
            if (String.IsNullOrEmpty(file)) {
                path.Text=T("Drop AOT3.exe here or choose Browse","拖入 AOT3.exe 或点击右侧浏览");
                Info(T("Select your game to begin","选择游戏文件以开始"),
                    T("In Steam, right-click the game and select Manage > Browse local files. Select AOT3.exe in that folder. Close the game before applying.",
                    "在 Steam 库中右键游戏，选择「管理 > 浏览本地文件」，然后选择该目录里的 AOT3.exe。应用前请退出游戏。"),false);
                return;
            }
            exe=Path.GetFullPath(file);
            path.Text=exe;
            Info(T("Checking files…","正在校验文件…"),"SHA-256",false);
            state=await Task.Run(()=>Files.Inspect(exe));
            ok=await Task.Run(()=>Files.Ready(exe,state));
            string label=state<2 ? T("Ready to apply","可以应用") : T("v8 installed","已安装 v8");
            string type=(state&1)==0 ? T("Stock base","原版基础") : T("FGToggle preserved","保留帧生成修复");
            Info(label+"    /    "+type, ok ? T("Backup file  ","备份文件  ")+Path.GetFileName(Files.Backup(exe,state))
                : T("This install has no matching v8 backup. Use the original installer or Steam to restore.",
                    "未找到对应的 v8 备份。请用此前的安装工具或 Steam 恢复。"),!ok);
        } catch(Exception e) { Info(T("Cannot use this file","无法使用此文件"),e.Message,true); }
        finally { Enable(false,ok); }
    }
    async Task Change(bool install) {
        if (busy || state<0 || (state<2)!=install) return;
        string ask=install ? T("Back up AOT3.exe and apply v8?","备份 AOT3.exe 并应用 v8？")
            : T("Replace the patched AOT3.exe with the verified backup?","使用已校验的备份恢复 AOT3.exe？");
        if (MessageBox.Show(this,ask+"\r\n\r\n"+exe,Title,MessageBoxButtons.YesNo,MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button2)!=DialogResult.Yes) return;
        Enable(true,false);
        Info(T("Verifying and updating…","正在校验并更新…"),T("Please wait for verification.","请等待校验完成。"),false);
        int shown=state;
        try {
            int result=await Task.Run(()=>Files.Change(exe,shown,install));
            state=result;
            Info(install ? T("v8 installed and verified","v8 已安装并校验通过") : T("Backup restored and verified","已恢复备份并校验通过"),
                T("You can close this tool and launch the game through Steam.","现在可以关闭工具，通过 Steam 启动游戏。"),false);
            Enable(false,true);
        } catch(Exception e) { state=-1; Info(T("Operation stopped","操作已停止"),e.Message,true); Enable(false,false); }
    }
    [STAThread] static void Main(string[] args) {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new App(args.Length==1 ? args[0] : null));
    }
}
