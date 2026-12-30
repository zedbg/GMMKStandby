using Microsoft.Win32;
using System.Diagnostics;
using System.Windows.Forms;
using System.Drawing;
using System.ComponentModel;
using System.Threading;
using System;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
internal sealed partial class GmmkStandby : Form {
    [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid guid);
    [DllImport("cfgmgr32.dll",ExactSpelling=true)] static extern uint CM_Get_Device_Interface_List_SizeW(out uint n,ref Guid g,IntPtr id,uint flags);
    [DllImport("cfgmgr32.dll",ExactSpelling=true)] static extern uint CM_Get_Device_Interface_ListW(ref Guid g,IntPtr id,IntPtr buf,uint n,uint flags);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true,ExactSpelling=true)]
    static extern SafeFileHandle CreateFileW(string path,uint access,uint share,IntPtr sa,uint mode,uint flags,IntPtr template);
    [StructLayout(LayoutKind.Sequential,Size=12)] struct Attr {public uint size; public ushort vid,pid,rev;}
    [DllImport("hid.dll")] static extern byte HidD_GetAttributes(SafeFileHandle h,ref Attr attr);
    [DllImport("hid.dll")] static extern byte HidD_GetPreparsedData(SafeFileHandle h,out IntPtr pp);
    [DllImport("hid.dll")] static extern byte HidD_FreePreparsedData(IntPtr pp);
    [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr pp,[Out] ushort[] caps);
    [DllImport("hid.dll",SetLastError=true)] static extern byte HidD_SetFeature(SafeFileHandle h,[In] byte[] data,int length);
    static SafeFileHandle Open(string p,uint access) {
        SafeFileHandle h=CreateFileW(p,access,3,IntPtr.Zero,3,0,IntPtr.Zero);
        if(h.IsInvalid) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        return h;
    }
    static bool Match(SafeFileHandle h,out string details) {
        Attr a=new Attr(); a.size=12;
        if(HidD_GetAttributes(h,ref a)==0 || a.vid!=0x342d || a.pid!=0xe3df)
            throw new Exception("Cannot verify USB identity.");
        IntPtr pp;
        if(HidD_GetPreparsedData(h,out pp)==0) throw new Exception("Cannot read HID descriptor.");
        try {
            ushort[] caps=new ushort[32];
            if(HidP_GetCaps(pp,caps)!=0x110000) throw new Exception("HID capabilities unavailable.");
            details=String.Format("{0:X4}:{1:X4}   Feature {2} bytes",caps[1],caps[0],caps[4]);
            return caps[1]==0xffff && caps[0]==2 && caps[4]==65;
        } finally { HidD_FreePreparsedData(pp); }
    }
    static string[] Paths(){
        Guid g; HidD_GetHidGuid(out g);uint n;
        if(CM_Get_Device_Interface_List_SizeW(out n,ref g,IntPtr.Zero,0)!=0||n<2||n>8388608)
            throw new Exception("Cannot enumerate HID devices.");
        IntPtr mem=Marshal.AllocHGlobal((int)n*2);
        try {
            if(CM_Get_Device_Interface_ListW(ref g,IntPtr.Zero,mem,n,0)!=0)
                throw new Exception("Device list changed. Scan again.");
            return Marshal.PtrToStringUni(mem,(int)n).Split('\0');
        } finally {Marshal.FreeHGlobal(mem);}
    }
    static string Target(string p){
        string[] v=p.ToLowerInvariant().Split('#');
        if(v.Length!=4||v[0]!=@"\\?\hid")return null;
        switch(v[1]){
            case "vid_342d&pid_e3df&mi_02":return "MI_02";

            default:return null;
        }
    }
    static string FindBoard(){
        string result=null;
        foreach(string p in Paths()){
            if(Target(p)!="MI_02")continue;
            if(result!=null)throw new Exception("Multiple matching keyboards.");
            string info;
            using(var h=Open(p,0)){
                if(!Match(h,out info))throw new Exception("Incompatible HID interface.");
            }
            result=p;
        }
        if(result==null)throw new Exception("No GMMK 3 HE detected: 342D:E3DF / MI_02.");
        return result;
    }
    [DllImport("hid.dll",SetLastError=true)] static extern byte HidD_GetFeature(SafeFileHandle h,[In,Out] byte[] data,int length);
    // CORE 2.1.25 SleepTimeSettings.toGetReportBuffer. Byte 0 is the Windows report ID.
    static byte[] Query(){
        byte[] b=new byte[65]; b[1]=0x92; b[8]=0x6d; return b;
    }
    static int Read(byte[] r,int offset){
        return r[1+offset] | (r[2+offset]<<8);
    }
    static void Check(byte[] r){
        if(r.Length!=65 || r[0]!=0 || r[1]!=0x92 || BitConverter.ToString(r)==BitConverter.ToString(Query()))
            throw new Exception("Unrecognized response or query echo. No timer inferred.");
    }
    static void Test(){
        byte[] q=Query();
        if(q.Length!=65 || q[1]!=146 || q[8]!=109)throw new Exception("Query test failed.");
        try{Check(q);}catch(Exception){return;}
        throw new Exception("Echo test failed.");
    }
    // CORE 2.1.5.14 PrepareSleeptimeBuffer. No adjustable offsets or raw packet input.
    static byte[] Legacy(int minutes){
        if(Array.IndexOf(choices,minutes)<0)throw new ArgumentOutOfRangeException("minutes");
        byte[] b=new byte[65];b[1]=0x12;b[8]=0xed;
        for(int i=9;i<=11;i+=2){b[i]=(byte)(minutes*60 & 255);b[i+1]=(byte)(minutes*60 >> 8);}
        for(int i=13;i<=16;i++)b[i]=255;
        return b;
    }
    static void Verify(byte[] b,string prefix){
        if(b.Length!=65 || BitConverter.ToString(b)!=prefix+new String(' ',65-(prefix.Length+1)/3).Replace(" ","-00"))
            throw new Exception("Offline packet test failed.");
    }
    static void Offline(){
        Test();
        Verify(Query(),"00-92-00-00-00-00-00-00-6D");
        Verify(Legacy(5),"00-12-00-00-00-00-00-00-ED-2C-01-2C-01-FF-FF-FF-FF");
        Verify(Legacy(2),"00-12-00-00-00-00-00-00-ED-78-00-78-00-FF-FF-FF-FF");
        byte[] mock=new byte[65];mock[1]=146;mock[2]=44;mock[3]=1;mock[4]=120;mock[10]=164;mock[11]=1;
        Check(mock);
        if(Read(mock,1)!=300||Read(mock,3)!=120||Read(mock,9)!=420)throw new Exception("Parser test failed.");
    }
    static byte[] Snapshot(SafeFileHandle h){
        if(HidD_SetFeature(h,Query(),65)==0)throw new Exception("Timer query failed.");
        Thread.Sleep(550);
        byte[] r=new byte[65];
        if(HidD_GetFeature(h,r,65)==0)throw new Exception("Timer read failed.");
        Thread.Sleep(150);Check(r);
        return r;
    }
    static readonly int[] choices={1,2,3,5,7,10,15,30,60};
    const string Key=@"HKEY_CURRENT_USER\Software\GmmkStandby10";
    const string RunKey=@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run";
    const string App="GMMKStandby";
    static string Command {get{return "\""+Application.ExecutablePath+"\" --tray";}}
    static bool Correct(byte[] r,int m){return Read(r,1)==60*m && Read(r,3)==60*m;}
    static bool ResetFields(byte[] r){
        for(int i=2;i<=13;i++)if(r[i]!=0)return false;
        return true;
    }
    static string Summary(byte[] r){
        return String.Format("BT {0}s    Wireless {1}s    USB {2}s    Deep {3}/{4}/{5}",Read(r,1),Read(r,3),Read(r,9),Read(r,5),Read(r,7),Read(r,11));
    }
    static void PolicyTest(){
        Offline();
        byte[] r=new byte[65];r[1]=146;Check(r);
        if(!ResetFields(r)||Correct(r,2))throw new Exception("Reset check failed.");
        for(int i=2;i<=13;i++){r[i]=1;if(ResetFields(r))throw new Exception("Guard failed.");r[i]=0;}
        foreach(int m in choices){
            var b=Legacy(m);
            if(Read(b,8)!=m*60||Read(b,10)!=m*60||Read(b,16)!=0)throw new Exception("Packet check failed.");
            Array.Copy(b,9,r,2,8);
            if(!Correct(r,m)||ResetFields(r))throw new Exception("Timer check failed.");
        }
    }
    static string Core(){
        int id=int.MaxValue;
        foreach(var p in Process.GetProcessesByName("Glorious Core"))using(p){id=Math.Min(id,p.Id);}
        return id==int.MaxValue?"closed":id.ToString();
    }
    static bool Connected(){
        foreach(string p in Paths())if(Target(p)=="MI_02")return true;
        return false;
    }
    readonly NotifyIcon icon=new NotifyIcon();
    readonly System.Windows.Forms.Timer tick=new System.Windows.Forms.Timer{Interval=5000};
    readonly Label state=new Label(),mode=new Label();
    readonly ComboBox delay=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};
    readonly Button apply=new Button(),read=new Button();
    readonly CheckBox auto=new CheckBox(),startup=new CheckBox();
    readonly TextBox log=new TextBox{ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical};
    bool busy,exit,connected,loading=true;
    int target=2;
    string core="",reason="";
    DateTime due=DateTime.MaxValue;
    void Add(Control control,string text,int x,int y,int w,int h){
        control.SetBounds(x,y,w,h);control.Text=text;Controls.Add(control);
    }
    void ShowWindow(){UpdateTheme();Show();WindowState=FormWindowState.Normal;Activate();}
    void Note(string s){
        if(log.TextLength>12000)log.Clear();
        log.AppendText(DateTime.Now.ToString("HH:mm:ss")+"   "+s+"\r\n");
    }
    void Status(){
        mode.Text=(auto.Checked?"Auto restore on":"Auto restore off")+"     /     Saved timer "+target+" min";
        icon.Text=App+" "+VersionText+"  |  "+target+" min  |  "+(auto.Checked?"Auto":"Manual");
    }
    void Schedule(string why){
        if(!auto.Checked)return;
        reason=why;due=DateTime.UtcNow.AddSeconds(35);
        Note(why+". Checking in 35 seconds.");
    }
    void MonitorTick(){
        if(!auto.Checked||busy||!Enabled)return;
        try{
            string now=Core();bool present=Connected();
            if(!present)due=DateTime.MaxValue;
            else if(!connected || core!=now)Schedule(!connected?"Device detected":"CORE process changed");
            core=now;connected=present;
            if(present && DateTime.UtcNow>=due){due=DateTime.MaxValue;RunCheck(true,true,reason);}
        }catch(Exception e){due=DateTime.MaxValue;state.Text=e.Message;}
    }
    protected override void WndProc(ref Message msg){
        base.WndProc(ref msg);
        if(msg.Msg==0x218 && msg.WParam.ToInt64()==18 && auto!=null && auto.Checked)Schedule("Windows resumed");
    }
    void Warn(string message){
        if(!Visible)icon.ShowBalloonTip(6000,App,message,ToolTipIcon.Warning);
    }
    GmmkStandby(bool hidden){
        Text=App+" "+VersionText;Font=new Font("Segoe UI",10);AutoScaleMode=AutoScaleMode.Dpi;
        ClientSize=new Size(604,478);BackColor=Color.White;ForeColor=Color.FromArgb(25,43,65);
        FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
        Add(new Label{Font=new Font("Segoe UI",16,FontStyle.Bold)},"GMMK 3 HE   /   Standby",22,15,455,39);
        Add(release,VersionText,510,19,70,30);
        Add(mode,"",24,58,555,26);
        Add(delay,"",24,97,135,32);Add(apply,"Apply",170,92,190,40);Add(read,"Read timers",370,92,210,40);
        Add(auto,"Restore saved timer automatically after a reset",24,147,550,28);
        Add(startup,"Start in the system tray when I sign in",24,178,550,28);
        Add(state,"Ready. No changes sent.",24,222,552,43);
        log.BackColor=Color.FromArgb(241,246,249);log.Font=new Font("Consolas",9);
        Add(log,"",24,266,556,127);
        Add(warning,"Timer changes may persist in flash. Exit before firmware updates.\r\nX hides this window. Right-click the tray icon to exit.",24,408,560,60);
        foreach(int m in choices)delay.Items.Add(m+" min");
        int saved=Convert.ToInt32(Registry.GetValue(Key,"Minutes",2) ?? 2);
        if(Array.IndexOf(choices,saved)>=0)target=saved;
        delay.SelectedIndex=Array.IndexOf(choices,target);
        auto.Checked=saved==target && Convert.ToString(Registry.GetValue(Key,"Auto",0))=="1";
        UpdateStartup();
        startup.Checked=Convert.ToString(Registry.GetValue(RunKey,App,""))==Command;
        LoadIcons();icon.ContextMenuStrip=new ContextMenuStrip();
        icon.ContextMenuStrip.Items.Add("Settings",null,delegate{ShowWindow();});
        icon.ContextMenuStrip.Items.Add("Exit",null,delegate{if(busy){ShowWindow();return;}exit=true;Close();});
        icon.ContextMenuStrip.Opening+=delegate{UpdateTheme();};
        icon.DoubleClick+=delegate{ShowWindow();};icon.Visible=true;
        FormClosing+=delegate(object o,FormClosingEventArgs e){if(!exit&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();}};
        FormClosed+=delegate{tick.Dispose();icon.Visible=false;icon.Dispose();smallIcon.Dispose();windowIcon.Dispose();};
        Resize+=delegate{if(WindowState==FormWindowState.Minimized)Hide();};
        read.Click+=delegate{RunCheck(false,false,"Manual read");};
        apply.Click+=delegate{
            int m=choices[delay.SelectedIndex];
            if(Confirm("Save "+m+" min and apply if different? This may write flash, clear USB fields and set legacy deep timers to Never. No automatic rollback. Keep CORE idle."))
                RunCheck(false,true,"Apply");
        };
        auto.CheckedChanged+=delegate{
            if(loading)return;
            if(auto.Checked && !Confirm("Restore the saved "+target+" min timer when two readings show all six fields at zero? This may write flash while CORE is running. It clears USB fields and sets both legacy deep timers to Never.")){
                auto.Checked=false;return;
            }
            try{
                if(auto.Checked)Registry.SetValue(Key,"Minutes",target);
                Registry.SetValue(Key,"Auto",auto.Checked?1:0);
                due=DateTime.MaxValue;Status();Schedule("Auto restore enabled");
            }catch(Exception ex){loading=true;auto.Checked=!auto.Checked;loading=false;MessageBox.Show(ex.Message);}
        };
        startup.CheckedChanged+=delegate{
            if(loading)return;
            try{
                if(startup.Checked)Registry.SetValue(RunKey,App,Command);
                else using(var key=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run",true)){if(key!=null)key.DeleteValue(App,false);}
            }catch(Exception ex){loading=true;startup.Checked=!startup.Checked;loading=false;MessageBox.Show(ex.Message);}
        };
        loading=false;Status();UpdateTheme();tick.Tick+=delegate{UpdateTheme();MonitorTick();};tick.Start();
        Shown+=delegate{if(hidden)Hide();MonitorTick();};
    }
    void RunCheck(bool automatic,bool write,string why){
        if(busy)return;
        int m=automatic||!write?target:choices[delay.SelectedIndex];
        busy=true;auto.Enabled=apply.Enabled=read.Enabled=delay.Enabled=false;
        state.Text="Checking keyboard...";Note(why);
        var worker=new BackgroundWorker();
        string before="",after="",result="";
        bool sent=false,verified=false;
        worker.DoWork+=delegate{
            string initial=Core();
            if(automatic && initial!=core)throw new Exception("CORE is restarting. Check deferred.");
            string path=FindBoard(),info;
            using(var h=Open(path,0xc0000000)){
                if(!Match(h,out info))throw new Exception("Unexpected HID interface.");
                byte[] r=Snapshot(h);before=Summary(r);
                if(!write){result=before;return;}
                if(Correct(r,m)){verified=true;result="Already set to "+m+" min. No write.";return;}
                if(automatic){
                    if(!ResetFields(r))throw new Exception("Unexpected timer values. Review and apply manually.");
                    long last=Convert.ToInt64(Registry.GetValue(Key,"LastAttempt",0));
                    if(DateTime.UtcNow.Ticks-last<TimeSpan.FromMinutes(3).Ticks)
                        throw new Exception("Recent write. Check manually after three minutes.");
                    Thread.Sleep(1500);
                }
                byte[] second=Snapshot(h);
                if(Summary(r)!=Summary(second)||initial!=Core()||FindBoard()!=path)
                    throw new Exception("Device, timers or CORE changed. No write.");
                byte[] frame=Legacy(m);
                Registry.SetValue(Key,"LastAttempt",DateTime.UtcNow.Ticks,RegistryValueKind.QWord);
                sent=true;
                if(HidD_SetFeature(h,frame,65)==0)throw new Exception("Timer send failed.");
                Thread.Sleep(1100);
                byte[] check=Snapshot(h);after=Summary(check);
                if(!Correct(check,m)||Read(check,5)!=65535||Read(check,7)!=65535)
                    throw new Exception("Timer verification failed.");
                verified=true;result=(automatic?"Restored ":"Applied ")+m+" min. Readback verified.";
            }
        };
        worker.RunWorkerCompleted+=delegate(object sender,RunWorkerCompletedEventArgs e){
            busy=false;auto.Enabled=apply.Enabled=read.Enabled=delay.Enabled=true;
            if(before!="")Note(before);if(after!="")Note(after);
            if(e.Error!=null){
                result=e.Error.Message;
                if(sent){
                    auto.Checked=false;
                    result+=" Check manually. No retry.";
                }
                Warn(result);
            }else if(!automatic && verified){
                try{Registry.SetValue(Key,"Minutes",m);target=m;Status();due=DateTime.MaxValue;}
                catch(Exception ex){auto.Checked=false;result+=" Save failed. "+ex.Message;}
            }
            state.Text=result;Note(result);worker.Dispose();
        };
        worker.RunWorkerAsync();
    }
    [STAThread] static int Main(string[] args){
        try{
            PolicyTest();
            if(args.Length==1 && args[0]=="--test")return 0;
            bool first;
            using(var mutex=new Mutex(true,@"Local\GmmkStandby10",out first)){
                if(!first){MessageBox.Show("Already running. Double-click the tray icon.",App);return 0;}
                Application.EnableVisualStyles();
                using(var app=new GmmkStandby(args.Length==1 && args[0]=="--tray"))Application.Run(app);
            }
            return 0;
        }catch(Exception e){MessageBox.Show(e.Message,App);return 1;}
    }
}
