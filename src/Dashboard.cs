using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Text.RegularExpressions;

namespace ChanganApp
{
    public sealed partial class MainWindow
    {
        private static readonly string[] Models = {
            "Qiyuan A05","UNI-V","CS55 Plus","Nevo A06","Nevo A07","Nevo Q05",
            "Nevo Q06","Nevo Q07","Nevo E07","UNI-T","UNI-K","UNI-Z",
            "CS35 Plus","CS75 Plus","CS95","Alsvin","Eado Plus","Lamore",
            "Lumin","Hunter","CS85","X5 Plus","X7 Plus","CS15",
            "Deepal G318","Deepal S09","Deepal S07","Deepal S05","CS75 Pro","Eado Max",
            "Deepal L07","Deepal SL03","CS35 Max","F70","UNI-S"
        };
        private static readonly string[] Codes = "A05 UNIV CS55 A06 A07 Q05 Q06 Q07 E07 UNIT UNIK UNIZ CS35 CS75 CS95 ALSVIN EADO LAMORE LUMIN HUNTER CS85 X5 X7 CS15 G318 S09 S07 S05 CS75PRO EADOMAX L07 SL03 CS35MAX F70 UNIS".Split(' ');
        private static int DetectModel(string model)
        {
            string key = Regex.Replace((model ?? "").ToUpperInvariant(), "[^A-Z0-9]", "");
            key = Regex.Replace(key, "^(CHANGAN)?(QIYUAN|NEVO|DEEPAL|OSHAN|OUSHAN)?", "");
            for (int i = Codes.Length - 1; i >= 0; i--)
                if (Regex.IsMatch(key, "^" + Codes[i] + "(PLUS|MAX|PRO|SPORT|EDITION|IDD|PHEV|EV|DM|[0-9]{4})*$")) return i;
            return -1;
        }

        // Identity follows the model table, not the display language or the order of a photo sheet.
        private static BitmapSource VehiclePhoto(int index)
        {
            using (var input=typeof(MainWindow).Assembly.GetManifestResourceStream("vehicle"+index))
            {
                BitmapSource source=BitmapFrame.Create(input,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
                // The Azerbaijani Eado Max launch photo shows two vehicles. Frame the front one.
                if(index==29) source=new CroppedBitmap(source,new Int32Rect(454,423,554,250));
                if(source.PixelWidth>720)
                {
                    double scale=660.0/source.PixelWidth;
                    source=new TransformedBitmap(source,new ScaleTransform(scale,scale));
                }
                return source;
            }
        }

        // Share precomputed alpha masks with Linux and retain only the last tinted sketch.
        private static BitmapSource _lastSketch;
        private static int _lastModel=-1;
        private static Color _lastAccent;
        private static BitmapSource Sketch(int index)
        {
            var accent=BrushHex("Accent");
            if(index==_lastModel && _lastAccent==accent.Color && _lastSketch!=null)return _lastSketch;
            using(var input=typeof(MainWindow).Assembly.GetManifestResourceStream("trace"+index))
            {
                var mask=BitmapFrame.Create(input,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
                var source=new FormatConvertedBitmap(mask,PixelFormats.Bgra32,null,0);
                int w=source.PixelWidth,h=source.PixelHeight;
                var bytes=new byte[w*h*4];
                source.CopyPixels(bytes,w*4,0);
                var c=accent.Color;
                PixelSketch.Render(bytes,w,h,c.R,c.G,c.B);
                var result=BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,bytes,w*4);
                result.Freeze();
                _lastModel=index; _lastAccent=accent.Color; _lastSketch=result;
                return result;
            }
        }

        private Grid _terminalHost, _queueArea;
        private Border _installBox,_signerBox,_statusBox;
        private TextBlock _pageLog,_logTitle;
        private Button _checkUsb,_copyStatus;
        private StackPanel _connection, _statusStack, _queueRows, _general, _appearance;
        private Image _car, _preview;
        private TextBlock _carName, _queueHeader;
        private string _reportedModel;
        private bool demo;
        private void QuickFind(){
            string title=_settings.Language=="az"?"Bölmə axtar":_settings.Language=="ru"?"Поиск раздела":"Find a section";
            var shell=Surface(null);
            shell.Padding=new Thickness(16);
            shell.CornerRadius=new CornerRadius(22);
            var dialog=new Window{Owner=this,Title=title,Width=Math.Min(472,SystemParameters.WorkArea.Width),
                Height=Math.Min(498,SystemParameters.WorkArea.Height),WindowStyle=WindowStyle.None,
                ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,ShowInTaskbar=false,
                Background=Brushes.Transparent,Content=shell,WindowStartupLocation=WindowStartupLocation.CenterOwner};
            var panel=new DockPanel();shell.Child=panel;
            var header=new DockPanel{Margin=new Thickness(4,0,0,14),Background=Brushes.Transparent};
            var close=MakeSecondaryButton("×",8,3);close.Width=34;close.Height=34;close.FontSize=20;close.ToolTip="Esc";
            close.Click+=delegate{dialog.Close();};DockPanel.SetDock(close,Dock.Right);header.Children.Add(close);
            var shortcut=DashLabel("Ctrl+K",12,"TextSecondary",true);
            shortcut.Margin=new Thickness(0,0,16,0);DockPanel.SetDock(shortcut,Dock.Right);header.Children.Add(shortcut);
            header.Children.Add(BrandMark());
            var caption=DashLabel(title,18);caption.Margin=new Thickness(14,0,0,0);header.Children.Add(caption);
            header.MouseLeftButtonDown+=delegate{dialog.DragMove();};
            DockPanel.SetDock(header,Dock.Top);panel.Children.Add(header);
            var box=new TextBox{MinHeight=44,FontSize=15,VerticalContentAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,0,12)};
            System.Windows.Automation.AutomationProperties.SetName(box,title);
            DockPanel.SetDock(box,Dock.Top);panel.Children.Add(box);
            var results=new Grid();panel.Children.Add(results);
            var list=new ListBox{Background=Brushes.Transparent,BorderThickness=new Thickness(0),Padding=new Thickness(0),
                ItemContainerStyle=(Style)LoadXamlObject(AppRowStyleXaml)};
            ScrollViewer.SetHorizontalScrollBarVisibility(list,ScrollBarVisibility.Disabled);
            results.Children.Add(list);
            var empty=DashLabel(_settings.Language=="az"?"Bölmə tapılmadı":_settings.Language=="ru"?"Раздел не найден":"No matching sections",14,"TextSecondary");
            empty.HorizontalAlignment=HorizontalAlignment.Center;results.Children.Add(empty);
            Action go=delegate{var item=list.SelectedItem as ListBoxItem;if(item!=null){dialog.Close();SwitchTab((int)item.Tag);}};
            Action filter=delegate{
                list.Items.Clear();
                foreach(int i in new[]{5,0,6,1,2,3,4}){
                    string label=_tabTexts[i].Text;
                    if(label.IndexOf(box.Text.Trim(),StringComparison.CurrentCultureIgnoreCase)<0)continue;
                    var row=new DockPanel{Height=40,Margin=new Thickness(14,0,14,0)};
                    var icon=new System.Windows.Shapes.Path{Data=Geometry.Parse(DeviceProfile.LineIcons[i]),Width=17,Height=17,
                        Stretch=Stretch.Uniform,Stroke=BrushHex("Accent"),StrokeThickness=1.5,Margin=new Thickness(0,0,14,0)};
                    row.Children.Add(icon);
                    var hint=DashLabel(i<5?"Ctrl+"+(i+1):"→",12,"TextSecondary",true);
                    DockPanel.SetDock(hint,Dock.Right);row.Children.Add(hint);row.Children.Add(DashLabel(label,14));
                    var item=new ListBoxItem{Content=row,Tag=i,Style=list.ItemContainerStyle,Margin=new Thickness(0,0,0,6)};
                    System.Windows.Automation.AutomationProperties.SetName(item,label);
                    item.MouseLeftButtonUp+=delegate{list.SelectedItem=item;go();};list.Items.Add(item);
                }
                list.SelectedIndex=list.Items.Count>0?0:-1;
                empty.Visibility=list.Items.Count==0?Visibility.Visible:Visibility.Collapsed;
            };
            box.TextChanged+=delegate{filter();};filter();
            dialog.PreviewKeyDown+=(s,e)=>{
                if(e.Key==System.Windows.Input.Key.Escape)dialog.Close();
                else if(e.Key==System.Windows.Input.Key.Enter && !close.IsKeyboardFocused)go();
                else if(e.Key==System.Windows.Input.Key.Down||e.Key==System.Windows.Input.Key.Up){
                    if(list.Items.Count>0){
                        list.SelectedIndex=Math.Max(0,Math.Min(list.Items.Count-1,list.SelectedIndex+(e.Key==System.Windows.Input.Key.Down?1:-1)));
                        list.ScrollIntoView(list.SelectedItem);
                    }
                }else return;
                e.Handled=true;
            };
            dialog.Loaded+=delegate{box.Focus();};dialog.ShowDialog();
        }
        private int _settingsIndex;
        private Button[] _settingsButtons;
        private FrameworkElement[] _settingsViews;
        private ScrollViewer _settingsScroll;
        private ComboBox _modelPicker, _quickMode;
        private TextBlock _methodTitle;
        private InstallSigningMode CurrentMode { get { return (InstallSigningMode)_quickMode.SelectedIndex; } }

        private void UpdateCar()
        {
            if (_car == null) return;
            int detected = _selectedSerial == null ? -1 : DetectModel(_reportedModel);
            int manual = Array.IndexOf(Models, _settings.Vehicle);
            int i = detected >= 0 ? detected : manual;
            _car.Source = Sketch(i < 0 ? 0 : i);
            _carName.Text = i < 0 ? T("PreviewCar") + "  ·  Qiyuan A05" : (detected < 0 ? T("PreviewCar")+"  ·  " : "")+Models[i];
            _car.Opacity = i < 0 ? 0.88 : 1;
            if (_preview != null) _preview.Source = manual < 0 ? _car.Source : Sketch(manual);
        }

        private TextBlock Caption(string key)
        {
            return new TextBlock { Text=T(key), FontFamily=new FontFamily(Theme.MonoFont),
                FontSize=Theme.Type.Small, FontWeight=FontWeights.Bold, Foreground=BrushHex("Accent"),
                VerticalAlignment=VerticalAlignment.Center };
        }

        private Border Surface(UIElement child)
        {
            return new Border { Child=child, Background=BrushHex("Surface"), BorderBrush=BrushHex("Border"),
                BorderThickness=new Thickness(1), CornerRadius=new CornerRadius(Theme.Layout.CardRadius), Padding=new Thickness(16,12,16,12) };
        }

        private void AttachControls()
        {
            _connectBtn.Margin=new Thickness(0);
            _deviceCombo.Margin=new Thickness(0,6,0,7);
            _deviceInfoText.TextWrapping=TextWrapping.Wrap;

            _deviceInfoText.SetBinding(ToolTipProperty,new System.Windows.Data.Binding("Text"){Source=_deviceInfoText});
            _statusText.MaxWidth=155;
            _statusText.SetBinding(ToolTipProperty,new System.Windows.Data.Binding("Text"){Source=_statusText});
            _deviceInfoText.FontSize=13;_deviceInfoText.Foreground=BrushHex("TextSecondary");_deviceInfoText.MaxHeight=56;
            _deviceInfoText.TextTrimming=TextTrimming.CharacterEllipsis;
            _connection.Children.Add(_statusStack);
            _connection.Children.Add(_deviceCombo);
            var buttons=new Grid();
            buttons.ColumnDefinitions.Add(new ColumnDefinition());
            buttons.ColumnDefinitions.Add(new ColumnDefinition());
            _checkUsb=MakeSecondaryButton("",4,6);
            _checkUsb.Click+=async delegate{await ConnectSelectedDeviceAsync();};
            _refreshBtn.Padding=new Thickness(2,6,2,6);_checkUsb.Margin=new Thickness(5,0,0,0);
            Grid.SetColumn(_checkUsb,1);
            buttons.Children.Add(_refreshBtn);buttons.Children.Add(_checkUsb);
            _connection.Children.Add(buttons);
            _connectBtn.Margin=new Thickness(0,7,0,0);
            _connection.Children.Add(_connectBtn);
            _connection.Margin=new Thickness(0,14,0,14);
            var panel=Surface(_connection);panel.Padding=new Thickness(10,0,10,0);panel.Margin=new Thickness(0,8,0,12);
            _railDevice.Children.Add(panel);
        }

        private Border _overviewHost;
        private ScrollViewer _homePage;
        private TextBlock _installHeading;
        private Grid _pageHost;
        private StackPanel _railDevice;
        private TextBlock _railTitle,_headerLocale; private string _androidRelease;
        private TextBlock DashLabel(string value,int size,string color="TextPrimary",bool mono=false)
        {
            return new TextBlock{Text=value,FontSize=size,FontFamily=new FontFamily(mono?Theme.MonoFont:Theme.DisplayFont),
                FontWeight=size>=17?FontWeights.SemiBold:FontWeights.Normal,Foreground=BrushHex(color),
                TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center};
        }
        private Button DashAction(string label,int tab,bool primary=false)
        {
            var b=MakeSecondaryButton(label,17,8);
            if(primary)b.Style=DarkTheme.CreateButtonStyle(true,Theme.Layout.ControlRadius);
            b.MinHeight=40;b.FontSize=14;b.Click+=delegate{SwitchTab(tab);if(tab==4)SelectSettingsPage(4);};return b;
        }
        bool fetching;
        string MarketText(string az,string en,string ru){return StoreEntry.Local(_settings.Language,az,en,ru);}
        readonly ApkLabel.ZoneSelection queueZone=new ApkLabel.ZoneSelection(), storeZone=new ApkLabel.ZoneSelection();
        ComboBoxItem zoneOff;
        FrameworkElement ZoneOptions(ApkLabel.ZoneSelection zone){
            var panel=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,12,0)};
            panel.Children.Add(DashLabel("Safezone 2.0",13));
            var model=new ComboBox{Width=155,MinHeight=36,Margin=new Thickness(10,0,8,0)};
            var off=new ComboBoxItem{Content=MarketText("Sönülü","Off","Выкл.")};model.Items.Add(off);model.Items.Add("Auto · USB");model.Items.Add(MarketText("Əl ilə","Custom","Вручную"));model.Items.Add("Vehicle Center · 149 px");
            foreach(var name in Models)model.Items.Add(name);
            if(zone==queueZone)zoneOff=off;
            var inset=new TextBox{Width=82,MinHeight=36,MaxLength=3,VerticalContentAlignment=VerticalAlignment.Center,ToolTip="1–320 px"};
            var unit=DashLabel(" px",13);
            model.SelectionChanged+=(o,e)=>{
                zone.Model=Math.Max(0,model.SelectedIndex);
                unit.Visibility=inset.Visibility=zone.Model==2||zone.Model>=4?Visibility.Visible:Visibility.Collapsed;
                inset.Text=zone.Top>0?zone.Top.ToString():"";
            };
            inset.TextChanged+=(o,e)=>{int value;zone.Top=int.TryParse(inset.Text,out value)?value:0;};
            model.SelectedIndex=zone.Model;
            panel.Children.Add(model);panel.Children.Add(inset);panel.Children.Add(unit);
            return panel;
        }
        bool onlyFit,onlyOffline;
        ScrollViewer BuildMarket(string marketQuery="",int marketKind=0,bool? marketOnline=null){
            var list=new StackPanel();
            int carApi=_selectedSerial==null||_profile==null?0:_profile.Api??0;
            string abis=carApi==0?"":_profile.Abis;
            if(carApi==0)onlyFit=false;
            Func<StoreEntry,bool> showEntry=app=>(!onlyFit||app.Fits(carApi,abis))&&(!onlyOffline||app.Cached!=null);
            var cards=new System.Collections.Generic.List<Action<string,int,string>>();
            var groups=new System.Collections.Generic.List<TextBlock>();
            var search=new TextBox{MinHeight=40,VerticalContentAlignment=VerticalAlignment.Center,FontSize=14};
            var category=new ComboBox{MinHeight=40,MinWidth=150,VerticalContentAlignment=VerticalAlignment.Center};
            foreach(var name in StoreEntry.Categories(_settings.Language))category.Items.Add(name);
            category.SelectedIndex=0;
            var caption=MarketText("Versiyaları yoxla","Check versions","Проверить версии");
            var result=DashLabel("",13,"TextSecondary");
            string packages="";
            Action filter=()=>{
                foreach(var update in cards)update(search.Text??"",category.SelectedIndex,packages);
                foreach(var group in groups)group.Visibility=(!onlyFit&&!onlyOffline&&string.IsNullOrWhiteSpace(search.Text)&&category.SelectedIndex==0)?Visibility.Visible:Visibility.Collapsed;
            };
            var check=MakeSecondaryButton(caption,12,7);
            check.Click+=async(sender,args)=>{
                if(_connecting||_isInstalling||fetching)return;
                var current=_selectedSerial;
                check.IsEnabled=false;
                try{
                    result.Text="…";result.Visibility=Visibility.Visible;
                    var response=await System.Threading.Tasks.Task.Run(()=>RunAdb("shell "+StoreEntry.Query,true,true,current));
                    if(current!=_selectedSerial)return;
                    packages=response.Item1==0?(response.Item2??""):"";
                }catch(Exception ex){packages="";AppendInstallLog(T("TagError"),ex.Message);}
                finally{check.IsEnabled=current==_selectedSerial;}
                result.Text=packages.Contains("versionCode:")?"":MarketText("Versiyalar oxunmadı","Could not read versions","Не удалось прочитать версии");
                filter();
            };
            var tools=new DockPanel{Margin=new Thickness(0,0,8,12)};
            check.MinHeight=40;DockPanel.SetDock(check,Dock.Right);tools.Children.Add(check);
            category.Margin=new Thickness(10,0,10,0);DockPanel.SetDock(category,Dock.Right);tools.Children.Add(category);
            var field=new Grid();field.Children.Add(search);
            var hint=DashLabel(T("AppsSearch"),13,"TextSecondary");hint.IsHitTestVisible=false;hint.Margin=new Thickness(12,0,8,0);field.Children.Add(hint);
            tools.Children.Add(field);list.Children.Add(tools);
            search.TextChanged+=(o,e)=>{hint.Visibility=search.Text.Length==0?Visibility.Visible:Visibility.Collapsed;filter();};
            category.SelectionChanged+=(o,e)=>filter();
            check.IsEnabled=!string.IsNullOrEmpty(_selectedSerial)&&!_connecting&&!_isInstalling;
            DisabledHint(check,T("DeviceRequiredMsg"));
            list.Children.Add(result);
            var zone=ZoneOptions(storeZone);zone.Margin=new Thickness(0,0,16,0);
            var snapshot=StoreEntry.Catalog;
                var entries=StoreEntry.Read(_settings.Language).ToList();
                var refreshLabel=MarketText("Kataloqu yenilə","Refresh catalog","Обновить каталог");
                var sync=MakeSecondaryButton(refreshLabel,12,7);
                sync.MinHeight=40;sync.HorizontalAlignment=HorizontalAlignment.Left;
                var filters=new WrapPanel{Margin=new Thickness(0,0,8,16)};
                sync.Margin=new Thickness(0,0,16,0);filters.Children.Add(zone);filters.Children.Add(sync);
                var fit=new CheckBox{Content=MarketText("Uyğun","Compatible","Совместимые"),IsEnabled=carApi>0,IsChecked=onlyFit,Foreground=BrushHex("TextPrimary"),VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,16,0)};
                var local=new CheckBox{Content=MarketText("Oflayn","Offline","Офлайн"),IsChecked=onlyOffline,Foreground=BrushHex("TextPrimary"),VerticalAlignment=VerticalAlignment.Center};
                fit.Click+=(o,e)=>{onlyFit=fit.IsChecked==true;filter();};
                local.Click+=(o,e)=>{onlyOffline=local.IsChecked==true;filter();};
                filters.Children.Add(fit);filters.Children.Add(local);list.Children.Add(filters);
                Func<bool,System.Threading.Tasks.Task> refresh=async manual=>{
                    sync.IsEnabled=false;sync.Content="…";
                    bool ok=await System.Threading.Tasks.Task.Run(()=>StoreEntry.Refresh(manual));
                    sync.IsEnabled=true;sync.Content=refreshLabel+(ok?"  ✓":"  ·  "+MarketText("Lokal","Local","Локально"));
                    if(snapshot!=StoreEntry.Catalog&&_currentTabIndex==6&&list.IsLoaded){
                        _overviewHost.Child=BuildMarket(search.Text,category.SelectedIndex,ok);
                    }
                };
                sync.Click+=async(o,e)=>await refresh(true);
                sync.Loaded+=async(o,e)=>{if(StoreEntry.Due)await refresh(false);};
                if(marketOnline.HasValue)sync.Content=refreshLabel+(marketOnline.Value?"  ✓":"  ·  "+MarketText("Lokal","Local","Локально"));
                search.Text=marketQuery;category.SelectedIndex=marketKind;
                bool featured=false;int i=0;
                foreach(var entry in entries){
                if(i==0||featured!=(entry.Category==1)){
                    var group=DashLabel(entry.Category==1?"735   /   "+MarketText("Bizim tətbiqlər","Our apps","Наши приложения"):MarketText("Digər tətbiqlər","More apps","Другие приложения"),15,"TextPrimary");
                    group.Margin=new Thickness(0,i==0?0:12,0,12);list.Children.Add(group);groups.Add(group);
                }
                var body=new StackPanel();
                var title=new DockPanel();
                var meta=DashLabel(entry.Source+"  ·  "+entry.Version+entry.Offline(_settings.Language),13,"TextSecondary");
                var source=new Border{VerticalAlignment=VerticalAlignment.Center,Child=meta};
                source.ToolTip=entry.Url;DockPanel.SetDock(source,Dock.Right);title.Children.Add(source);
                var bitmap=new BitmapImage();
                using(var stream=entry.Icon()){bitmap.BeginInit();bitmap.CacheOption=BitmapCacheOption.OnLoad;bitmap.StreamSource=stream;bitmap.EndInit();bitmap.Freeze();}
                var icon=new Image{Source=bitmap,Width=40,Height=40,Margin=new Thickness(0,0,12,0)};
                title.Children.Add(icon);title.Children.Add(DashLabel(entry.Name,18));body.Children.Add(title);
                var summary=entry.Description+(entry.Manual?MarketText("  ·  APK faylını seç","  ·  Select the APK file","  ·  Выберите APK"):"");
                var desc=DashLabel(summary,14,"TextSecondary");desc.TextWrapping=TextWrapping.Wrap;
                desc.Margin=new Thickness(0,8,0,16);body.Children.Add(desc);
                var actions=new WrapPanel();
                var add=MakeSecondaryButton(MarketText("+ Növbəyə əlavə et","+ Add to queue","+ В очередь"),14,8);
                var install=MakeSecondaryButton(MarketText("Changan imzası ilə quraşdır","Install with Changan signing","Установить с подписью Changan"),14,8);
                install.IsEnabled=!String.IsNullOrEmpty(_selectedSerial)&&!_connecting&&!_isInstalling;
                DisabledHint(install,_isInstalling?T("InstallingBtn"):_connecting?T("Connecting"):T("DeviceRequiredMsg"));
                add.MinHeight=install.MinHeight=40;
                install.Style=DarkTheme.CreateButtonStyle(true,Theme.Layout.ControlRadius);add.Margin=new Thickness(0,0,8,8);install.Margin=new Thickness(0,0,0,8);
                add.Click+=async(s,e)=>await FetchApp(entry,false,desc);
                install.Click+=async(s,e)=>await FetchApp(entry,true,desc);
                actions.Children.Add(add);actions.Children.Add(install);body.Children.Add(actions);
                var detail=DashLabel(entry.Detail(_settings.Language,carApi,abis),14,"TextSecondary");
                detail.TextTrimming=TextTrimming.None;detail.TextWrapping=TextWrapping.Wrap;
                detail.Margin=new Thickness(0,12,0,0);detail.Visibility=Visibility.Collapsed;
                var more=MakeSecondaryButton(MarketText("Ətraflı","Details","Подробнее"),12,8);
                more.MinHeight=40;more.Margin=new Thickness(0,0,8,8);
                var save=MakeSecondaryButton(entry.CacheAction(_settings.Language),12,8);
                save.Visibility=Visibility.Collapsed;save.HorizontalAlignment=HorizontalAlignment.Left;
                save.MinHeight=40;save.Margin=new Thickness(0,12,0,0);
                more.Click+=(o,e)=>{save.Visibility=detail.Visibility=detail.IsVisible?Visibility.Collapsed:Visibility.Visible;};
                save.Click+=async(o,e)=>{
                    if(fetching||_isInstalling||_connecting)return;
                    try{
                        if(entry.Cached==null)await FetchApp(entry,false,desc,true);
                        else entry.RemoveCache(_selectedApkPaths,_settings.Language);
                        save.Content=entry.CacheAction(_settings.Language);
                        meta.Text=entry.Source+"  ·  "+entry.Version+entry.Offline(_settings.Language);
                        filter();
                    }catch(Exception ex){SetTerminal(true);AppendInstallLog(T("TagError"),ex.Message);}
                };
                actions.Children.Insert(0,more);body.Children.Add(detail);body.Children.Add(save);
                var card=Surface(body);card.Margin=new Thickness(0,0,8,12);card.Padding=new Thickness(20,16,20,16);
                i++;featured=entry.Category==1;
                list.Children.Add(card);
                cards.Add((queryText,kind,reply)=>{
                    card.Visibility=(showEntry(entry)&&entry.Matches(queryText,kind))?Visibility.Visible:Visibility.Collapsed;
                    string state=entry.State(reply,_settings.Language);
                    desc.Text=state==""?summary:state+"  ·  "+summary;
                });
            }
            var empty=DashLabel(T("AppsEmpty"),15,"TextSecondary");
            list.Children.Add(empty);
            cards.Add((q,k,r)=>{empty.Visibility=(!entries.Any(app=>showEntry(app)&&app.Matches(q,k)))?Visibility.Visible:Visibility.Collapsed;result.Visibility=(result.Text!="")?Visibility.Visible:Visibility.Collapsed;});
            filter();
            return new ScrollViewer{Content=list,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        }
        async System.Threading.Tasks.Task FetchApp(StoreEntry entry,bool direct,TextBlock progress,bool saveOnly=false){
            if(fetching||_isInstalling||_connecting)return;
            var serial=_selectedSerial;
            string connect=MarketText("Cihazı qoş və yenidən cəhd et.","Connect the device and retry.","Подключите устройство и повторите.");
            if(direct&&String.IsNullOrEmpty(serial)){AppendInstallLog(T("TagError"),connect);return;}
            SetTerminal(true);fetching=true;_overviewHost.IsEnabled=false;
            try{
                string selected=null;
                if(entry.Manual&&entry.Cached==null){
                    var choice=MessageBox.Show(this,MarketText("APKMirror açılsın? Fayl artıq varsa, Xeyr seç.","Open APKMirror? Choose No to select an existing file.","Открыть APKMirror? Нажмите «Нет», чтобы выбрать файл."),entry.Name+" "+entry.Version,MessageBoxButton.YesNoCancel);
                    if(choice==MessageBoxResult.Cancel)return;
                    if(choice==MessageBoxResult.Yes)System.Diagnostics.Process.Start(entry.Url);
                    var picker=new Microsoft.Win32.OpenFileDialog{Filter="APK|*.apk",Title=entry.Name+" "+entry.Version};
                    if(picker.ShowDialog(this)!=true)return;
                    selected=picker.FileName;
                }
                AppendInstallLog(T("TagInfo"),entry.Name+"  ·  "+entry.Source+"  ↓  SHA-256");
                var previous=progress.Text;string file;
                try{file=await System.Threading.Tasks.Task.Run(()=>entry.Fetch(selected,p=>Dispatcher.Invoke(()=>{progress.Text=entry.Name+"   "+p;})));}
                finally{progress.Text=previous;}
                if(saveOnly){AppendInstallLog(T("TagInfo"),entry.Name+entry.Offline(_settings.Language));return;}
                if(!direct){AddSelectedApks(new[]{file});SwitchTab(0);return;}
                if(serial!=_selectedSerial||_isInstalling||_connecting)throw new InvalidOperationException(connect);
                if(MessageBox.Show(this,entry.Name+" "+entry.Version+"  →  "+serial+"\n"+MarketText("Changan imzası ilə quraşdırılsın?","Install with the Changan signature?","Установить с подписью Changan?"),T("Market"),MessageBoxButton.YesNo)==MessageBoxResult.Yes && serial==_selectedSerial)
                    await InstallBatchAsync(file);
            }catch(Exception ex){AppendInstallLog(T("TagError"),entry.Name+" · "+ex.Message);}
            finally{fetching=false;_overviewHost.IsEnabled=true;}
        }
        private static void DisabledHint(Button button,string text){
            ToolTipService.SetShowOnDisabled(button,true);
            button.ToolTip=button.IsEnabled?null:text;
        }
        private void ShowOverview()
        {
            if(_homePage==null||_carName==null)return;
            bool home=_currentTabIndex==5,shop=_currentTabIndex==6;
            bool connected=_selectedSerial!=null && !_connecting;
            _checkUsb.Content=_settings.Language=="az"?"Yoxla":_settings.Language=="ru"?"Проверить":"Check";
            _connectBtn.IsEnabled=!_connecting&&!_isInstalling&&_deviceCombo.SelectedItem!=null;
            _checkUsb.IsEnabled=!_connecting&&!_isInstalling&&_deviceCombo.SelectedItem!=null;
            var reason=_connecting||_isInstalling?MarketText("Əməliyyatın bitməsini gözlə","Wait for the operation to finish","Дождитесь завершения операции"):T("ConnectHint");
            DisabledHint(_checkUsb,reason);DisabledHint(_connectBtn,reason);
            if(!_connecting)_connectBtn.Content=MakeButtonContent(IconLink,connected?(_settings.Language=="az"?"Ayır":_settings.Language=="ru"?"Отключить":"Disconnect"):T("Connect"));
            bool status=_currentTabIndex==2||_currentTabIndex==3;
            _installBox.Visibility=!status&&_currentTabIndex!=1?Visibility.Visible:Visibility.Collapsed;
            _signerBox.Visibility=_currentTabIndex==1?Visibility.Visible:Visibility.Collapsed;
            _statusBox.Visibility=status?Visibility.Visible:Visibility.Collapsed;
            if(status){
                _logTitle.Text=T("ConsoleTitle");_copyStatus.Content=T("CopyLogs");
                _pageLog.SetBinding(TextBlock.TextProperty,new System.Windows.Data.Binding("Text"){Source=_currentTabIndex==2?_appsStatusText:_toolsStatusText});
            }
            bool heading=_currentTabIndex>=1 && _currentTabIndex<=4 && (ActualHeight>0?ActualHeight:Height)>=790;
            _pageHeading.Visibility=heading?Visibility.Visible:Visibility.Collapsed;
            if(heading)_pageHeading.Text=_tabTexts[_currentTabIndex].Text;
            foreach(FrameworkElement section in new FrameworkElement[]{_signerPanel,_appsPanel,_toolsPanel,_settingsPanel})
                section.Margin=new Thickness(0,heading?54:0,0,0);
            _queueHeader.FontFamily=new FontFamily(Theme.DisplayFont);_queueHeader.Foreground=BrushHex("TextPrimary");_queueHeader.FontSize=18;_queueHeader.Text=T("QueueName");
            _installHeading.Text=T(shop?"Market":"TabInstall");_installHeading.FontSize=27;
            _homePage.Visibility=home?Visibility.Visible:Visibility.Collapsed;
            _pageHost.Margin=new Thickness(Width>=1240?36:20,20,Width>=1240?36:20,12);
            _dropZoneBorder.Visibility=shop?Visibility.Collapsed:Visibility.Visible;
            _overviewHost.Visibility=shop?Visibility.Visible:Visibility.Collapsed;
            bool online=connected && _profile!=null;
            bool preview=!online && demo;
            var p=online?_profile:preview?DeviceProfile.Preview():null;
            string model=(_carName.Text??"").Split('·').Last().Trim();
            if(online&&DetectModel(_reportedModel)<0)model=_reportedModel;
            if(shop)_overviewHost.Child=BuildMarket();
            if(!home)return;
            bool wide=(ActualWidth>0?ActualWidth:Width)>=1240 && (ActualHeight>0?ActualHeight:Height)>=850;
            var stack=new StackPanel();
            var title=new Grid{Height=38,Margin=new Thickness(0,0,0,18)};
            title.Children.Add(DashLabel(T("Overview"),wide?31:27));
            stack.Children.Add(title);
            var hero=new Grid();
            hero.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(0.44,GridUnitType.Star)});
            hero.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(0.56,GridUnitType.Star)});
            var info=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            info.Children.Add(DashLabel("●  "+(preview?"DEMO":online?T("UsbOnline"):_connecting?T("Connecting"):_deviceCombo.SelectedItem==null?T("NoDevicesDetected"):MarketText("Qoşulmayıb","Disconnected","Нет подключения")),13,online||preview?"Accent":"Danger",true));
            var name=DashLabel(online||preview?model:MarketText("USB bağlantısı","USB connection","USB-подключение"),online||preview?(wide?46:34):(wide?36:26));name.Margin=new Thickness(0,8,0,10);info.Children.Add(name);
            var details=DashLabel(preview?"Android 9   ·   API 28   ·   arm64-v8a":online?"Android "+_androidRelease+"   ·   API "+p.Api+"   ·   "+(p.Abis??"").Split(',')[0]:T("ConnectHint"),14,"TextSecondary");
            info.Children.Add(details);
            var actions=new WrapPanel{Margin=new Thickness(0,16,0,0)};
            if(!online&&!preview){
                hero.ColumnDefinitions[0].Width=new GridLength(0.56,GridUnitType.Star);
                hero.ColumnDefinitions[1].Width=new GridLength(0.44,GridUnitType.Star);
                details.TextWrapping=TextWrapping.Wrap;
            }
            var install=online||preview?DashAction(T("TabInstall")+"   ↗",0,true):DashAction(MarketText("USB təlimatı","USB guide","Инструкция USB"),4,true);actions.Children.Add(install);
            var store=DashAction(T("Market"),6);store.Margin=new Thickness(14,0,0,0);actions.Children.Add(store);info.Children.Add(actions);
            hero.Children.Add(info);
            var art=new Image{Stretch=Stretch.Uniform};
            RenderOptions.SetBitmapScalingMode(art,BitmapScalingMode.NearestNeighbor);
            art.SetBinding(Image.SourceProperty,new System.Windows.Data.Binding("Source"){Source=_car});
            Grid.SetColumn(art,1);hero.Children.Add(art);
            var card=Surface(hero);card.Height=wide?264:232;
            card.Background=BrushHex("Surface");
            card.Padding=new Thickness(32,20,24,20);stack.Children.Add(card);
            var row=new Grid{Height=140,Margin=new Thickness(-7,18,-7,18)};
            var values=DeviceProfile.Metrics(p);
            string[] keys={"Disk","Memory","ScreenLabel"};
            for(int j=0;j<3;j++){
                row.ColumnDefinitions.Add(new ColumnDefinition());
                var group=new StackPanel();
                var caption=new StackPanel{Orientation=Orientation.Horizontal};
                caption.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse(DeviceProfile.LineIcons[7+j]),Width=18,Height=17,Stretch=Stretch.Uniform,Stroke=BrushHex("Accent"),StrokeThickness=1.5,Margin=new Thickness(0,0,12,0)});
                caption.Children.Add(DashLabel(T(keys[j]),15));group.Children.Add(caption);
                var value=DashLabel(values[j],wide?26:22);value.Margin=new Thickness(0,10,0,10);group.Children.Add(value);
                if(j==0){
                    if(p!=null&&p.TotalKiB>0&&p.FreeKiB.HasValue){
                        value.Text=values[0].Replace(" GiB","")+" / "+(p.TotalKiB.Value/1048576.0).ToString("0.#")+" GiB";
                        group.Children.Add(new ProgressBar{Height=6,Margin=new Thickness(0,10,0,0),Maximum=p.TotalKiB.Value,Value=p.FreeKiB.Value,Foreground=BrushHex("Accent")});
                    }else group.Children.Add(DashLabel(T("ProfileFree"),13,"TextSecondary"));
                }else group.Children.Add(DashLabel(j==1?T("TotalRam"):p!=null&&p.Dpi.HasValue?p.Dpi+" DPI":"—",13,"TextSecondary"));
                var tile=Surface(group);tile.Padding=new Thickness(21);tile.Margin=new Thickness(7,0,7,0);
                Grid.SetColumn(tile,j);row.Children.Add(tile);
            }
            if(online||preview)stack.Children.Add(row);
            else{
                var steps=new StackPanel();
                string[] hints={
                    MarketText("Avtomobili USB məlumat kabeli ilə qoş.","Connect the car with a USB data cable.","Подключите автомобиль USB-кабелем для передачи данных."),
                    MarketText("USB sazlamasını aktiv et və icazə sorğusunu təsdiqlə.","Enable USB debugging and approve the authorization prompt.","Включите отладку по USB и подтвердите запрос доступа."),
                    MarketText("Siyahını yenilə, cihazı seç və qoşul.","Refresh the list, select a device and click Connect.","Обновите список, выберите устройство и нажмите «Подключить».")};
                for(int i=0;i<hints.Length;i++){
                    var step=DashLabel((i+1)+"    "+hints[i],14,"TextSecondary");step.TextWrapping=TextWrapping.Wrap;step.Margin=new Thickness(0,4,0,4);steps.Children.Add(step);
                }
                var help=Surface(steps);help.Margin=new Thickness(0,16,0,16);stack.Children.Add(help);
            }
            var q=new DockPanel();var open=DashAction(T("OpenQueue")+"   →",0);open.VerticalAlignment=VerticalAlignment.Center;
            DockPanel.SetDock(open,Dock.Right);q.Children.Add(open);
            var count=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            count.Children.Add(DashLabel(T("QueueName"),18));
            count.Children.Add(DashLabel(_selectedApkPaths.Count+" "+T("FileUnit")+(_selectedApkPaths.Count==0?"":"   ·   "+_selectedFileSize.Text),13,"TextSecondary"));
            var queueIcon=new Border{Width=48,Height=48,CornerRadius=new CornerRadius(12),Background=BrushHex("AccentSoft"),Margin=new Thickness(0,0,16,0),
                Child=new System.Windows.Shapes.Path{Data=Geometry.Parse(DeviceProfile.LineIcons[0]),Width=18,Height=18,Stroke=BrushHex("Accent"),StrokeThickness=1.6,Stretch=Stretch.Uniform}};
            q.Children.Add(queueIcon);q.Children.Add(count);var queue=Surface(q);queue.Height=97;queue.Padding=new Thickness(21,0,21,0);stack.Children.Add(queue);
            _homePage.Content=stack;
        }

        private Grid BuildInstallPanel()
        {
            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition{Height=new GridLength(56)});
            var banner=new DockPanel{Margin=new Thickness(0,0,0,14)};
            _installHeading=DashLabel("",27);banner.Children.Add(_installHeading);grid.Children.Add(banner);
            grid.RowDefinitions.Add(new RowDefinition { Height=new GridLength(1,GridUnitType.Star), MinHeight=306 });
            var top = new Grid();
            top.ColumnDefinitions.Add(new ColumnDefinition());
            Grid.SetRow(top,1);grid.Children.Add(top);
            _carName=Caption("AutoModel");
            _car=new Image();
            _connection=new StackPanel();
            AttachControls();
            _overviewHost=new Border();top.Children.Add(_overviewHost);

            var right = new DockPanel();
            _dropZoneBorder = Surface(right);
            _dropZoneBorder.Padding=new Thickness(0);_dropZoneBorder.BorderThickness=new Thickness(0);_dropZoneBorder.Background=Brushes.Transparent;
            _dropZoneBorder.AllowDrop=true;
            _dropZoneBorder.DragOver += (s,e)=> { _dropZoneBorder.BorderBrush=BrushHex("Accent"); e.Effects=DragDropEffects.Copy; e.Handled=true; };
            _dropZoneBorder.DragLeave += (s,e)=> _dropZoneBorder.BorderBrush=BrushHex("Border");
            _dropZoneBorder.Drop += OnInstallApkDrop;
             top.Children.Add(_dropZoneBorder);
            var head = new DockPanel();
            _browseApkBtn=MakeSecondaryButton("",12,5);
            _browseApkBtn.Click+=(s,e)=>BrowseInstallApks();
            DockPanel.SetDock(_browseApkBtn,Dock.Right); head.Children.Add(_browseApkBtn);
            var zone=ZoneOptions(queueZone);DockPanel.SetDock(zone,Dock.Right);head.Children.Add(zone);
            _queueHeader=Caption("Queue"); head.Children.Add(_queueHeader);
            _browseApkBtn.Style=DarkTheme.CreateButtonStyle(true,Theme.Layout.ControlRadius);_browseApkBtn.MinHeight=40;
            _queueHeader.VerticalAlignment=VerticalAlignment.Center;
            var topCard=Surface(head);topCard.Padding=new Thickness(21,16,21,16);topCard.Margin=new Thickness(0,0,0,12);
            DockPanel.SetDock(topCard,Dock.Top);right.Children.Add(topCard);
            var options=new DockPanel();
            var optionCard=Surface(options);optionCard.Padding=new Thickness(21,12,21,12);DockPanel.SetDock(optionCard,Dock.Bottom);right.Children.Add(optionCard);
            _installBtn=MakePrimaryIconButton(IconInstall,"",18,8);
            _installBtn.HorizontalAlignment=HorizontalAlignment.Stretch;
            _installBtn.MinHeight=40;
            _installBtn.IsEnabled=false;
            _installBtn.Click+=async(s,e)=>await OnInstallApkAsync();
            DockPanel.SetDock(_installBtn,Dock.Bottom); options.Children.Add(_installBtn);
            var checks=new WrapPanel { Margin=new Thickness(0,6,0,8) };
            _optGrantPerms=MakeCheckBox(true); _optReinstall=MakeCheckBox(true);
            checks.Children.Add(_optGrantPerms); checks.Children.Add(_optReinstall);
            DockPanel.SetDock(checks,Dock.Bottom); options.Children.Add(checks);
            var method=new DockPanel {Margin=new Thickness(0,5,0,0)};
            _quickMode=new ComboBox { Width=238,MinHeight=Theme.Layout.ControlHeight, VerticalContentAlignment=VerticalAlignment.Center };
            for (int i=0;i<5;i++) _quickMode.Items.Add(new ComboBoxItem());
            _quickMode.SelectedIndex=(int)_settings.SigningMode;
            DockPanel.SetDock(_quickMode,Dock.Right);method.Children.Add(_quickMode);
            _methodTitle=Caption("Method");
            _methodTitle.FontFamily=new FontFamily(Theme.BodyFont);
            _methodTitle.Foreground=BrushHex("TextPrimary"); _methodTitle.TextWrapping=TextWrapping.Wrap;
            method.Children.Add(_methodTitle);
            DockPanel.SetDock(method,Dock.Bottom); options.Children.Add(method);
            var summary=new DockPanel();
            _clearFilesBtn=MakeSecondaryButton("",10,3);
            _clearFilesBtn.Click+=(s,e)=>ClearSelectedApks();
            DockPanel.SetDock(_clearFilesBtn,Dock.Right); summary.Children.Add(_clearFilesBtn);
            _selectedFileSize=Caption("Queue"); _selectedFileSize.Foreground=BrushHex("TextSecondary");
            _selectedFileSize.Margin=new Thickness(10,0,8,0);
            DockPanel.SetDock(_selectedFileSize,Dock.Right); summary.Children.Add(_selectedFileSize);
            _selectedFileName=Caption("Queue"); _selectedFileName.TextTrimming=TextTrimming.CharacterEllipsis;
            summary.Children.Add(_selectedFileName);
            _fileSelectedCard=new Border { Child=summary, Visibility=Visibility.Collapsed };
            DockPanel.SetDock(_fileSelectedCard,Dock.Bottom);right.Children.Add(_fileSelectedCard);
            var area=_queueArea=new Grid { Margin=new Thickness(0,7,0,6), Background=Brushes.Transparent };
            area.MouseLeftButtonUp+=(s,e)=>{
                if(_selectedApkPaths.Count!=0||_isInstalling)return;
                e.Handled=true;
                BrowseInstallApks();
            };
            var empty=new StackPanel { VerticalAlignment=VerticalAlignment.Center };
            var frame=new System.Windows.Shapes.Rectangle{Stroke=BrushHex("TextSecondary"),Opacity=.45,StrokeDashArray=new DoubleCollection{5,4},RadiusX=14,RadiusY=14,Margin=new Thickness(1,6,1,6),IsHitTestVisible=false};
            frame.SetBinding(VisibilityProperty,new System.Windows.Data.Binding("Visibility"){Source=empty});area.Children.Add(frame);
            empty.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse("M12,17 V3 M5,10 L12,3 19,10 M3,16 V22 H21 V16"),Stroke=BrushHex("Accent"),StrokeThickness=2,Width=26,Height=26,Stretch=Stretch.Uniform,Margin=new Thickness(0,0,0,12)});
            _dropTitleText=Caption("DropTitle"); _dropSubtitleText=Caption("DropSubtitle");
            foreach(var t in new[]{_dropTitleText,_dropSubtitleText})
            {
                t.TextAlignment=TextAlignment.Center; t.TextWrapping=TextWrapping.Wrap;
                t.FontFamily=new FontFamily(Theme.BodyFont); t.Foreground=BrushHex("TextSecondary");
                empty.Children.Add(t);
            }
            _dropSubtitleText.Margin=new Thickness(0,5,0,0); _dropSubtitleText.FontWeight=FontWeights.Normal;
            area.Children.Add(empty);
            _queueRows=new StackPanel();
            area.Children.Add(new ScrollViewer{Content=_queueRows,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
            right.Children.Add(area);
            var logBox=MakeTerminalBox(out _installOutputHeader,out _copyInstallLogBtn,out _installScroll,out _installLog);
            _copyInstallLogBtn.Click+=(s,e)=>CopyToClipboard(_installLog.Text,_copyInstallLogBtn);
            _installBox=logBox;
            return grid;
        }

        private void ShowInspector(string file)
        {
            if (_isInstalling) return;
            var dlg = new Window {
                Owner=this, Title=T("Inspector"), Width=580, Height=550, MinWidth=350, MinHeight=250,
                WindowStartupLocation=WindowStartupLocation.CenterOwner, ShowInTaskbar=false,
                Background=BrushHex("#131627"), Foreground=BrushHex("TextPrimary")
            };
            var panel=new DockPanel { Margin=new Thickness(18) };
            var title=new TextBlock { Text=Path.GetFileName(file), FontFamily=new FontFamily(Theme.DisplayFont),
                FontSize=Theme.Type.Display, FontWeight=FontWeights.Bold, Foreground=BrushHex("Accent"),
                TextTrimming=TextTrimming.CharacterEllipsis, Margin=new Thickness(0,0,0,12) };
            DockPanel.SetDock(title,Dock.Top);panel.Children.Add(title);
            var close=MakeSecondaryButton(T("ApkClose"),14,6);
            close.IsCancel=true;
            close.HorizontalAlignment=HorizontalAlignment.Right;
            close.Margin=new Thickness(0,12,0,0);
            DockPanel.SetDock(close,Dock.Bottom);panel.Children.Add(close);
            var text=new TextBox { IsReadOnly=true, Text="…", AcceptsReturn=true, TextWrapping=TextWrapping.Wrap,
                FontFamily=new FontFamily(Theme.MonoFont), FontSize=Theme.Type.Body,
                Background=BrushHex("#131627"), Foreground=BrushHex("TextPrimary"),
                Padding=new Thickness(10), VerticalContentAlignment=VerticalAlignment.Top,
                VerticalScrollBarVisibility=ScrollBarVisibility.Auto };
            panel.Children.Add(text);
            dlg.Content=panel;
            dlg.Loaded+=async (s,e)=>{
                try {
                    var info=await System.Threading.Tasks.Task.Run(()=>ApkLabel.Inspect(file));
                    title.Text=info.Label;
                    text.Text=info.Report(T);
                    if(!dlg.IsVisible)return;
                    var fit=await CheckPackage(info,_selectedSerial);
                    text.Text=fit.Report(T)+"\n\n"+info.Report(T);
                } catch(Exception) { text.Text=T("ApkInvalid"); }
            };
            dlg.ShowDialog();
        }
        private void DrawQueue()
        {
            _queueRows.Children.Clear();
            _queueArea.Cursor=_selectedApkPaths.Count==0?System.Windows.Input.Cursors.Hand:null;
            ((StackPanel)_dropTitleText.Parent).Visibility=_selectedApkPaths.Count==0 ? Visibility.Visible : Visibility.Collapsed;
            foreach (string file in _selectedApkPaths)
            {
                var row=new DockPanel { Margin=new Thickness(0,2,0,2) };
                var remove=MakeSecondaryButton("×",9,2);
                remove.ToolTip=T("RemoveFile");
                remove.Click+=(s,e)=> { if (!_isInstalling) { _selectedApkPaths.Remove(file); RefreshSelectedFilesUi(); } };
                DockPanel.SetDock(remove,Dock.Right); row.Children.Add(remove);
                var inspect=MakeSecondaryButton(T("Inspect"),10,2);
                inspect.ToolTip=T("Inspector");
                inspect.Margin=new Thickness(0,0,6,0);
                inspect.Click+=(s,e)=>ShowInspector(file);
                DockPanel.SetDock(inspect,Dock.Right);row.Children.Add(inspect);
                var size=Caption("Queue"); size.Foreground=BrushHex("TextSecondary");
                size.Margin=new Thickness(10,0,12,0);
                size.Text=(new FileInfo(file).Length/1048576.0).ToString("0.##")+" MB";
                DockPanel.SetDock(size,Dock.Right);row.Children.Add(size);
                row.Children.Add(new TextBlock { Text=Path.GetFileName(file), ToolTip=file, VerticalAlignment=VerticalAlignment.Center,
                    TextTrimming=TextTrimming.CharacterEllipsis, Foreground=BrushHex("TextPrimary"), FontSize=Theme.Type.Body });
                var fileCard=Surface(row);fileCard.Margin=new Thickness(0,0,0,10);fileCard.Padding=new Thickness(20,14,20,14);_queueRows.Children.Add(fileCard);
            }
        }

        private void RefreshSettingsLabels()
        {
            if(_settingsButtons==null)return;
            bool az=_settings.Language=="az",ru=_settings.Language=="ru";
            string[] labels={T("BackGeneral"),T("Themes"),az?"Yeniləmələr":ru?"Обновления":"Updates",
                az?"Diaqnostika":ru?"Диагностика":"Diagnostics",az?"USB təlimatı":ru?"Инструкция USB":"USB guide"};
            for(int i=0;i<labels.Length;i++)_settingsButtons[i].Content=labels[i];
        }

        private void SelectSettingsPage(int index)
        {
            _settingsIndex=index;
            for(int i=0;i<_settingsButtons.Length;i++){
                _settingsButtons[i].Foreground=BrushHex(i==index?"Accent":"TextPrimary");
                _settingsButtons[i].Background=BrushHex(i==index?"AccentSoft":"Surface");
                _settingsViews[i].Visibility=i==index?Visibility.Visible:Visibility.Collapsed;
            }
            _settingsScroll.ScrollToTop();
        }

        private Grid BuildThemePage(ScrollViewer scroll,StackPanel stack,Border updates,Border diagnostics,Border guide)
        {
            _general=stack;
            _settingsScroll=scroll;
            var pages=new Grid{ClipToBounds=true};
            pages.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
            pages.RowDefinitions.Add(new RowDefinition());
            var menu=new WrapPanel();
            _settingsButtons=new Button[5];
            for(int i=0;i<_settingsButtons.Length;i++){
                int index=i;
                var button=MakeSecondaryButton("",10,8);
                button.HorizontalAlignment=HorizontalAlignment.Stretch;
                button.HorizontalContentAlignment=HorizontalAlignment.Left;
                button.Margin=new Thickness(3);button.MinHeight=36;
                button.Click+=delegate{SelectSettingsPage(index);};
                _settingsButtons[i]=button;menu.Children.Add(button);
            }
            RefreshSettingsLabels();
            var rail=Surface(menu);rail.Padding=new Thickness(9);rail.VerticalAlignment=VerticalAlignment.Top;rail.Margin=new Thickness(0,0,0,12);
            pages.Children.Add(rail);
            _appearance=new StackPanel();
            _settingsViews=new FrameworkElement[]{_general,_appearance,updates,diagnostics,guide};
            var views=new Grid{Margin=new Thickness(0,0,6,12)};
            foreach(var view in _settingsViews){view.VerticalAlignment=VerticalAlignment.Top;views.Children.Add(view);}
            scroll.Content=views;Grid.SetRow(scroll,1);pages.Children.Add(scroll);
            var body=new StackPanel();
            body.Children.Add(MakeSettingRow(out _themeLabel,out _themeDesc,_themeCombo));
            var title=Caption("AccentColor");title.Margin=new Thickness(0,4,0,10);
            body.Children.Add(title);
            var swatches=new WrapPanel();
            foreach (string key in Theme.Accents)
            {
                int index=Array.IndexOf(Theme.Accents,key);
                var button=MakeSecondaryButton("",14,8);
                var contents=new StackPanel {Orientation=Orientation.Horizontal};
                contents.Children.Add(new Border {Width=15,Height=15,Background=BrushHex(Theme.Swatch(index)),
                    CornerRadius=new CornerRadius(2),Margin=new Thickness(0,0,9,0)});
                contents.Children.Add(new TextBlock{Text=T(key)+(_settings.Accent==key ? "   ✓" : "")});
                button.Content=contents;button.Margin=new Thickness(0,0,10,8);
                button.Click+=(s,e)=>{ _settings.Accent=key;_settings.Save(_baseDir);ApplyThemeChange(); };
                swatches.Children.Add(button);
            }
            body.Children.Add(swatches);
            var row=new WrapPanel();
            var hex=new TextBox{Width=116,MaxLength=7,Text=Theme.P.Accent,VerticalContentAlignment=VerticalAlignment.Center};
            var apply=MakeSecondaryButton("HEX  ✓",12,8);
            apply.Click+=delegate{
                if(!Regex.IsMatch(hex.Text,"^#[0-9a-fA-F]{6}$")){hex.Text=Theme.P.Accent;hex.SelectAll();return;}
                _settings.Accent=hex.Text;_settings.Save(_baseDir);ApplyThemeChange();
            };
            row.Children.Add(hex);row.Children.Add(apply);
            var import=MakeSecondaryButton(_settings.Language=="az"?"Görünüşü idxal et":_settings.Language=="ru"?"Импорт оформления":"Import appearance",12,8);
            import.Click+=delegate{
                var picker=new Microsoft.Win32.OpenFileDialog{Filter="Settings|*.json"};
                if(picker.ShowDialog(this)!=true)return;
                try{
                    var old=AppSettings.Load(_baseDir,picker.FileName);
                    _settings.Theme=old.Theme;_settings.Accent=old.Accent;_settings.Intro=old.Intro;_settings.Vehicle=old.Vehicle;
                    _settings.Save(_baseDir);ApplyThemeChange();
                }catch{MessageBox.Show(this,"Invalid settings JSON");}
            };
            hex.Margin=apply.Margin=import.Margin=new Thickness(0,0,10,8);
            row.Margin=new Thickness(0,2,0,8);
            row.Children.Add(import);body.Children.Add(row);
            var sample=MakeCheckBox(demo);sample.Content="Demo · Android 9";
            sample.Click+=delegate{demo=sample.IsChecked==true;SwitchTab(5);};
            body.Children.Add(sample);
            var intro=MakeCheckBox(_settings.Intro);intro.Content=T("StartupAnimation");
            sample.Margin=new Thickness(0,0,0,6);
            intro.Click+=(s,e)=>{_settings.Intro=intro.IsChecked==true;_settings.Save(_baseDir);};
            var motionRow=new DockPanel {Margin=new Thickness(0,0,0,16)};
            var play=MakeSecondaryButton(T("PlayIntro"),12,6);
            play.Click+=(sender,args)=>PlayIntro();
            DockPanel.SetDock(play,Dock.Right);
            motionRow.Children.Add(play);
            intro.Margin=new Thickness(0,0,6,0);
            motionRow.Children.Add(intro);
            body.Children.Add(motionRow);
            _modelPicker=new ComboBox {Width=258,MinHeight=Theme.Layout.ControlHeight};
            _modelPicker.Items.Add(T("AutoModel"));
            foreach (string model in Models) _modelPicker.Items.Add(model);
            _modelPicker.SelectedIndex=Array.IndexOf(Models,_settings.Vehicle)+1;
            _modelPicker.SelectionChanged+=(s,e)=>{
                _settings.Vehicle=_modelPicker.SelectedIndex<=0 ? "" : Models[_modelPicker.SelectedIndex-1];
                _settings.Save(_baseDir);UpdateCar();
            };
            TextBlock label,desc;
            body.Children.Add(MakeSettingRow(out label,out desc,_modelPicker));
            label.Text=T("CarArt");desc.Text=T("ArtHelp");
            _preview=new Image {Height=124,Margin=new Thickness(0,8,0,4)};
            RenderOptions.SetBitmapScalingMode(_preview,BitmapScalingMode.NearestNeighbor);
            body.Children.Add(_preview);
            _appearance.Children.Add(Surface(body));
            SelectSettingsPage(_settingsIndex);
            return pages;
        }

        private UIElement BrandMark()
        {
            var bitmap=new BitmapImage();
            using(var stream=typeof(MainWindow).Assembly.GetManifestResourceStream("pixel735"))
            {
                bitmap.BeginInit();bitmap.CacheOption=BitmapCacheOption.OnLoad;
                bitmap.StreamSource=stream;bitmap.EndInit();bitmap.Freeze();
            }
            var mark=new Image {Source=bitmap,Width=81,Height=27,Stretch=Stretch.Uniform};
            return mark;
        }
    }
}
