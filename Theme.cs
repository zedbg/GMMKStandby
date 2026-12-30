using System;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Win32;
using System.Runtime.InteropServices;
using System.Reflection;

[assembly: AssemblyTitle("GMMKStandby")]
[assembly: AssemblyProduct("GMMKStandby")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]

internal sealed partial class GmmkStandby {
    const string VersionText="v1.1";
    const string OldName="GMMK Standby";
    readonly Label release=new Label{TextAlign=ContentAlignment.MiddleCenter,Font=new Font("Segoe UI",10,FontStyle.Bold)};
    readonly Label warning=new Label();
    bool styled,night,contrast;
    System.Drawing.Icon smallIcon,windowIcon;
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h,int id,ref int value,int size);
    [DllImport("uxtheme.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern int SetWindowTheme(IntPtr h,string sub,string ids);
    static void Caption(Form f,bool dark){
        try{
            int value=dark?1:0;
            if(DwmSetWindowAttribute(f.Handle,20,ref value,4)!=0)
                DwmSetWindowAttribute(f.Handle,19,ref value,4);
        }catch(ExternalException){}catch(DllNotFoundException){}catch(EntryPointNotFoundException){}
    }
    void LoadIcons(){
        using(var stream=typeof(GmmkStandby).Assembly.GetManifestResourceStream("GMMKStandby.ico")){
            windowIcon=new System.Drawing.Icon(stream,SystemInformation.IconSize);
            stream.Position=0;
            smallIcon=new System.Drawing.Icon(stream,SystemInformation.SmallIconSize);
        }
        Icon=windowIcon;icon.Icon=smallIcon;
    }
    class MenuColors:ProfessionalColorTable {
        readonly Color surface,hover,line;
        public MenuColors(Color bg,Color selected,Color edge){surface=bg;hover=selected;line=edge;}
        public override Color ToolStripDropDownBackground{get{return surface;}}
        public override Color MenuBorder{get{return line;}}
        public override Color MenuItemSelected{get{return hover;}}
        public override Color MenuItemBorder{get{return hover;}}
        public override Color MenuItemSelectedGradientBegin{get{return hover;}}
        public override Color MenuItemSelectedGradientEnd{get{return hover;}}
    }
    void StyleButton(Button b,bool primary){
        b.FlatStyle=contrast?FlatStyle.System:FlatStyle.Flat;
        b.UseVisualStyleBackColor=contrast;
        b.BackColor=contrast?SystemColors.Control:primary?Color.FromArgb(255,182,52):night?Color.FromArgb(48,55,66):Color.FromArgb(236,240,245);
        b.ForeColor=contrast?SystemColors.ControlText:primary?Color.FromArgb(22,27,34):ForeColor;
        b.FlatAppearance.BorderSize=0;
        b.FlatAppearance.MouseOverBackColor=primary?Color.FromArgb(255,202,97):night?Color.FromArgb(69,78,91):Color.FromArgb(218,227,238);
    }
    void UpdateTheme(){
        bool high=SystemInformation.HighContrast;
        bool dark=false;
        try{dark=!high && Convert.ToString(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1))=="0";}catch(Exception){}
        if(styled && dark==night && high==contrast)return;
        styled=true;night=dark;contrast=high;
        BackColor=high?SystemColors.Control:dark?Color.FromArgb(25,29,36):Color.White;
        ForeColor=high?SystemColors.ControlText:dark?Color.FromArgb(240,243,248):Color.FromArgb(25,43,65);
        Color panel=high?SystemColors.Window:dark?Color.FromArgb(36,42,52):Color.FromArgb(241,245,249);
        Color muted=high?ForeColor:dark?Color.FromArgb(184,197,213):Color.FromArgb(68,86,109);
        mode.ForeColor=muted;warning.ForeColor=muted;
        release.BackColor=panel;release.ForeColor=high?ForeColor:dark?Color.FromArgb(255,195,82):Color.FromArgb(130,72,0);
        log.BackColor=delay.BackColor=panel;log.ForeColor=delay.ForeColor=high?SystemColors.WindowText:ForeColor;
        log.BorderStyle=BorderStyle.FixedSingle;
        delay.FlatStyle=high?FlatStyle.System:FlatStyle.Flat;
        foreach(CheckBox box in new CheckBox[]{auto,startup}){
            box.UseVisualStyleBackColor=false;box.BackColor=BackColor;box.ForeColor=ForeColor;
        }
        StyleButton(apply,true);StyleButton(read,false);
        var menu=icon.ContextMenuStrip;
        menu.ShowImageMargin=false;menu.BackColor=BackColor;menu.ForeColor=ForeColor;
        if(high)menu.RenderMode=ToolStripRenderMode.System;
        else menu.Renderer=new ToolStripProfessionalRenderer(new MenuColors(BackColor,panel,muted)){RoundedEdges=false};
        foreach(ToolStripItem item in menu.Items)item.ForeColor=ForeColor;
        Caption(this,dark);
        try{SetWindowTheme(log.Handle,dark?"DarkMode_Explorer":null,null);}catch(Exception){}
        Invalidate(true);
    }
    bool Confirm(string message){
        using(var dlg=new Form()){
            dlg.Text=App+" "+VersionText;dlg.Icon=windowIcon;dlg.Font=Font;
            dlg.AutoScaleMode=AutoScaleMode.Dpi;dlg.FormBorderStyle=FormBorderStyle.FixedDialog;
            dlg.StartPosition=FormStartPosition.CenterParent;dlg.ShowInTaskbar=false;
            dlg.MinimizeBox=dlg.MaximizeBox=false;dlg.BackColor=BackColor;dlg.ForeColor=ForeColor;
            dlg.ClientSize=new Size(490,212);
            var prompt=new Label{Text=message,Left=20,Top=18,Width=450,Height=130};
            var yes=new Button{Text="Confirm",Left=348,Top=157,Width=122,Height=36,DialogResult=DialogResult.Yes};
            var no=new Button{Text="Cancel",Left=216,Top=157,Width=122,Height=36,DialogResult=DialogResult.Cancel};
            StyleButton(yes,true);StyleButton(no,false);
            dlg.Controls.AddRange(new Control[]{prompt,no,yes});dlg.CancelButton=no;dlg.AcceptButton=no;
            dlg.Shown+=delegate{Caption(dlg,night);no.Focus();};
            return dlg.ShowDialog(this)==DialogResult.Yes;
        }
    }
    // Only migrate the precise startup command written by version 1.0.
    void UpdateStartup(){
        string old=Convert.ToString(Registry.GetValue(RunKey,OldName,""));
        string current=Convert.ToString(Registry.GetValue(RunKey,App,""));
        if(!String.IsNullOrEmpty(old) && old.StartsWith("\"") &&
           old.EndsWith("\\GmmkStandby.exe\" --tray",StringComparison.OrdinalIgnoreCase) &&
           old.Split('"').Length==3 && (String.IsNullOrEmpty(current)||current==Command)){
            try{
                Registry.SetValue(RunKey,App,Command);
                using(var k=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run",true))
                    if(k!=null && (string)k.GetValue(OldName)==old)k.DeleteValue(OldName,false);
                Note("Updated sign-in entry from v1.0.");
            }catch(Exception e){Note("Check Startup apps. "+e.Message);}
        }
    }
}
