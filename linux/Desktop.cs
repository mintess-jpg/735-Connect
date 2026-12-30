using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace ChanganApp
{
    public sealed class Desktop : Application
    {
        [STAThread] public static int Main(string[] args)
        {
#if DEBUG
            if(args.Length>0 && args[0]=="--test")return Checks.Run(args).GetAwaiter().GetResult();
#endif
            return AppBuilder.Configure<Desktop>().UsePlatformDetect().StartWithClassicDesktopLifetime(args);
        }
        public override void Initialize(){Styles.Add(new FluentTheme());}
        public override void OnFrameworkInitializationCompleted()
        {
            var life=(IClassicDesktopStyleApplicationLifetime)ApplicationLifetime;
            var window=new MainView();
            life.MainWindow=window;
            if(life.Args.Contains("--smoke"))window.Opened+=async(s,e)=>{
                try{await window.Smoke();life.Shutdown(0);}
                catch(Exception ex){Console.Error.WriteLine(ex);life.Shutdown(1);}
            };
            base.OnFrameworkInitializationCompleted();
        }
    }

    public sealed partial class MainView : Window
    {
        readonly Options config=Options.Load();
        readonly Device dev=new Device();
        readonly List<string> queue=new List<string>();
        List<InstalledApp> packages=new List<InstalledApp>();
        readonly Dictionary<string,Bitmap> images=new Dictionary<string,Bitmap>();
        readonly string[] colors={"Mint","Ember","Rose","Gold"};
        readonly string[] methods={"SignModeAsk","SignedStd","Std","SignedAlt","Alt"};
        readonly string[] tabs={"TabInstall","TabSigner","TabApps","TabTools","TabSettings","Overview","Market"};
        string serial,model,version,signFile="",journal="",query="";
        int tab=5,mode,sort;
        bool grant=true,replace=true,system,busy;
        string[] devices=new string[0];
        Grid layout;
        TextBox console;
        ListBox appList;
        IBrush accent,bg,paper,ink,muted,rule,onAccent;
        string T(string k){return Localization.T(config.Lang,k);}
        string F(string k,params object[] data){return string.Format(T(k),data);}
        static IBrush ColorOf(string x){return Brush.Parse(x);}
        string lastArt;
        Bitmap Picture(string name){
            if(!images.ContainsKey(name)){
                var image=new Bitmap(Path.Combine(AppContext.BaseDirectory,name));
                if(name.StartsWith("assets/trace")){
                    var size=image.PixelSize;
                    int stride=size.Width*4;
                    var pixels=new byte[stride*size.Height];
                    var pin=System.Runtime.InteropServices.GCHandle.Alloc(pixels,System.Runtime.InteropServices.GCHandleType.Pinned);
                    try{
                        image.CopyPixels(new PixelRect(size),pin.AddrOfPinnedObject(),pixels.Length,stride);
                        PixelSketch.Render(pixels,size.Width,size.Height,255,255,255);
                        var stepped=new Bitmap(Avalonia.Platform.PixelFormat.Bgra8888,Avalonia.Platform.AlphaFormat.Unpremul,
                            pin.AddrOfPinnedObject(),size,new Vector(96,96),stride);
                        image.Dispose();image=stepped;
                    }finally{pin.Free();}
                }
                if(images.Count>=6){
                    string stale=images.Keys.First(k=>k.StartsWith("assets/trace") && k!=lastArt);
                    var old=images[stale];images.Remove(stale);
                    Avalonia.Threading.Dispatcher.UIThread.Post(()=>old.Dispose(),Avalonia.Threading.DispatcherPriority.Background);
                }
                images[name]=image;
            }
            if(name.StartsWith("assets/trace"))lastArt=name;
            return images[name];
        }
        public MainView(){
            Title="735 Connect";
            journal=T("InstallReadyLog")+"\n";
            Width=1330;Height=888;MinWidth=840;MinHeight=620;
            WindowStartupLocation=WindowStartupLocation.CenterScreen;
            Icon=new WindowIcon(Path.Combine(AppContext.BaseDirectory,"logo.png"));
            FontFamily=new FontFamily("avares://Changan735/fonts#Geist, DejaVu Sans");
            mode=Math.Clamp(config.Mode,0,4);dev.T=T;dev.Log=Log;dev.Password=config.Password;
            Draw();
            KeyDown+=(s,e)=>{
                if(Content!=layout)return;
                if(!busy && e.KeyModifiers==KeyModifiers.Control && e.Key==Key.K){e.Handled=true;FindTab();return;}
                int k=(int)e.Key-(int)Key.D1;
                if(!busy && e.KeyModifiers==KeyModifiers.Control && k>=0 && k<5){tab=k;Draw();e.Handled=true;}
            };
            Opened+=async(s,e)=>{
                if(Environment.GetCommandLineArgs().Contains("--smoke"))return;
                if(config.Intro)await Intro();
                await Execute(Refresh);
                await StartupUpdates();
            };
            Closing+=(s,e)=>{if(busy||starting)e.Cancel=true;};
            Closed+=(s,e)=>{foreach(var image in images.Values)image.Dispose();};
        }
        TextBlock Label(string text,double size=13,IBrush color=null,bool bold=false){
            return new TextBlock{Text=text,FontSize=size,Foreground=color??ink,FontWeight=bold?FontWeight.SemiBold:FontWeight.Normal,
                TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center};
        }
        StackPanel Stack(params Control[] content){
            var stack=new StackPanel{Spacing=10};
            foreach(var item in content)stack.Children.Add(item);
            return stack;
        }
        WrapPanel Row(params Control[] children){
            var row=new WrapPanel();
            foreach(var item in children){item.Margin=new Thickness(0,0,8,8);row.Children.Add(item);}
            return row;
        }
        Border Card(Control c){
            return new Border{Background=paper,BorderThickness=new Thickness(1),BorderBrush=rule,CornerRadius=new CornerRadius(17),Padding=new Thickness(15),Child=c};
        }
        Button Btn(string title,Func<Task> fn,bool primary=false){
            var b=new Button{Content=title,Background=primary?accent:bg,Foreground=primary?onAccent:ink,
                FontWeight=FontWeight.SemiBold,FontSize=13,MinHeight=40,Padding=new Thickness(13,6),CornerRadius=new CornerRadius(10),
                BorderBrush=primary?accent:rule,BorderThickness=new Thickness(1),HorizontalContentAlignment=HorizontalAlignment.Center};
            b.Click+=async(s,e)=>await Execute(fn);
            return b;
        }
        Button Click(string title,Action action,bool primary=false){
            return Btn(title,()=>{action();return Task.CompletedTask;},primary);
        }
        ComboBox Select(string[] options,int selected,Action<int> set){
            var c=new ComboBox{ItemsSource=options,SelectedIndex=selected,HorizontalAlignment=HorizontalAlignment.Stretch,MinHeight=34};
            c.SelectionChanged+=(s,e)=>{if(c.SelectedIndex>=0)set(c.SelectedIndex);};
            return c;
        }
        CheckBox Tick(string label,bool value,Action<bool> set){
            var c=new CheckBox{Content=label,IsChecked=value,FontSize=13};
            c.Click+=(s,e)=>set(c.IsChecked==true);
            return c;
        }
        static void Put(Grid grid,Control item,int row,int col=0,int span=1){
            Grid.SetRow(item,row);Grid.SetColumn(item,col);Grid.SetColumnSpan(item,span);grid.Children.Add(item);
        }
        async Task Execute(Func<Task> fn){
            if(busy)return;
            busy=true;layout.IsEnabled=false;
            try{await fn();}
            catch(Exception ex){Log(T("TagError")+" · "+ex.Message);}
            finally{busy=false;layout.IsEnabled=true;}
        }
        void Log(string line){
            if(line.Contains(T("TagError")))SetTerminal(true);
            if(!string.IsNullOrEmpty(config.Password))line=line.Replace(config.Password,"***");
            journal+=DateTime.Now.ToString("HH:mm:ss")+"   "+line+"\n";
            if(journal.Length>120000)journal=journal.Substring(journal.Length-120000);
            console.Text=journal;console.CaretIndex=journal.Length;
        }
        Button terminalButton;
        bool terminalOpen;
        void SetTerminal(bool open){
            terminalOpen=open;
            if(terminalButton==null)return;
            console.IsVisible=open;
            console.Height=86;
            var hint=open?MarketText("Terminalı yığ","Collapse terminal","Свернуть терминал"):MarketText("Terminalı aç","Expand terminal","Развернуть терминал");
            ToolTip.SetTip(terminalButton,hint);
            Avalonia.Automation.AutomationProperties.SetName(terminalButton,hint);
            terminalButton.Content=new Avalonia.Controls.Shapes.Path{
                Width=16,Height=14,Stroke=accent,StrokeThickness=1.8,StrokeLineCap=PenLineCap.Round,StrokeJoin=PenLineJoin.Round,
                Data=Geometry.Parse(open?"M2,4 L8,10 L14,4":"M2,10 L8,4 L14,10")};
            if(open)console.CaretIndex=journal.Length;
        }
        void Hint(Control button,string message){
            ToolTip.SetShowOnDisabled(button,true);
            if(!button.IsEnabled)ToolTip.SetTip(button,message);
        }
        string GuideTitle(){return MarketText("USB təlimatı","USB guide","Инструкция USB");}
        string SignedInstall(){return MarketText("Changan imzası ilə quraşdır","Install with Changan signing","Установить с подписью Changan");}
        Border Badge(string text){
            return new Border{CornerRadius=new CornerRadius(9),Padding=new Thickness(10,6),
                Background=new SolidColorBrush(((ISolidColorBrush)accent).Color,.13),Child=Label(text,14,accent,true)};
        }
        bool demo;
        int lastTab=-1;
        async void FindTab(){
            string title=config.Lang=="az"?"Bölmə axtar":config.Lang=="ru"?"Поиск раздела":"Find a section";
            var dialog=new Window{Title=title,Width=472,Height=498,CanResize=false,ShowInTaskbar=false,
                SystemDecorations=SystemDecorations.None,Background=Brushes.Transparent,
                TransparencyLevelHint=new[]{WindowTransparencyLevel.Transparent},WindowStartupLocation=WindowStartupLocation.CenterOwner};
            var box=new TextBox{Watermark=title,MinHeight=44,CornerRadius=new CornerRadius(10),Background=bg,Foreground=ink};
            var header=new Grid{ColumnDefinitions=new ColumnDefinitions("Auto,*,Auto,Auto"),Height=36};
            Put(header,new Image{Source=Picture("assets/mark.png"),Width=81,Height=27,Margin=new Thickness(4,0,14,0)},0);
            Put(header,Label(title,18,ink,true),0,1);Put(header,Label( "Ctrl+K    ",12,muted),0,2);
            var close=new Button{Content="×",CornerRadius=new CornerRadius(10),Background=bg,Foreground=ink,FontSize=19,Width=34,Height=34,HorizontalContentAlignment=HorizontalAlignment.Center};
            close.Click+=delegate{dialog.Close();};Put(header,close,0,3);
            header.PointerPressed+=(s,e)=>{if(e.GetCurrentPoint(header).Properties.IsLeftButtonPressed)dialog.BeginMoveDrag(e);};
            var rows=new StackPanel{Spacing=6};
            var panel=Stack(header,box,rows);panel.Spacing=12;
            dialog.Content=new Border{Background=paper,BorderBrush=rule,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(22),Padding=new Thickness(16),Child=panel};
            var matches=new List<int>();
            int cursor=0;
            Action paint=delegate{
                for(int j=0;j<matches.Count;j++){
                    var row=(Button)rows.Children[j];
                    row.Background=j==cursor?new SolidColorBrush(((ISolidColorBrush)accent).Color,.15):bg;
                    row.BorderBrush=j==cursor?accent:rule;
                }
            };
            Action<int> go=i=>{dialog.Close();tab=i;Draw();};
            Action filter=delegate{
                cursor=0;matches.Clear();rows.Children.Clear();
                foreach(int i in new[]{5,0,6,1,2,3,4}){
                    if(T(tabs[i]).IndexOf((box.Text??"").Trim(),StringComparison.CurrentCultureIgnoreCase)<0)continue;
                    matches.Add(i);
                    var content=new Grid{ColumnDefinitions=new ColumnDefinitions("Auto,*,Auto")};
                    Put(content,Glyph(i,accent),0);Put(content,Label("    "+T(tabs[i]),14),0,1);
                    Put(content,Label(i<5?"Ctrl+"+(i+1):"→",12,muted),0,2);
                    var b=new Button{Content=content,Height=42,CornerRadius=new CornerRadius(10),BorderThickness=new Thickness(1),
                        HorizontalAlignment=HorizontalAlignment.Stretch,HorizontalContentAlignment=HorizontalAlignment.Stretch};
                    b.Click+=delegate{go(i);};rows.Children.Add(b);
                }
                if(matches.Count==0)rows.Children.Add(Label(config.Lang=="az"?"Bölmə tapılmadı":config.Lang=="ru"?"Раздел не найден":"No matching sections",14,muted));
                paint();
            };
            box.TextChanged+=delegate{filter();};filter();
            dialog.KeyDown+=(s,e)=>{
                if(e.Key==Key.Escape)dialog.Close();
                else if(matches.Count>0 && e.Key==Key.Enter && box.IsFocused)go(matches[cursor]);
                else if(matches.Count>0 && (e.Key==Key.Down||e.Key==Key.Up)){
                    cursor=Math.Clamp(cursor+(e.Key==Key.Down?1:-1),0,matches.Count-1);paint();box.Focus();
                }else return;
                e.Handled=true;
            };
            dialog.Opened+=delegate{box.Focus();};
            await dialog.ShowDialog(this);
        }
        async Task ImportAppearance(){
            var files=await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions{
                FileTypeFilter=new[]{new FilePickerFileType("JSON"){Patterns=new[]{"*.json"}}}});
            if(files.Count==0)return;
            string raw=File.ReadAllText(files[0].TryGetLocalPath());
            using(var doc=System.Text.Json.JsonDocument.Parse(raw)){
                doc.RootElement.GetProperty("Lang");
                var old=System.Text.Json.JsonSerializer.Deserialize<Options>(raw);
                config.Light=old.Light;config.Oled=old.Oled;config.Accent=old.Accent??"Mint";
                config.Vehicle=old.Vehicle??"";config.Intro=old.Intro;config.Save();Draw();
            }
        }
        Control Glyph(int index,IBrush stroke){
            return new Avalonia.Controls.Shapes.Path{Data=Geometry.Parse(DeviceProfile.LineIcons[index]),Width=17,Height=17,
                Stretch=Stretch.Uniform,Stroke=stroke,StrokeThickness=1.6,VerticalAlignment=VerticalAlignment.Center};
        }
        StackPanel IconLabel(int index,string text,IBrush color){
            var line=new StackPanel{Orientation=Orientation.Horizontal,Spacing=14};
            line.Children.Add(Glyph(index,index>=7?accent:color));line.Children.Add(Label(text,14,color));return line;
        }
        void Draw(){
            bool light=config.Light;
            RequestedThemeVariant=light?ThemeVariant.Light:ThemeVariant.Dark;
            int ci=Math.Max(0,Array.IndexOf(colors,config.Accent));
            accent=ColorOf((light?new[]{"#00674F","#A6400E","#A2244B","#815700"}:new[]{"#66E7BF","#F08A3C","#FF96AB","#F4C559"})[ci]);
            bg=ColorOf(light?"#F4F0E8":"#101113");paper=ColorOf(light?"#FFFDF8":"#1A1C1F");
            ink=ColorOf(light?"#17140F":"#F6F7F9");muted=ColorOf(light?"#574F40":"#BAC0C8");
            rule=ColorOf(light?"#D8CFBE":"#303236");onAccent=ColorOf(light?"#FFFFFF":"#15110C");
            if(!light && config.Oled){bg=ColorOf("#000000");paper=ColorOf("#0B0B0B");}
            if(Regex.IsMatch(config.Accent??"","^#[0-9A-Fa-f]{6}$")){
                var c=Color.Parse(config.Accent);accent=ColorOf(config.Accent);
                onAccent=ColorOf(c.R*299+c.G*587+c.B*114>145000?"#000000":"#FFFFFF");
            }
            Background=bg;Foreground=ink;
            Resources["SystemAccentColor"]=((ISolidColorBrush)accent).Color;
            Resources["CheckBoxCheckBackgroundFillChecked"]=accent;
            Resources["CheckBoxCheckBackgroundStrokeChecked"]=accent;
            Resources["CheckBoxCheckGlyphForegroundChecked"]=onAccent;
            Resources["ControlCornerRadius"]=new CornerRadius(10);
            var chrome=light?paper:ColorOf(config.Oled?"#000000":"#17181B");
            layout=new Grid{RowDefinitions=new RowDefinitions("72,0,*,Auto"),ColumnDefinitions=new ColumnDefinitions(Width>=1240?"242,0,*":"218,0,*"),Background=bg,IsEnabled=!busy};
            var brand=new StackPanel{Orientation=Orientation.Horizontal,Spacing=14,Margin=new Thickness(24,0,0,0),VerticalAlignment=VerticalAlignment.Center};
            brand.Children.Add(new Image{Source=Picture("assets/mark.png"),Width=81,Height=27});
            brand.Children.Add(Label(T("HeaderName"),19,ink,true));brand.Children.Add(Label("v2.3.0 β4",11,muted));
            var bar=new Grid{ColumnDefinitions=new ColumnDefinitions("*,Auto,Auto")};
            Put(bar,brand,0);
            var search=Click("",FindTab);
            var keyHint=Label("Ctrl+K",12,ink);keyHint.Opacity=.60;
            var searchLabel=Label("⌕    "+(config.Lang=="az"?"Axtar":config.Lang=="ru"?"Поиск":"Search"),14,ink,true);
            var searchRow=new StackPanel{Orientation=Orientation.Horizontal,Spacing=24};
            searchRow.Children.Add(searchLabel);searchRow.Children.Add(keyHint);search.Content=searchRow;
            Put(bar,search,0,1);var lang=Label("      "+config.Lang.ToUpperInvariant()+"       ",12,muted);Put(bar,lang,0,2);
            Put(layout,new Border{Child=bar,Background=chrome,BorderBrush=rule,BorderThickness=new Thickness(0,0,0,1)},0,0,3);
            var menu=new StackPanel{Margin=new Thickness(14,24,14,0)};
            var caption=Label(T("Rail"),12,muted);caption.Margin=new Thickness(14,0,0,14);menu.Children.Add(caption);
            foreach(int i in new[]{5,0,6,1,2,3,4}){
                if(i==3){
                    var system=Label(config.Lang=="az"?"SİSTEM":config.Lang=="ru"?"СИСТЕМА":"SYSTEM",12,muted);
                    system.Margin=new Thickness(14,18,0,12);menu.Children.Add(system);
                }
                int j=i;var b=Click("",()=>{tab=j;Draw();},false);b.Content=IconLabel(i,T(tabs[i]),i==tab?accent:muted);b.HorizontalContentAlignment=Avalonia.Layout.HorizontalAlignment.Left;b.HorizontalAlignment=Avalonia.Layout.HorizontalAlignment.Stretch;b.Margin=new Thickness(0,0,0,3);b.Height=47;b.FontSize=14;b.Foreground=i==tab?accent:muted;b.Background=i==tab?new SolidColorBrush(((ISolidColorBrush)accent).Color,0.14):chrome;b.BorderThickness=new Thickness(0);menu.Children.Add(b);
            }
            var rail=new Grid{RowDefinitions=new RowDefinitions("*,Auto")};Put(rail,new ScrollViewer{Content=menu},0);
            var device=UsbPanel();device.Margin=new Thickness(14,12,14,20);Put(rail,device,1);
            var edge=new Border{Child=rail,Background=chrome,BorderBrush=rule,BorderThickness=new Thickness(0,0,1,0)};
            Put(layout,edge,2,0);Grid.SetRowSpan(edge,2);
            Control body=tab>=5?Overview():tab==0?InstallView():tab==1?Signer():tab==2?Apps():tab==3?Tools():Settings();
            if(tab==0)body=Stack(Label(T("TabInstall"),27,ink,true),Card(body));
            Control page=tab==2||tab==4?body:new ScrollViewer{Content=body};
            if(tab>0&&tab<5){
                var frame=new Grid{RowDefinitions=new RowDefinitions("Auto,*")};
                var heading=Label(T(tabs[tab]),27,ink,true);heading.Margin=new Thickness(0,0,0,16);
                Put(frame,heading,0);Put(frame,Card(page),1);page=frame;
            }
            page.Margin=new Thickness(Width>=1240?36:30,24,Width>=1240?36:30,16);
            if(lastTab!=tab){
                lastTab=tab;page.Opacity=.72;
                page.Transitions=new Avalonia.Animation.Transitions{new Avalonia.Animation.DoubleTransition{
                    Property=Visual.OpacityProperty,Duration=TimeSpan.FromMilliseconds(190),
                    Easing=new Avalonia.Animation.Easings.CubicEaseOut()}};
                page.AttachedToVisualTree+=delegate{page.Opacity=1;};
            }
            Put(layout,page,2,1,2);
            console=new TextBox{IsReadOnly=true,Text=journal,AcceptsReturn=true,Background=bg,Foreground=ink,
                FontFamily=new FontFamily("avares://Changan735/fonts#Geist Mono, monospace"),FontSize=12,TextWrapping=TextWrapping.Wrap,
                BorderThickness=new Thickness(0)};
            var bottom=new Grid{RowDefinitions=new RowDefinitions("Auto,*"),ColumnDefinitions=new ColumnDefinitions("*,Auto")};
            terminalButton=Click("",()=>SetTerminal(!terminalOpen));
            terminalButton.Padding=new Thickness(10,4);
            var head=new StackPanel{Orientation=Orientation.Horizontal,Spacing=12};
            head.Children.Add(terminalButton);head.Children.Add(Label(T(tab==5?"ConsoleTitle":"TerminalHeader"),13,ink,true));
            Put(bottom,head,0);
            SetTerminal(terminalOpen);
            Put(bottom,Btn(T("CopyLogs"),async()=>await Clipboard.SetTextAsync(journal)),0,1);
            Put(bottom,console,1,0,2);var card=Card(bottom);card.Padding=new Thickness(22,10);card.Margin=new Thickness(Width>=1240?36:30,0,Width>=1240?36:30,12);card.Background=bg;
            RenderOptions.SetEdgeMode(layout,EdgeMode.Antialias);
            RenderOptions.SetTextRenderingMode(layout,TextRenderingMode.Antialias);
            Put(layout,card,3,1,2);Content=layout;
            console.CaretIndex=journal.Length;
        }
        string MarketText(string az,string en,string ru){return StoreEntry.Local(config.Lang,az,en,ru);}
        async Task FetchApp(StoreEntry entry,bool direct,TextBlock progress,bool saveOnly=false){
            SetTerminal(true);
            var serial=dev.Serial;
            string connect=MarketText("Cihazı qoş və yenidən cəhd et.","Connect the device and retry.","Подключите устройство и повторите.");
            if(direct&&string.IsNullOrEmpty(serial)){Log(connect);return;}
            string selected=null;
            if(entry.Manual&&entry.Cached==null){
                int choice=await Choose(entry.Name+" "+entry.Version,new[]{MarketText("APK seç","Select APK","Выбрать APK"),"APKMirror ↗"});
                if(choice<1)return;
                if(choice==2)System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(entry.Url){UseShellExecute=true});
                selected=(await Pick(false)).FirstOrDefault();if(selected==null)return;
            }
            Log(entry.Name+"  ·  "+entry.Source+"  ↓  SHA-256");
            var previous=progress.Text;string file;
            try{file=await Task.Run(()=>entry.Fetch(selected,p=>Dispatcher.UIThread.Invoke(()=>{progress.Text=entry.Name+"   "+p;})));}
            finally{progress.Text=previous;}
            if(saveOnly){Log(entry.Name+entry.Offline(config.Lang));return;}
            if(!direct){tab=0;Add(new[]{file});return;}
            if(serial!=dev.Serial){Log(connect);return;}
            if(await Choose(entry.Name+" "+entry.Version+"  →  "+serial,new[]{SignedInstall()})==1&&serial==dev.Serial)await InstallBatch(file);
        }
        bool onlyFit,onlyOffline;
        string marketQuery="";int marketKind;bool? marketOnline;
        Control Overview(){
            var section=Stack(Label(T(tabs[tab]),Width>=1240?31:27,ink,true));section.Spacing=16;
            if(tab==6){
                int carApi=dev.Serial==null||profile==null?0:profile.Api??0;
                string abis=carApi==0?"":profile.Abis;
                if(carApi==0)onlyFit=false;
                Func<StoreEntry,bool> showEntry=app=>(!onlyFit||app.Fits(carApi,abis))&&(!onlyOffline||app.Cached!=null);
                var cards=new System.Collections.Generic.List<Action<string,int,string>>();
                var groups=new System.Collections.Generic.List<TextBlock>();
                var search=new TextBox{MinHeight=40,VerticalContentAlignment=VerticalAlignment.Center,FontSize=14};
                var category=new ComboBox{MinHeight=40,MinWidth=150,VerticalContentAlignment=VerticalAlignment.Center};
                foreach(var name in StoreEntry.Categories(config.Lang))category.Items.Add(name);
                category.SelectedIndex=0;
                var caption=MarketText("Versiyaları yoxla","Check versions","Проверить версии");
                var result=Label("",13,muted);
                string packages="";
                Action filter=()=>{
                    foreach(var update in cards)update(search.Text??"",category.SelectedIndex,packages);
                    foreach(var group in groups)group.IsVisible=!onlyFit&&!onlyOffline&&string.IsNullOrWhiteSpace(search.Text)&&category.SelectedIndex==0;
                };
                var check=Btn(caption,async()=>{
                    var current=dev.Serial;
                    result.Text="…";result.IsVisible=true;
                    try{packages=await dev.Shell(StoreEntry.Query)??"";}
                    catch{packages="";}
                    if(current!=dev.Serial)return;
                    result.Text=packages.Contains("versionCode:")?"":MarketText("Versiyalar oxunmadı","Could not read versions","Не удалось прочитать версии");
                    filter();
                });
                var tools=new Grid{ColumnDefinitions=new ColumnDefinitions("*,Auto,Auto"),Margin=new Thickness(0,0,12,0)};
                search.Watermark=T("AppsSearch");search.CornerRadius=new CornerRadius(10);
                category.Margin=new Thickness(10,0);
                Put(tools,search,0);Put(tools,category,0,1);Put(tools,check,0,2);section.Children.Add(tools);
                search.TextChanged+=(o,e)=>filter();
                category.SelectionChanged+=(o,e)=>filter();
                check.IsEnabled=!string.IsNullOrEmpty(dev.Serial);
                Hint(check,T("DeviceRequiredMsg"));
                section.Children.Add(result);
                var zone=ZoneOptions(storeZone);
                var snapshot=StoreEntry.Catalog;
                var entries=StoreEntry.Read(config.Lang).ToList();
                var refreshLabel=MarketText("Kataloqu yenilə","Refresh catalog","Обновить каталог");
                Func<System.Threading.Tasks.Task> launch=null;var sync=Btn(refreshLabel,()=>launch());
                var fit=Tick(MarketText("Uyğun","Compatible","Совместимые"),onlyFit,value=>{onlyFit=value;filter();});
                fit.IsEnabled=carApi>0;
                var local=Tick(MarketText("Oflayn","Offline","Офлайн"),onlyOffline,value=>{onlyOffline=value;filter();});
                section.Children.Add(Row(zone,sync,fit,local));
                Func<bool,System.Threading.Tasks.Task> refresh=async manual=>{
                    sync.IsEnabled=false;sync.Content="…";
                    bool ok=await System.Threading.Tasks.Task.Run(()=>StoreEntry.Refresh(manual));
                    sync.IsEnabled=true;sync.Content=refreshLabel+(ok?"  ✓":"  ·  "+MarketText("Lokal","Local","Локально"));
                    if(snapshot!=StoreEntry.Catalog&&tab==6&&section.IsLoaded){
                        marketQuery=search.Text;marketKind=category.SelectedIndex;marketOnline=ok;Draw();
                    }
                };
                launch=async()=>await refresh(true);
                sync.Loaded+=async(o,e)=>{if(StoreEntry.Due)await refresh(false);};
                if(marketOnline.HasValue)sync.Content=refreshLabel+(marketOnline.Value?"  ✓":"  ·  "+MarketText("Lokal","Local","Локально"));
                search.Text=marketQuery;category.SelectedIndex=marketKind;
                bool featured=false;int index=0;
                foreach(var entry in entries){
                    if(index==0||featured!=(entry.Category==1)){var group=Label(entry.Category==1?"735   /   "+MarketText("Bizim tətbiqlər","Our apps","Наши приложения"):MarketText("Digər tətbiqlər","More apps","Другие приложения"),15,ink,true);groups.Add(group);section.Children.Add(group);}
                    var detailsText=entry.Description+(entry.Manual?MarketText("  ·  APK faylını seç","  ·  Select the APK file","  ·  Выберите APK"):"");
                    var desc=Label(detailsText,14,muted);desc.TextWrapping=Avalonia.Media.TextWrapping.Wrap;
                    var install=Btn(SignedInstall(),()=>FetchApp(entry,true,desc),true);
                    install.IsEnabled=!string.IsNullOrEmpty(dev.Serial);Hint(install,T("DeviceRequiredMsg"));
                    var title=new Grid{ColumnDefinitions=new ColumnDefinitions("Auto,*,Auto")};
                    using(var stream=entry.Icon())Put(title,new Image{Source=new Bitmap(stream),Width=40,Height=40},0);
                    var name=Label(entry.Name,18,ink,true);name.Margin=new Thickness(12,0);Put(title,name,0,1);
                    var meta=Label(entry.Source+"  ·  "+entry.Version+entry.Offline(config.Lang),13,muted);Put(title,meta,0,2);
                    var detail=Label(entry.Detail(config.Lang,carApi,abis),14,muted);
                    detail.TextWrapping=Avalonia.Media.TextWrapping.Wrap;detail.IsVisible=false;
                    Button save=null;
                    save=Btn(entry.CacheAction(config.Lang),async()=>{
                        if(entry.Cached==null)await FetchApp(entry,false,desc,true);
                        else entry.RemoveCache(queue,config.Lang);
                        save.Content=entry.CacheAction(config.Lang);
                        meta.Text=entry.Source+"  ·  "+entry.Version+entry.Offline(config.Lang);
                        filter();
                    });
                    save.IsVisible=false;save.HorizontalAlignment=HorizontalAlignment.Left;
                    var more=Click(MarketText("Ətraflı","Details","Подробнее"),()=>save.IsVisible=detail.IsVisible=!detail.IsVisible);
                    var card=Card(Stack(title,desc,
                        Row(more,Btn(MarketText("+ Növbəyə əlavə et","+ Add to queue","+ В очередь"),()=>FetchApp(entry,false,desc)),
                            install),detail,save));
                    card.Margin=new Thickness(0,0,12,0);
                    index++;featured=entry.Category==1;
                    section.Children.Add(card);
                    cards.Add((queryText,kind,reply)=>{
                        card.IsVisible=showEntry(entry)&&entry.Matches(queryText,kind);
                        string state=entry.State(reply,config.Lang);
                        desc.Text=state==""?detailsText:state+"  ·  "+detailsText;
                    });
                }
                var empty=Label(T("AppsEmpty"),15,muted);
                section.Children.Add(empty);
                cards.Add((q,k,r)=>{empty.IsVisible=!entries.Any(app=>showEntry(app)&&app.Matches(q,k));result.IsVisible=result.Text!="";});
                filter();
                return section;
            }
            var layers=new Grid();layers.Children.Add(Connection());
            var feature=new Border{Child=layers,Background=paper,BorderBrush=rule,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(17)};
            feature.Height=Height>=860?264:232;layers.Children[0].Margin=new Thickness(32,20);section.Children.Add(feature);
            var metrics=new Grid{ColumnDefinitions=new ColumnDefinitions("*,*,*"),Margin=new Thickness(-7,0),Height=140};
            var shown=profile??(demo?DeviceProfile.Preview():null);var values=DeviceProfile.Metrics(shown);
            string[] titles={T("Disk"),T("Memory"),T("ScreenLabel")};
            for(int i=0;i<3;i++){
                string note=i==0?T("ProfileFree"):i==1?T("TotalRam"):shown!=null&&shown.Dpi.HasValue?shown.Dpi+" DPI":"—";
                var tile=Card(Stack(IconLabel(7+i,titles[i],ink),Label(values[i],23,ink,true),Label(note,13,muted)));
                tile.Padding=new Thickness(21);tile.Margin=new Thickness(7,0);Put(metrics,tile,0,i);
            }
            if(shown!=null)section.Children.Add(metrics);
            else section.Children.Add(Card(Stack(
                Label("1    "+MarketText("Avtomobili USB məlumat kabeli ilə qoş.","Connect the car with a USB data cable.","Подключите автомобиль USB-кабелем для передачи данных."),14,muted),
                Label("2    "+MarketText("USB sazlamasını aktiv et və icazə sorğusunu təsdiqlə.","Enable USB debugging and approve the authorization prompt.","Включите отладку по USB и подтвердите запрос доступа."),14,muted),
                Label("3    "+MarketText("Siyahını yenilə, cihazı seç və qoşul.","Refresh the list, select a device and click Connect.","Обновите список, выберите устройство и нажмите «Подключить»."),14,muted))));
            var summary=new Grid{ColumnDefinitions=new ColumnDefinitions("Auto,*,Auto")};Put(summary,new Border{Child=Glyph(0,accent),Padding=new Thickness(14),CornerRadius=new CornerRadius(11),Background=bg,Margin=new Thickness(0,0,15,0)},0);
            Put(summary,Stack(Label(T("QueueName"),18,ink,true),Label(queue.Count+" "+T("FileUnit"),13,muted)),0,1);
            var open=Click(T("OpenQueue")+"   →",()=>{tab=0;Draw();});open.Height=40;Put(summary,open,0,2);
            var queueCard=Card(summary);queueCard.Height=97;queueCard.Padding=new Thickness(21);section.Children.Add(queueCard);
            return section;
        }
        Control UsbPanel(){
            bool online=dev.Serial!=null;
            var choose=Select(devices,Array.IndexOf(devices,serial),n=>{
                if(n<0 || n>=devices.Length || serial==devices[n] || busy)return;
                serial=devices[n];Disconnect();Draw();
            });
            var check=Btn(config.Lang=="az"?"Yoxla":config.Lang=="ru"?"Проверить":"Check",Connect);
            check.IsEnabled=serial!=null;
            var connect=online?Click(config.Lang=="az"?"Ayır":config.Lang=="ru"?"Отключить":"Disconnect",()=>{Disconnect();Draw();}):Btn(T("Connect"),Connect,true);
            connect.IsEnabled=serial!=null;connect.HorizontalAlignment=HorizontalAlignment.Stretch;
            var actions=new Grid{ColumnDefinitions=new ColumnDefinitions("*,*")};
            var refresh=Btn(T("RefreshDevices"),()=>RefreshList(false));
            refresh.Margin=new Thickness(0,0,5,0);
            refresh.HorizontalAlignment=check.HorizontalAlignment=HorizontalAlignment.Stretch;
            refresh.Padding=check.Padding=new Thickness(4,6);
            Put(actions,refresh,0);Put(actions,check,0,1);
            var title=Label("●   "+(online?T("UsbOnline"):config.Lang=="az"?"Qoşulmayıb":config.Lang=="ru"?"Нет подключения":"Disconnected"),13,online?accent:muted,true);
            var detail=Label(online?model+" · Android "+version:devices.Length==0?T("NoDevicesDetected"):T("Device"),13,muted);
            detail.MaxHeight=35;
            var content=Stack(title,detail,choose,actions,connect);
            content.Spacing=7;
            Hint(connect,T("ConnectHint"));Hint(check,T("ConnectHint"));
            var panel=Card(content);panel.Padding=new Thickness(10,14);return panel;
        }
        Control Connection(){
            int i=DetectModel(model);
            if(i<0)i=Array.IndexOf(Models,config.Vehicle);
            int art=i<0?0:i;
            var car=new Border{Background=accent,Height=144,OpacityMask=new ImageBrush(Picture("assets/trace"+art+".png")){Stretch=Stretch.Uniform}};
            RenderOptions.SetBitmapInterpolationMode(car,BitmapInterpolationMode.None);
            car.Height=Height>=860?219:188;
            bool offline=dev.Serial==null&&!demo;
            var install=offline?Click(GuideTitle(),()=>{settingsPage=4;tab=4;Draw();},true):Click(T("TabInstall")+"   ↗",()=>{tab=0;Draw();},true);
            var shop=Click(T("Market"),()=>{tab=6;Draw();});install.Height=shop.Height=40;
            var info=Stack(Label("●   "+(dev.Serial==null?(demo?"DEMO":devices.Length==0?T("NoDevicesDetected"):MarketText("Qoşulmayıb","Disconnected","Нет подключения")):T("UsbOnline")),13,offline?Brush.Parse("#EA786F"):accent),
                Label(offline?MarketText("USB bağlantısı","USB connection","USB-подключение"):dev.Serial!=null&&i<0?model:Models[art],offline?(Width>=1240?36:26):Width>=1240?42:32,ink,true),
                Label(dev.Serial==null?(demo?"Android 9   ·   API 28   ·   arm64-v8a":T("ConnectHint")):"Android "+version+"   ·   API "+(profile==null?"—":profile.Api.ToString()),14,muted),
                Row(install,shop));info.VerticalAlignment=VerticalAlignment.Center;
            var hero=new Grid{ColumnDefinitions=new ColumnDefinitions(offline?"56*,44*":"44*,56*")};
            Put(hero,info,0);Put(hero,car,0,1);return hero;
        }
        DeviceProfile profile;
        int catalogVersion;
        readonly Dictionary<string,string> labels=new Dictionary<string,string>();
        void Disconnect(){profile=null;catalogVersion++;dev.Serial=null;model=null;version=null;packages.Clear();}
        Task Refresh(){return RefreshList(true);}
        async Task RefreshList(bool startup){
            string previous=dev.Serial;
            Disconnect();devices=new string[0];Draw();
            var result=await dev.Run(new[]{"devices"},false);
            devices=result.Split('\n').Select(x=>Regex.Match(x,@"^(\S+)\s+device\s*$")).Where(x=>x.Success).Select(x=>x.Groups[1].Value).ToArray();
            if(!devices.Contains(serial))serial=devices.FirstOrDefault();
            Draw();if(serial!=null && (startup||previous==serial))await Connect();else if(serial==null)Log(T("NoDevicesDetected")+"\n"+result);
        }
        async Task Connect(){
            SetTerminal(true);
            Disconnect();
            if(serial==null){Log(T("DeviceRequiredMsg"));return;}
            dev.Serial=serial;
            try{
                var response=await dev.Probe();
                string[] parts=response.Replace("\r","").Split('\n');
                int start=Array.FindIndex(parts,x=>x.Trim()=="probe");
                if(start<0)throw new IOException(T("ErrPassword"));
                model=parts.Skip(start+1).FirstOrDefault(x=>DetectModel(x)>=0)??parts.ElementAtOrDefault(start+1)??"";
                version=parts.ElementAtOrDefault(start+2)??"?";Log(T("ConnectedPrefix")+serial);
                Draw();
                profile=await dev.ReadProfile();
                Log(profile.Describe(T));
            }catch{Disconnect();throw;}finally{Draw();}
        }
        async Task<string[]> Pick(bool many){
            var items=await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions{AllowMultiple=many,
                FileTypeFilter=new[]{new FilePickerFileType("APK"){Patterns=new[]{"*.apk","*.APK"}}}});
            return items.Select(f=>f.TryGetLocalPath()).Where(File.Exists).ToArray();
        }
        Task<Compatibility> CheckPackage(ApkInfo info){
            var reader=new Device{Adb=dev.Adb,Serial=dev.Serial,Password=dev.Password,T=T,Log=Log};
            return Compatibility.Check(info,reader.Serial==null?null:profile,T,
                command=>reader.Run(new[]{"shell",command},true,false,6,null,null,true),
                (remote,local)=>reader.Run(new[]{"pull",remote,local},true,false,15));
        }
        async Task InspectFile(string path){
            var dlg=new Window{Title=T("Inspector"),Width=580,Height=550,MinWidth=350,MinHeight=250,
                Background=bg,Foreground=ink,RequestedThemeVariant=RequestedThemeVariant,
                WindowStartupLocation=WindowStartupLocation.CenterOwner};
            var title=Label(Path.GetFileName(path),17,accent,true);
            title.MaxHeight=48;
            var text=new TextBox{IsReadOnly=true,Text="…",AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,
                Background=bg,Foreground=ink,FontSize=14,Padding=new Thickness(12)};
            ScrollViewer.SetVerticalScrollBarVisibility(text,Avalonia.Controls.Primitives.ScrollBarVisibility.Auto);
            var close=new Button{Content=T("ApkClose"),IsCancel=true,HorizontalAlignment=HorizontalAlignment.Right};
            close.Click+=(s,e)=>dlg.Close();
            var grid=new Grid{RowDefinitions=new RowDefinitions("Auto,*,Auto"),RowSpacing=12};
            Put(grid,title,0);Put(grid,text,1);Put(grid,close,2);
            dlg.Content=Card(grid);
            dlg.Opened+=async(s,e)=>{
                try{
                    var info=await Task.Run(()=>ApkLabel.Inspect(path));
                    title.Text=info.Label;
                    var fit=await CheckPackage(info);
                    text.Text=fit.Report(T)+"\n\n"+info.Report(T);
                }catch(Exception){text.Text=T("ApkInvalid");}
            };
            #if DEBUG
            if(Environment.GetEnvironmentVariable("CHANGAN_INSPECT_SAMPLE")==path){
                var opened=dlg.ShowDialog(this);
                for(int i=0;i<100 && text.Text=="…";i++)await Task.Delay(100);
                dlg.Close();await opened;
                if(!text.Text.Contains("org.localsend.localsend_app")||!text.Text.Contains("SHA-256"))throw new Exception("Inspector dialog");
                return;
            }
#endif
            await dlg.ShowDialog(this);
        }
        readonly ApkLabel.ZoneSelection queueZone=new ApkLabel.ZoneSelection(),storeZone=new ApkLabel.ZoneSelection();
        Control ZoneOptions(ApkLabel.ZoneSelection zone){
            var inset=new TextBox{Width=90,MaxLength=3,Watermark="1–320",Text=zone.Top>0?zone.Top.ToString():""};
            var unit=Label("px",13,muted);
            unit.IsVisible=inset.IsVisible=zone.Model==2||zone.Model>=4;
            inset.TextChanged+=(o,e)=>{int value;zone.Top=int.TryParse(inset.Text,out value)?value:0;};
            var model=Select(new[]{MarketText("Sönülü","Off","Выкл."),"Auto · USB",MarketText("Əl ilə","Custom","Вручную"),"Vehicle Center · 149 px"}.Concat(Models).ToArray(),zone.Model,n=>{
                zone.Model=n;unit.IsVisible=inset.IsVisible=n==2||n>=4;inset.Text=zone.Top>0?zone.Top.ToString():"";
            });
            model.Width=195;
            return Row(Label("Safezone 2.0",14,muted),model,inset,unit);
        }
        Control InstallView(){
            var files=Stack();
            foreach(var path in queue){
                var line=new Grid{ColumnDefinitions=new ColumnDefinitions("*,Auto,Auto")};
                Put(line,Label(Path.GetFileName(path)),0);
                Put(line,Btn(T("Inspect"),()=>InspectFile(path)),0,1);
                Put(line,Click("×",()=>{queue.Remove(path);Draw();}),0,2);files.Children.Add(line);
            }
            var install=Btn(T("InstallBtn"),Install,true);install.IsEnabled=dev.Serial!=null && queue.Count!=0;
            install.HorizontalAlignment=HorizontalAlignment.Stretch;
            Hint(install,dev.Serial==null?T("DeviceRequiredMsg"):T("DropTitle"));
            var permissions=Tick(T("OptGrantPerms"),grant,v=>grant=v);
            var reinstall=Tick(T("OptReinstall"),replace,v=>replace=v);
            ToolTip.SetTip(permissions,T("OptGrantPerms")+" (-g)");
            ToolTip.SetTip(reinstall,T("OptReinstall")+" (-r)");
            var drop=Btn("",async()=>Add(await Pick(true)));
            drop.HorizontalAlignment=HorizontalAlignment.Stretch;drop.VerticalContentAlignment=VerticalAlignment.Center;
            drop.MinHeight=164;drop.BorderThickness=new Thickness(0);
            var arrow=new Avalonia.Controls.Shapes.Path{Data=Geometry.Parse("M12,17 V3 M5,10 L12,3 19,10 M3,16 V22 H21 V16"),Width=24,Height=24,Stroke=accent,StrokeThickness=2,HorizontalAlignment=HorizontalAlignment.Center};
            drop.Content=Stack(arrow,Label(T("DropTitle"),14,muted));
            Avalonia.Automation.AutomationProperties.SetName(drop,T("DropTitle"));
            var zone=new Grid();zone.Children.Add(drop);
            zone.Children.Add(new Avalonia.Controls.Shapes.Rectangle{RadiusX=12,RadiusY=12,Stroke=muted,Opacity=.45,
                StrokeThickness=1,StrokeDashArray=new Avalonia.Collections.AvaloniaList<double>{5,4},IsHitTestVisible=false});
            var queueHeader=new Grid{ColumnDefinitions=new ColumnDefinitions("*,Auto,Auto")};
            Put(queueHeader,Label(T("QueueName")+"  /  "+queue.Count,18,ink,true),0);
            if(queue.Count!=0){
                var clear=Click(T("ClearFiles"),()=>{queue.Clear();Draw();});clear.Margin=new Thickness(0,0,10,0);
                Put(queueHeader,clear,0,1);
            }
            Put(queueHeader,Btn(T("AddFile"),async()=>Add(await Pick(true)),true),0,2);
            var body=Stack(queueHeader,
                queue.Count==0?(Control)zone:new ScrollViewer{MaxHeight=190,Content=files},
                Label(T("Method"),14,muted),Select(methods.Select(T).ToArray(),mode,n=>mode=n),
                ZoneOptions(queueZone),Row(permissions,reinstall),install);
            DragDrop.SetAllowDrop(body,true);
            body.AddHandler(DragDrop.DropEvent,(s,e)=>{if(!busy)Add((e.DataTransfer.TryGetFiles()??Array.Empty<IStorageItem>()).Select(x=>x.TryGetLocalPath()));});
            return body;
        }
        void Add(IEnumerable<string> paths){
            foreach(var path in paths)if(File.Exists(path)&&path.EndsWith(".apk",StringComparison.OrdinalIgnoreCase)&&!queue.Contains(path))queue.Add(path);
            Draw();
        }
        async Task<int> Choose(string question,string[] labels){
            var dlg=new Window{Title=Title,Width=430,SizeToContent=SizeToContent.Height,Background=bg,Foreground=ink,
                RequestedThemeVariant=RequestedThemeVariant,WindowStartupLocation=WindowStartupLocation.CenterOwner};
            var list=Stack(Label(question,15,ink,true));
            for(int i=0;i<labels.Length;i++){
                int j=i+1;var b=new Button{Content=labels[i],HorizontalAlignment=HorizontalAlignment.Stretch};
                b.Click+=(s,e)=>dlg.Close(j);list.Children.Add(b);
            }
            var cancel=new Button{Content=T("Cancel"),IsCancel=true};cancel.Click+=(s,e)=>dlg.Close(0);list.Children.Add(cancel);
            dlg.Content=Card(list);return await dlg.ShowDialog<int>(this);
        }
        Task Install(){return InstallBatch(null);}
        async Task InstallBatch(string storeFile){
            SetTerminal(true);
            if(dev.Serial==null)return;
            int m=storeFile!=null?1:mode==0?await Choose(T("PromptQuestion"),methods.Skip(1).Select(T).ToArray()):mode;
            if(m<1||m>4)return;
            var safeArea=storeFile==null?queueZone:storeZone;
            int inset=safeArea.Top;
            if(safeArea.Model!=0&&inset==0){Log("Safezone 2.0 · 1–320 px");return;}
            if(inset<0){
                string target=dev.Serial;
                try{inset=ApkLabel.ZoneSelection.Detect(await dev.Shell("dumpsys window displays"));}
                catch{inset=0;}
                if(inset==0||target!=dev.Serial){Log(MarketText("Status bar ölçülmədi. USB bağlantısını yoxla və ya px seç.","Cannot measure the status bar. Check USB or select pixels.","Не удалось измерить строку состояния. Проверьте USB или выберите px."));return;}
            }
            if(inset>0)Log("Safezone 2.0 · "+inset+" px");
            if(inset>0&&m!=1&&m!=3){Log(MarketText("Safezone üçün imzalama seç.","Choose signing for Safezone.","Для Safezone выберите подпись."));return;}
            int ok=0;
            var files=storeFile==null?queue.ToArray():new[]{storeFile};
            foreach(var file in files){
                string tmp=Path.Combine(Path.GetTempPath(),"changan-"+Guid.NewGuid().ToString("N")+".apk");
                try{
                    Log(Path.GetFileName(file)+" · "+T(methods[m]));
                    await Task.Run(()=>{StoreEntry.Recheck(file);if(storeFile!=null)StoreEntry.Check(Device.Cert,StoreEntry.Cert);});
                    if(m==1||m==3)await Task.Run(()=>{
                        if(inset==0){Device.Sign(file,tmp);return;}
                        string adjusted=tmp+".zone";
                        try{ApkLabel.Safezone.Create(file,adjusted,inset);Device.Sign(adjusted,tmp);}
                        finally{File.Delete(adjusted);}
                    });
                    var candidate=m==1||m==3?tmp:file;
                    ApkInfo info;
                    try{info=await Task.Run(()=>ApkLabel.Inspect(candidate,false));}
                    catch(Exception){Log(T("ApkInvalid"));continue;}
                    var fit=await CheckPackage(info);
                    string details=fit.Report(T);
                    Log(details);
                    if(fit.Blocked || (fit.Warning && await Choose(details+"\n"+T("FitProceed"),new[]{T("Continue")})!=1))continue;
                    await dev.Install(candidate,m>=3,grant,replace);
                    ok++;Log(F("InstalledSuccess",Path.GetFileName(file)));
                }catch(Exception ex){Log(F("InstalledFailed",Path.GetFileName(file),ex.Message));}
                finally{File.Delete(tmp);}
            }
            Log(F("SummaryResult",files.Length,ok,files.Length-ok));
        }
        Control Signer(){
            return Stack(Label(T("SignerDropSubtitle"),13,muted),
                Btn(T("BrowseApk"),async()=>{signFile=(await Pick(false)).FirstOrDefault()??signFile;Draw();}),
                Label(signFile),Label(T("CertSource"),12,muted),Btn(T("SignNowBtn"),async()=>{
                    SetTerminal(true);
                    if(!File.Exists(signFile)){Log(T("BrowseApk"));return;}
                    var path=Path.Combine(Path.GetDirectoryName(signFile),Path.GetFileNameWithoutExtension(signFile)+"_signed.apk");
                    await Task.Run(()=>Device.Sign(signFile,path));Log(F("SignedSuccess",path));
                },true));
        }
        async Task LoadApps(){
            SetTerminal(true);
            string list=await dev.Shell(system?"pm list packages -f":"pm list packages -3 -f");
            packages=AppCatalog.ParsePmList(list).Where(x=>Regex.IsMatch(x.Package,@"^[a-zA-Z0-9_.]+$")).ToList();
            Filter();
            Log(F("AppsFound",packages.Count));
            ResolveLabels(++catalogVersion,dev.Serial,packages);
        }
        async void ResolveLabels(int stamp,string target,List<InstalledApp> snapshot){
            var reader=new Device{Adb=dev.Adb,Serial=target,T=T,Log=Log};
            foreach(var entry in snapshot){
                if(stamp!=catalogVersion||!IsVisible||tab!=2||busy && entry!=snapshot.FirstOrDefault())break;
                if(entry.IsSystem||string.IsNullOrEmpty(entry.ApkPath)||!entry.ApkPath.StartsWith("/"))continue;
                string key=target+"|"+entry.ApkPath;
                string name;
                if(!labels.TryGetValue(key,out name)){
                    try{
                        var dir=Directory.CreateTempSubdirectory("changan735-label-");
                        string tmp=Path.Combine(dir.FullName,"base.apk");
                        try{
                            await reader.Run(new[]{"pull",entry.ApkPath,tmp},true,false,90);
                            name=await Task.Run(()=>ApkLabel.TryRead(tmp));
                        }finally{File.Delete(tmp);dir.Delete();}
                        if(stamp!=catalogVersion || tab!=2 || target!=dev.Serial)break;
                        if(labels.Count>=512)labels.Remove(labels.Keys.First());
                        labels[key]=name;
                    }catch{continue;}
                }
                if(!string.IsNullOrWhiteSpace(name))entry.Name=name;
            }
            if(stamp==catalogVersion && tab==2 && IsVisible)Filter();
        }
        void Filter(){
            var found=packages.Where(a=>string.IsNullOrEmpty(query)||a.Package.Contains(query,StringComparison.OrdinalIgnoreCase)||(a.Name??"").Contains(query,StringComparison.OrdinalIgnoreCase));
            var entries=found.OrderBy(a=>sort==2&&a.IsSystem).ThenBy(a=>sort==1?a.Package:a.Name).ToArray();
            var old=appList.Tag as InstalledApp[];
            var selected=old==null?null:old.ElementAtOrDefault(appList.SelectedIndex);
            appList.Tag=entries;appList.ItemsSource=entries.Select(x=>x.Name+"   ·   "+x.Package).ToArray();
            if(selected!=null)appList.SelectedIndex=Array.IndexOf(entries,selected);
        }
        async Task AppAction(int n){
            SetTerminal(true);
            if(appList.SelectedIndex<0){Log(T("AppsHint"));return;}
            var item=((InstalledApp[])appList.Tag)[appList.SelectedIndex];
            string id=item.Package;
            if(n==4){await Clipboard.SetTextAsync(id);Log(F("AppPackageCopied",id));return;}
            if(n==5){
                if(string.IsNullOrEmpty(item.ApkPath)){Log(T("AppExportNoPath"));return;}
                var file=await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions{SuggestedFileName=id+".apk"});
                if(file==null)return;
                string path=file.TryGetLocalPath();if(path==null)throw new IOException(T("AppExportNoPath"));
                await dev.Run(new[]{"pull",item.ApkPath,path},true,false,240);Log(path);return;
            }
            if(n==2 && await Choose(F("ConfirmClearDataMsg",item.Name),new[]{T("AppClearData")})!=1)return;
            string[] commands={"monkey -p "+id+" -c android.intent.category.LAUNCHER 1","am force-stop "+id,"pm clear "+id,
                "am start -a android.settings.APPLICATION_DETAILS_SETTINGS -d package:"+id};
            Log(id+" "+await dev.Shell(commands[n]));
        }
        Control Apps(){
            var body=new Grid{RowDefinitions=new RowDefinitions("Auto,*,Auto")};
            var search=new TextBox{Watermark=T("AppsSearch"),Text=query};
            search.TextChanged+=(s,e)=>{query=search.Text??"";Filter();};
            var order=Select(new[]{T("AppsSortName"),T("AppsSortPackage"),T("AppsSortSystem")},sort,i=>{sort=i;Filter();});
            var sys=Tick(T("AppsShowSystem"),system,v=>system=v);
            sys.Click+=async(s,e)=>await Execute(LoadApps);
            appList=new ListBox{Background=Brushes.Transparent,BorderThickness=new Thickness(0),MinHeight=62};
            Filter();Put(body,Stack(Row(Btn(T("RefreshDevices"),LoadApps,true),sys),search,order),0);
            Put(body,new Border{Background=bg,CornerRadius=new CornerRadius(10),Padding=new Thickness(6),Margin=new Thickness(0,10,0,0),Child=appList},1);
            var actions=new WrapPanel{Margin=new Thickness(0,8,0,0)};
            var keys=new[]{"AppLaunch","AppForceStop","AppClearData","AppInfo","AppCopyPackage","AppExport"};
            for(int j=0;j<keys.Length;j++){
                int n=j;var action=Btn(T(keys[j]),()=>AppAction(n));action.Margin=new Thickness(0,0,4,4);actions.Children.Add(action);
            }
            Put(body,actions,2);return body;
        }
        async Task Screenshot(){
            SetTerminal(true);
            var file=await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions{SuggestedFileName="Changan-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".png"});
            if(file==null)return;
            using(var memory=new MemoryStream()){
                await dev.Run(new[]{"exec-out","screencap","-p"},true,false,30,null,memory);
                if(memory.Length<8||memory.GetBuffer()[0]!=137)throw new IOException(T("ScreenshotFailed"));
                using(var dest=await file.OpenWriteAsync()){dest.SetLength(0);memory.Position=0;await memory.CopyToAsync(dest);}
                Log(F("ScreenshotSaved",file.Name));
            }
        }
        async Task Reboot(bool recovery){
            SetTerminal(true);
            if(await Choose(T(recovery?"ConfirmRecoveryMsg":"ConfirmRebootMsg"),new[]{T("Continue")})!=1)return;
            await dev.Run(recovery?new[]{"reboot","recovery"}:new[]{"reboot"});Disconnect();Draw();Log(T("RebootSent"));
        }
        Control Tools(){
            var tools=Stack(Label(T("ToolsScreenHeader"),13,accent,true),
                Btn(T("ScreenshotTitle"),Screenshot),Btn(T("AndroidSettingsTitle"),async()=>{await dev.Shell("am start -a android.settings.SETTINGS");Log(T("SettingsOpened"));}),
                Label(T("ToolsSystemHeader"),13,accent,true),Row(Btn(T("RebootHeadunit"),()=>Reboot(false)),Btn(T("RebootRecovery"),()=>Reboot(true))),
                Btn(T("ClearCaches"),async()=>{await dev.Shell("pm trim-caches 1000M");Log(T("CachesTrimmed"));}),
                Btn(T("RestartAdb"),async()=>{await dev.Run(new[]{"kill-server"},false);await dev.Run(new[]{"start-server"},false);await Refresh();}));
            foreach(var item in tools.Children){
                var action=item as Button;
                if(action!=null){action.HorizontalAlignment=HorizontalAlignment.Stretch;action.MinHeight=48;}
            }
            return tools;
        }
        async Task Diagnostics(){
            var file=await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions{SuggestedFileName="Changan-diagnostics.txt"});
            if(file==null)return;
            string report=Title+"\n"+Environment.OSVersion+"\ncert.jks: "+File.Exists(Device.Cert)+"\n";
            try{
                report+=await dev.Run(new[]{"version"},false)+"\n"+await dev.Run(new[]{"devices","-l"},false);
                if(dev.Serial!=null)report+="\n"+model+" / Android "+version;
            }catch(Exception ex){report+=ex.Message;}
            report+="\n"+journal;
            if(!string.IsNullOrEmpty(dev.Password))report=report.Replace(dev.Password,"***");
            using(var dest=await file.OpenWriteAsync())using(var writer=new StreamWriter(dest)){dest.SetLength(0);await writer.WriteAsync(report);}
            Log(file.Name);
        }
        int settingsPage;
        Control Settings(){
            string[] languages={"az","ru","en"};int lang=Math.Max(0,Array.IndexOf(languages,config.Lang));
            int color=Math.Max(0,Array.IndexOf(colors,config.Accent)),car=Array.IndexOf(Models,config.Vehicle)+1;
            bool light=config.Light,intro=config.Intro,oled=config.Oled;
            var hex=new TextBox{Watermark="#RRGGBB",MaxLength=7,Text=(config.Accent??"").StartsWith("#")?config.Accent:""};
            int preferred=config.Mode;
            var password=new TextBox{PasswordChar='●',Text=config.Password};
            var grid=new Grid{RowDefinitions=new RowDefinitions("Auto,*,Auto")};
            var field=new Grid{ColumnDefinitions=new ColumnDefinitions("*,Auto")};
            string show=MarketText("Göstər","Show","Показать");
            Button reveal=null;
            reveal=Click(show,()=>{
                password.RevealPassword=!password.RevealPassword;
                reveal.Content=password.RevealPassword?MarketText("Gizlət","Hide","Скрыть"):show;
            });
            reveal.Margin=new Thickness(8,0,0,0);
            Put(field,password,0);Put(field,reveal,0,1);
            var left=Stack(Label(T("SettingsGeneralHeader"),13,accent,true),Label(T("LanguageLabel")),
                Select(new[]{"Azərbaycan","Русский","English"},lang,v=>lang=v),Label(T("Method")),
                Select(methods.Select(T).ToArray(),preferred,v=>preferred=v),Label(T("AdbPasswordLabel")),field);
            var diagnostics=Row(Btn(T("DiagSaveBtn"),Diagnostics),Click(T("ClearLogsBtn"),()=>{journal="";console.Text="";}));
            var updates=UpdateControls();
            left.Children.Add(Btn(config.Lang=="az"?"Görünüşü idxal et":config.Lang=="ru"?"Импорт оформления":"Import appearance",ImportAppearance));
            left.Children.Add(Tick("Demo · Android 9",demo,v=>{demo=v;tab=5;Draw();}));

            var right=Stack(Label(T("Themes"),13,accent,true),Label(T("AccentColor")),Select(colors.Select(T).ToArray(),color,v=>{color=v;hex.Text="";}),hex,
                Select(new[]{T("ThemeDark"),T("ThemeLight"),"OLED Black"},light?1:oled?2:0,v=>{light=v==1;oled=v==2;}),Label(T("CarArt")),
                Select(new[]{T("AutoModel")}.Concat(Models).ToArray(),car,v=>car=v),Tick(T("StartupAnimation"),intro,v=>intro=v));
            var save=Click(T("SaveSettingsBtn"),()=>{
                    if(!string.IsNullOrEmpty(hex.Text)&&!Regex.IsMatch(hex.Text,"^#[0-9a-fA-F]{6}$")){Log("#RRGGBB");return;}
                    config.Oled=oled;config.Lang=languages[lang];config.Vehicle=car==0?"":Models[car-1];config.Light=light;config.Accent=string.IsNullOrEmpty(hex.Text)?colors[color]:hex.Text;
                    dev.Password=config.Password=password.Text??"";config.Mode=mode=preferred;config.Intro=intro;config.Save();Draw();Log(T("SettingsSaved"));
                },true);
            save.Margin=new Thickness(0,12,0,0);save.HorizontalAlignment=HorizontalAlignment.Right;
            Put(grid,save,2);
            var views=new Control[]{left,right,updates,diagnostics,Stack(Label(T("GuideHeader"),14,accent,true),Label(T("GuideBody"),14,ink))};
            var names=new[]{T("BackGeneral"),T("Themes"),config.Lang=="az"?"Yeniləmələr":config.Lang=="ru"?"Обновления":"Updates",MarketText("Diaqnostika","Diagnostics","Диагностика"),GuideTitle()};
            var menu=new WrapPanel{Margin=new Thickness(0,0,0,12)};
            var scroll=new ScrollViewer{Content=views[settingsPage],ClipToBounds=true};
            var selectedTab=new SolidColorBrush(((ISolidColorBrush)accent).Color,.14);
            for(int n=0;n<views.Length;n++){
                int index=n;
                var entry=Click(names[n],()=>{
                    password.RevealPassword=false;reveal.Content=show;
                    settingsPage=index;scroll.Content=views[index];scroll.Offset=new Vector(0,0);
                    for(int j=0;j<views.Length;j++){
                        var button=(Button)menu.Children[j];
                        button.Foreground=j==index?accent:ink;
                        button.Background=j==index?selectedTab:bg;
                    }
                });
                entry.Margin=new Thickness(0,0,6,6);entry.Foreground=n==settingsPage?accent:ink;
                entry.Background=n==settingsPage?selectedTab:bg;
                entry.HorizontalAlignment=HorizontalAlignment.Stretch;entry.HorizontalContentAlignment=HorizontalAlignment.Left;
                menu.Children.Add(entry);
            }
            Put(grid,menu,0);Put(grid,scroll,1);return grid;
        }
        Task Intro(){
            var done=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var car=new Image{Source=Picture("assets/A05.png"),Width=640,HorizontalAlignment=HorizontalAlignment.Right};
            var mark=new Image{Source=Picture("assets/mark.png"),Width=300,Height=100,HorizontalAlignment=HorizontalAlignment.Left};mark.Margin=new Thickness(56,0,0,110);
            var board=new Grid{Background=bg,ClipToBounds=true,Children={car,mark}};
            var host=new Grid();Content=null;host.Children.Add(layout);host.Children.Add(board);Content=host;
            mark.Opacity=0;car.RenderTransform=new TranslateTransform(480,0);
            var clock=System.Diagnostics.Stopwatch.StartNew();
            var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(16)};
            Action close=()=>{timer.Stop();host.Children.Remove(board);done.TrySetResult(true);};
            board.PointerPressed+=(s,e)=>close();
            board.Focusable=true;board.Focus();
            board.KeyDown+=(s,e)=>{if(e.Key==Key.Escape)close();};
            timer.Tick+=(s,e)=>{
                double t=Math.Min(1,clock.Elapsed.TotalSeconds/1.9);
                car.RenderTransform=new TranslateTransform(480*Math.Pow(1-t,3),25*t);
                mark.Opacity=Math.Min(1,t*3);
                board.Opacity=Math.Min(1,5*(1-t));
                if(t>=1)close();
            };
            timer.Start();return done.Task;
        }
        public async Task Smoke(){
            await Intro();
#if DEBUG
            string sample=Environment.GetEnvironmentVariable("CHANGAN_INSPECT_SAMPLE");
            if(!string.IsNullOrEmpty(sample)){Add(new[]{sample});await InspectFile(sample);}
#endif
            foreach(var language in new[]{"az","ru","en"}){
                config.Lang=language;
                for(tab=0;tab<7;tab++){Draw();await Task.Delay(90);layout.UpdateLayout();
#if DEBUG
                if(language=="az"){using(var bitmap=new RenderTargetBitmap(new PixelSize((int)Bounds.Width,(int)Bounds.Height))){bitmap.Render(layout);bitmap.Save("preview"+tab+".png");}}
#endif
                }
            }
            tab=0;
            for(int j=0;j<Models.Length;j++){config.Vehicle=Models[j];Draw();layout.UpdateLayout();}
            Console.WriteLine("GUI PASS");
        }
    }
}

