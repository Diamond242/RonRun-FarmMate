using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Linq;
using System.Threading;

class FloatBar:Form {
 protected override bool ShowWithoutActivation => true;
 protected override CreateParams CreateParams
 {
  get
  {
   var parameters = base.CreateParams;
   parameters.ExStyle |= 0x08080080; // No activation, layered tool window.
   return parameters;
  }
 }
}
partial class PanelForm:Form {
 [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,uint modifiers,int key);
 [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
 static readonly string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FarmMate","settings.json");
 static Color ink=Color.FromArgb(19,25,31), card=Color.FromArgb(35,45,54), mint=Color.FromArgb(112,231,174);
 Farm f=new();
 FloatBar bar=new(){TopMost=true,ShowInTaskbar=false,FormBorderStyle=FormBorderStyle.None,StartPosition=FormStartPosition.Manual,Opacity=.94,BackColor=ink};
 NotifyIcon tray=new(){Text="FarmMate"};
 Label time,summary,status,shortcut;
 Button harvest;
 Label shortcutBadge;
 Panel resetTrack, resetFill;
 Label dragGrip;
 readonly ToolTip overlayTip = new();
 readonly Font compactOverlayFont = new("Segoe UI", 8.25f, FontStyle.Bold);
 readonly Font countdownOverlayFont = new("Segoe UI", 12, FontStyle.Bold);
 Point? dragOffset;
 Point dragStart;
 static readonly TimeSpan ResetDelay = TimeSpan.FromSeconds(3);
 Button[] tiles=new Button[3];
 CheckBox floating;
 Button growthSettings, adjustTime, aboutButton, languageButton;
 ContextMenuStrip menu;
 ToolStripMenuItem openItem, harvestItem, overlayItem, aboutItem, exitItem;
 string T(string persian, string english) => f.English ? english : persian;
 RightToLeft ReadingDirection => f.English ? RightToLeft.No : RightToLeft.Yes;
 string ModuleName(int index) => index switch
 {
  0 => T("فن", "Fan"),
  1 => T("واترپمپ", "Water pump"),
  _ => T("لامپ UV", "UV lamp")
 };
 DateTime? resetAt;
 const int HotkeyId=1;
 const int HotkeyMessage=0x0312;
 const uint Alt=0x0001, ControlModifier=0x0002, NoRepeat=0x4000;
 bool quitting,registered;
 readonly bool testMode;

 System.Windows.Forms.Timer timer=new(){Interval=250};
 static string Clock(int seconds)=>$"{seconds/60:00}:{seconds%60:00}";
 static T Put<T>(Form host,T item,string caption,int x,int y,int w,int h,float size=11) where T:Control{
  item.SetBounds(x,y,w,h);item.Text=caption;item.Font=new Font("Segoe UI",size,FontStyle.Bold);
  item.ForeColor=Color.WhiteSmoke;
  if(item is Label label)label.TextAlign=ContentAlignment.MiddleCenter;
  if(item is Button b){b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;b.BackColor=card;b.Cursor=Cursors.Hand;}
  host.Controls.Add(item);return item;
 }
 Button ActionButton(string title,int x,int y,int w,Action action){
  var b=Put(this,new Button(),title,x,y,w,42);b.Click+=(_,_)=>action();return b;
 }
 public PanelForm(bool testMode=false){
  this.testMode=testMode;
  using var iconStream=typeof(Farm).Assembly.GetManifestResourceStream("FarmMate.FarmMate.ico");
  Icon=new Icon(iconStream);
  tray.Icon=Icon;
  BackColor=ink;ClientSize=new Size(404,648);
  FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
  bool first=!File.Exists(file);

  if (!first && !testMode) try
  {
   f = Farm.Load(File.ReadAllText(file), DateTime.UtcNow, out bool migrated);
   if (migrated) Save();
  }
  catch{f=new();first=true;MessageBox.Show("تنظیمات خوانده نشد. مقادیر اولیه بارگذاری شدند.\nCould not load settings. Defaults were restored.");}
  CreateTableSelector();
  status=Put(this,new Label(),"",12,93,380,30);
  time=Put(this,new Label(),"",12,123,380,64,36);
  harvest=ActionButton("",22,191,360,()=>Record(selected));harvest.BackColor=mint;harvest.ForeColor=ink;
  summary=Put(this,new Label(),"",10,238,384,32);
  using var stream=typeof(Farm).Assembly.GetManifestResourceStream("FarmMate.modules.png");
  using var source=new Bitmap(stream);
  for(int i=0;i<3;i++){
   int index=i;
   var tile=tiles[i]=Put(this,new Button(),"",22+i*122,274,116,132,10);
   using var crop=source.Clone(new Rectangle(1+i*130,0,122,121),source.PixelFormat);
   tile.Image=new Bitmap(crop,84,84);tile.TextImageRelation=TextImageRelation.ImageAboveText;
   tile.FlatAppearance.BorderSize=2;
   tile.Click += (_, _) =>
   {
    var now = DateTime.UtcNow;
    FinishPendingReset(now);
    f.ToggleModule(selected, index, now);
    Save();
    RefreshView();
   };
  }
  growthSettings=ActionButton("",22,421,174,Settings);
  adjustTime=ActionButton("",208,421,174,Adjust);
  floating=Put(this,new CheckBox{Checked=f.Floating},"",22,468,360,36);
  floating.CheckedChanged+=(_,_)=>{f.Floating=floating.Checked;Save();RefreshView();};
  shortcut=Put(this,new Label(),"",6,502,392,34,10);
  updates=ActionButton("",22,545,360,ShowUpdates);
  aboutButton=ActionButton("",22,593,248,ShowAbout);
  languageButton=ActionButton("",282,593,100,()=>{
   f.English=!f.English;
   Save();
   ApplyLanguage();
  });
  shortcutBadge = Put(bar, new Label(), "", 0, GripHeight + CountdownHeight, FloatingWidth, ShortcutHeight, 8);
  shortcutBadge.RightToLeft = RightToLeft.No;
  shortcutBadge.ForeColor = Color.Gainsboro;
  resetTrack = Put(bar, new Panel { BackColor = card }, "", 0, FloatingHeight - ProgressHeight, FloatingWidth, ProgressHeight);
  resetFill = new Panel { BackColor = mint, Height = resetTrack.Height };
  resetTrack.Controls.Add(resetFill);
  bar.ClientSize = new Size(FloatingWidth, FloatingHeight);
  dragGrip = Put(bar, new Label
  {
   BackColor = card,
   ForeColor = mint,
   Cursor = Cursors.SizeAll,
   AccessibleRole = AccessibleRole.Grip
  }, "", 0, 0, FloatingWidth, GripHeight);
  dragGrip.Paint += DrawDragGrip;
  dragGrip.MouseDown += BeginBarDrag;
  dragGrip.MouseMove += MoveBarWithPointer;
  dragGrip.MouseUp += (_, e) =>
  {
   if (e.Button == MouseButtons.Left && dragGrip.Capture)
    dragGrip.Capture = false;
  };
  dragGrip.MouseCaptureChanged += (_, _) =>
  {
   if (!dragGrip.Capture)
    FinishBarDrag();
  };
  resetTrack.Click += (_, _) => CancelReset();
  resetFill.Click += (_, _) => CancelReset();
  if (f.X is int savedX && f.Y is int savedY)
  {
   var savedLocation = new Point(savedX, savedY);
   bar.Location = ClampBarLocation(savedLocation, Screen.FromRectangle(new Rectangle(savedLocation, bar.Size)).WorkingArea);
  }
  else
  {
   var workArea = Screen.FromPoint(MousePosition).WorkingArea;
   bar.Location = ClampBarLocation(new Point(workArea.Right - bar.Width - 12, workArea.Top + 96), workArea);
  }
  menu = new ContextMenuStrip();
  tray.ContextMenuStrip = menu;

  shortcutBadge.ContextMenuStrip = menu;
  dragGrip.ContextMenuStrip = menu;
  bar.ContextMenuStrip = menu;
  openItem = AddMenuItem(Open);
  harvestItem = AddMenuItem(()=>Record(f.Ordered().First()));
  overlayItem = AddMenuItem(() => floating.Checked = !floating.Checked);
  menu.Items.Add(new ToolStripSeparator());
  updateItem = AddMenuItem(ShowUpdates);
  aboutItem = AddMenuItem(() => { Open(); ShowAbout(); });
  exitItem = AddMenuItem(() => { quitting = true; Close(); });
  tray.MouseClick+=(_,e)=>{if(e.Button==MouseButtons.Left)Open();};tray.Visible=!testMode;
  FormClosing+=(_,e)=>{if(!testMode&&!quitting&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();}};
  FormClosed+=(_,_)=>{timer.Stop();updateTimer.Dispose();tray.Dispose();overlayTip.Dispose();bar.Dispose();compactOverlayFont.Dispose();countdownOverlayFont.Dispose();menu.Dispose();};
  Bind();ApplyLanguage();timer.Tick+=(_,_)=>RefreshView();timer.Start();RefreshView();
  if((first || firstRun) && !testMode)Open();
  StartUpdateChecks();
 }
 ToolStripMenuItem AddMenuItem(Action action)
 {
  var item = new ToolStripMenuItem();
  item.Click += (_, _) => action();
  menu.Items.Add(item);
  return item;
 }
 void ApplyLanguage()
 {
  Text = T("FarmMate  •  گلخانه", "FarmMate  •  Greenhouse");
  growthSettings.Text = T("تنظیمات رشد", "Growth settings");
  adjustTime.Text = T("اصلاح زمان", "Adjust timer");
  floating.Text = T("نمایش روی بازی", "Show floating timer");
  floating.RightToLeft = ReadingDirection;
  dragGrip.AccessibleName = T("دستگیرهٔ جابه‌جایی تایمر", "Timer drag handle");
  overlayTip.SetToolTip(dragGrip, T("برای جابه‌جایی پنل بکشید", "Drag to move the timer"));
  aboutButton.Text = T("راهنما و درباره", "Help and About");
  languageButton.Text = T("English", "فارسی");
  menu.RightToLeft = ReadingDirection;
  openItem.Text = T("پنل اصلی", "Open dashboard");
  overlayItem.Text = T("نمایش تایمر شناور", "Show floating timer");
  aboutItem.Text = aboutButton.Text;
  exitItem.Text = T("خروج", "Exit");
  RefreshUpdateLabel();
  RefreshTableSelector();
  RefreshView();
 }
 void Open(){Show();WindowState=FormWindowState.Normal;Activate();}
 void Save(){
  if(testMode)return;
  try{Directory.CreateDirectory(Path.GetDirectoryName(file));File.WriteAllText(file+".tmp",JsonSerializer.Serialize(f));File.Move(file+".tmp",file,true);}
  catch(IOException){MessageBox.Show(T("ذخیرهٔ تنظیمات انجام نشد.", "Could not save settings."));}
 }
 void Bind()
 {
  if (registered)
   UnregisterHotKey(Handle, HotkeyId);

  uint modifiers = Alt | NoRepeat;
  if (f.ControlModifier)
   modifiers |= ControlModifier;

  registered = f.Key != 0 && RegisterHotKey(Handle, HotkeyId, modifiers, f.Key);
 }
 string HotkeyChord => (f.ControlModifier ? "Ctrl + Alt + " : "Alt + ") + (Keys)f.Key;
 void RefreshHotkeyLabel()
 {
  string chord = HotkeyChord;
  shortcut.Text = f.Key == 0 ? T("میان‌بر خاموش است", "Shortcut disabled") : registered
   ? $"{chord}   •   {T("ثبت برداشت", "Log harvest")}"
   : T($"ثبت نشد ({chord})؛ کلید دیگری انتخاب کنید", $"{chord} unavailable. Choose another shortcut.");
 }
 protected override void WndProc(ref Message message)
 {
  if (message.Msg == HotkeyMessage && message.WParam.ToInt64() == HotkeyId)
  {
   if (registered && Enabled && !resetAt.HasValue)
    Record(f.Ordered().First());
   return;
  }

  base.WndProc(ref message);
 }
 void Record(GrowTable table)
 {
  if (pendingTable != null) { CancelReset(); return; }
  if (selected != table) tableSelector.SelectedIndex = f.Tables.IndexOf(table);
  pendingTable = table;
  resetAt = DateTime.UtcNow + ResetDelay;
  RefreshView();
 }

 void CancelReset()
 {
  pendingTable = null;
  resetAt = null;
  RefreshView();
 }

 void FinishPendingReset(DateTime now)
 {
  if (resetAt is not DateTime deadline || now < deadline)
   return;

  resetAt = null;
  pendingTable.End = deadline.AddSeconds(f.Duration(pendingTable));
  pendingTable = null;
  Save();
 }

 void RefreshView(){
  var now = DateTime.UtcNow;
  FinishPendingReset(now);
  int left = selected.Left(now);
  bool pending = resetAt.HasValue;
  status.Text = left < 0
   ? T("بعد از برداشت آخرین گل، تایمر را شروع کنید", "Start the timer after harvesting the last plant")
   : left == 0
    ? T("آمادهٔ برداشت", "Ready to harvest")
    : $"{T("برداشت بعدی", "Next harvest")}   {selected.End.Value.ToLocalTime():HH:mm:ss}";
  time.Text = left < 0 ? Clock(f.Duration(selected)) : Clock(left);
  time.ForeColor = left > 0 && left <= 60 ? Color.Gold : mint;
  harvest.Text = pending ? T("برای لغو ریست تایمر کلیک کنید", "Click to cancel timer reset") : T("برداشت کردم", "Log harvest");
  var next = f.Ordered().First();
  harvestItem.Text = harvest.Text + (f.Tables.Count > 1 ? " • " + TableTitle(pendingTable ?? next) : "");
  tableSelector.Enabled = editTable.Enabled = adjustTime.Enabled = !pending;
  addTable.Enabled = !pending && f.Tables.Count < 12;
  if (pending) status.Text = TableTitle(pendingTable);
  if (f.Tables.Count > 1 && !pending)
   status.Text = TableTitle(selected) + "  •  " + (left < 0 ? T("شروع نشده", "Not started") : status.Text);
  overlayItem.Checked = f.Floating;
  var percent = T("٪", "%");
  summary.Text = $"{T("دورهٔ بعد", "Next cycle")}   {Clock(f.Duration(selected))}     •     {T("کاهش زمان", "Time reduction")}   {f.Reduction(selected)}{percent}";
  for(int i=0;i<3;i++){
   tiles[i].Text=(selected.Enabled[i]?"✓ ":"")+ModuleName(i)+" "+f.Rates[i]+percent;
   tiles[i].FlatAppearance.BorderColor=selected.Enabled[i]?mint:card;
  }
  RefreshHotkeyLabel();
  int nextLeft = next.Left(now);
  tray.Text = "FarmMate  " + TableTitle(next) + "  " + (nextLeft < 0 ? T("شروع نشده", "Not started")
   : nextLeft == 0 ? T("آمادهٔ برداشت", "Ready") : Clock(nextLeft));
  RefreshOverlay(now);
 }
 static void DrawDragGrip(object sender, PaintEventArgs e)
 {
  var grip = (Label)sender;
  var graphics = e.Graphics;
  graphics.TranslateTransform(grip.Width / 2f, grip.Height / 2f);
  graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
  using var pen = new Pen(grip.ForeColor, 1.5f);
  for (int direction = 0; direction < 4; direction++)
  {
   graphics.DrawLine(pen, 0, 0, 0, -8);
   graphics.DrawLines(pen, [new Point(-3, -5), new Point(0, -8), new Point(3, -5)]);
   graphics.RotateTransform(90);
  }
 }

 void BeginBarDrag(object sender, MouseEventArgs e)
 {
  if (e.Button != MouseButtons.Left)
   return;

  dragStart = bar.Location;
  dragOffset = new Point(MousePosition.X - dragStart.X, MousePosition.Y - dragStart.Y);
  dragGrip.Capture = true;
 }

 void MoveBarWithPointer(object sender, MouseEventArgs e)
 {
  if (!dragGrip.Capture || dragOffset is not Point offset)
   return;

  var pointer = MousePosition;
  var desired = new Point(pointer.X - offset.X, pointer.Y - offset.Y);
  bar.Location = ClampBarLocation(desired, Screen.FromPoint(pointer).WorkingArea);
 }

 Point ClampBarLocation(Point desired, Rectangle workArea)
 {
  return new Point(
   Math.Clamp(desired.X, workArea.Left, Math.Max(workArea.Left, workArea.Right - bar.Width)),
   Math.Clamp(desired.Y, workArea.Top, Math.Max(workArea.Top, workArea.Bottom - bar.Height)));
 }

 void FinishBarDrag()
 {
  if (!dragOffset.HasValue)
   return;

  dragOffset = null;
  if (bar.Location == dragStart)
   return;

  f.X = bar.Left;
  f.Y = bar.Top;
  Save();
 }

 Form Dialog(string title,int height){
  bar.Hide();
  var d=new Form{Text=title,ClientSize=new Size(340,height),BackColor=ink,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false};
  var ok=Put(d,new Button(),T("ذخیره", "Save"),20,height-56,300,40);
  ok.DialogResult=DialogResult.OK;d.AcceptButton=ok;return d;
 }
 NumericUpDown Field(Form d,string name,int row,int value,int max,int min=0){
  int y=16+row*44;
  Put(d,new Label(),name,145,y,178,30);
  var n=Put(d,new NumericUpDown{Minimum=min,Maximum=max,BackColor=card},"",20,y,110,32);
  n.Value=Math.Clamp(value,min,max);return n;
 }
 void Settings(){
  using var d=Dialog(T("تنظیمات دورهٔ بعد", "Next cycle settings"),350);
  var minutes=Field(d,T("زمان پایه (دقیقه)", "Base time (minutes)"),0,f.Minutes,1440,1);
  var rates=Enumerable.Range(0,3).Select(i=>Field(d,ModuleName(i)+T(" (درصد)", " (%)"),i+1,f.Rates[i],100)).ToArray();
  Put(d,new Label(),T("میان‌بر برداشت", "Harvest shortcut"),145,192,178,30);
  var keys=Put(d,new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,BackColor=card},"",20,192,110,32);
  keys.Items.Add(T("خاموش", "Off"));for(int i=65;i<=90;i++)keys.Items.Add("Alt + "+(char)i);
  keys.SelectedIndex = f.Key is >= 65 and <= 90 ? f.Key - 64 : 0;
  var ctrl = Put(d, new CheckBox { Checked = f.ControlModifier, RightToLeft = ReadingDirection },
   T("همراه با Ctrl", "Include Ctrl"), 146, 226, 176, 32);
  while (true)
  {
   if (d.ShowDialog(this) != DialogResult.OK) return;
   if (rates.Sum(n => n.Value) <= 100) break;
   MessageBox.Show(d, T("مجموع درصدهای کاهش زمان نباید بیشتر از ۱۰۰ باشد.",
    "The total time reduction cannot exceed 100%."));
   d.DialogResult = DialogResult.None;
  }
  var now = DateTime.UtcNow;
  FinishPendingReset(now);
  f.SetGrowth((int)minutes.Value, rates.Select(n => (int)n.Value).ToArray(), now);
  f.Key=keys.SelectedIndex==0?0:64+keys.SelectedIndex;f.ControlModifier=ctrl.Checked;Bind();Save();RefreshView();
 }
 void Adjust(){
  using var d=Dialog(T("زمان باقی‌مانده", "Time remaining"),170);
  int left=selected.Left(DateTime.UtcNow);if(left<0)left=f.Duration(selected);
  var m=Field(d,T("دقیقه", "Minutes"),0,left/60,1440);var s=Field(d,T("ثانیه", "Seconds"),1,left%60,59);
  if(d.ShowDialog(this)!=DialogResult.OK)return;
  selected.End=DateTime.UtcNow.AddSeconds((int)(60*m.Value+s.Value));Save();RefreshView();
 }
 static bool firstRun;
 [STAThread] static void Main(string[] args){
  Velopack.VelopackApp.Build().SetAutoApplyOnStartup(false).OnFirstRun(_ => firstRun = true).Run();
  ApplicationConfiguration.Initialize();
  if(args.Contains("--test")){
   var model=new Farm();var now=DateTime.UtcNow;
   var firstTable = model.Tables[0];
   if(model.Duration(firstTable)!=1800)throw new Exception();
   firstTable.Enabled=[false,false,false];if(model.Duration(firstTable)!=3600)throw new Exception();
   firstTable.End=now.AddMinutes(1);if(firstTable.Left(now)!=60||firstTable.Left(now.AddHours(1))!=0)throw new Exception();
   firstTable.End = now.AddMinutes(30);
   var untouched = new GrowTable { End = now.AddMinutes(10) };
   model.Tables.Add(untouched);
   model.ToggleModule(firstTable, 0, now);
   model.ToggleModule(firstTable, 1, now);
   model.ToggleModule(firstTable, 2, now);
   if (firstTable.Left(now) != 900 || untouched.End != now.AddMinutes(10))
    throw new Exception("Module changes must preserve progress and affect only the selected table.");
   model.SetGrowth(30, [12, 14, 24], now);
   if (firstTable.Left(now) != 450 || untouched.Left(now) != 300)
    throw new Exception("Shared growth settings must update both timers.");
   model.ToggleModule(firstTable, 0, now.AddHours(1));
   if (firstTable.End != now.AddSeconds(450)) throw new Exception("A ready table must stay ready.");
   using var test = new PanelForm(true);
   test.f.Floating = false;
   if (test.bar.Width > 112 || test.dragGrip.Bottom != test.rows[test.selected].Timer.Top)
    throw new Exception("The overlay should stack its controls in a narrow vertical panel.");
   var workArea = new Rectangle(-1600, 0, 1600, 900);
   var edge = test.ClampBarLocation(new Point(0, 920), workArea);
   if (edge != new Point(workArea.Right - test.bar.Width, workArea.Bottom - test.bar.Height))
    throw new Exception("Floating timer must remain within the monitor work area.");
   test.dragStart = test.bar.Location;
   test.dragOffset = Point.Empty;
   test.bar.Location = edge;
   test.FinishBarDrag();
   if (test.f.X != edge.X || test.f.Y != edge.Y)
    throw new Exception("Releasing the drag did not save the floating timer position.");
   var legacy = Farm.Load("{\"Enabled\":[false,true,false],\"End\":\"2026-01-01T00:00:00Z\"}", now, out _);
   if (legacy.Tables[0].Enabled[0] || !legacy.Tables[0].End.HasValue) throw new Exception("Migration failed.");
   var previous = Farm.Load(JsonSerializer.Serialize(new { End = now.AddMinutes(20) }), now, out bool migrated);
   var reloaded = Farm.Load(JsonSerializer.Serialize(previous), now, out bool again);
   if (!migrated || again || reloaded.Tables[0].Left(now) != 900)
    throw new Exception("The old timer must be converted once, preserving progress.");
   test.selected.End = now.AddMinutes(2);
   var other = new GrowTable { End = now.AddMinutes(4), Enabled = [false, false, false] };
   test.f.Tables.Add(other);
   test.RefreshTableSelector();
   // Exercise the window message handler while the timer is already running.
   test.f.Key = (int)Keys.F10;
   test.f.ControlModifier = true;
   test.Bind();
   if (!test.registered) throw new Exception("Windows rejected the test hotkey.");
   var hotkey = Message.Create(test.Handle, HotkeyMessage, (IntPtr)HotkeyId, IntPtr.Zero);
   DateTime? originalDeadline = test.selected.End;
   test.WndProc(ref hotkey);
   DateTime? confirmationDeadline = test.resetAt;
   if (confirmationDeadline is null || test.selected.End != originalDeadline)
    throw new Exception("The hotkey should queue the reset without changing the timer.");
   test.WndProc(ref hotkey);
   test.FinishPendingReset(confirmationDeadline.Value.AddMilliseconds(-1));
   if (test.resetAt != confirmationDeadline || test.selected.End != originalDeadline)
    throw new Exception("The timer reset before the confirmation deadline.");
   test.CancelReset();
   test.FinishPendingReset(confirmationDeadline.Value);
   if (test.resetAt != null || test.selected.End != originalDeadline)
    throw new Exception("Cancellation did not preserve the previous deadline.");
   test.WndProc(ref hotkey);
   var commitAt = test.resetAt ?? throw new Exception("No reset was queued.");
   test.FinishPendingReset(commitAt);
   if (test.resetAt != null || test.selected.End != commitAt.AddSeconds(1800))
    throw new Exception("The timer did not restart after the confirmation delay.");
   test.RefreshView();
   if (test.f.Ordered().First() != other || test.rows[other].Timer.Top >= test.rows[test.selected].Timer.Top)
    throw new Exception("The closest harvest must appear first.");
   test.WndProc(ref hotkey);
   if (test.pendingTable != other) throw new Exception("The hotkey targeted the wrong table.");
   test.CancelReset();
   test.Record(other);
   var pendingDeadline = test.resetAt ?? throw new Exception("Missing reset deadline.");
   test.f.ToggleModule(other, 2, DateTime.UtcNow);
   test.FinishPendingReset(pendingDeadline);
   if (other.End != pendingDeadline.AddSeconds(2736))
    throw new Exception("Reset must use the current module settings.");
   test.f.ToggleModule(other, 2, pendingDeadline);
   var restored = Farm.Load(JsonSerializer.Serialize(test.f), now, out _);
   if (restored.Tables.Count != 2 || restored.Duration(restored.Tables[1]) != 3600 ||
       restored.Tables[0].End != test.f.Tables[0].End) throw new Exception("Table persistence failed.");
   using var about = test.CreateAbout();
   if (about.Icon == null) throw new Exception("Application icon is missing.");
   if (test.f.English || !about.RightToLeftLayout || test.rows[test.selected].Timer.ContextMenuStrip != test.tray.ContextMenuStrip)
    throw new Exception("Default language or floating timer menu is incorrect.");
   test.f.English = true;
   test.ApplyLanguage();
   using var englishAbout = test.CreateAbout();
   if (englishAbout.RightToLeftLayout || test.openItem.Text != "Open dashboard" || englishAbout.Text != "FarmMate Help and About")
    throw new Exception("English translations did not apply.");
   test.Close();
   return;
  }
  using var mutex=new Mutex(true,"Local\\FarmMateRobRun",out bool created);
  if(!created){MessageBox.Show("برنامه باز است. روی آیکون FarmMate کنار ساعت کلیک کنید.\nFarmMate is already running. Click its tray icon to open it.");return;}
  using var form=new PanelForm();
  form.FormClosed+=(_,_)=>Application.ExitThread(); Application.Run();
 }
}
