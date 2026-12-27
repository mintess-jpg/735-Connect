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

        private Grid _terminalHost;
        private Border _installBox,_signerBox,_statusBox;
        private TextBlock _pageLog,_logTitle;
        private Button _checkUsb,_copyStatus;
        private StackPanel _connection, _statusStack, _queueRows, _general, _appearance;
        private Image _car, _preview;
        private TextBlock _carName, _queueHeader;
        private string _reportedModel;
        private bool demo;
        private void QuickFind(){
            var box=new TextBox{Margin=new Thickness(12),MinHeight=36,VerticalContentAlignment=VerticalAlignment.Center};
            var list=new ListBox{Margin=new Thickness(12,0,12,12)};
            var panel=new DockPanel();DockPanel.SetDock(box,Dock.Top);panel.Children.Add(box);panel.Children.Add(list);
            var dialog=new Window{Owner=this,Title="735 Connect · Ctrl+K",Width=400,Height=355,
                Background=BrushHex("Bg"),Content=panel,WindowStartupLocation=WindowStartupLocation.CenterOwner};
            Action filter=delegate{
                list.Items.Clear();
                foreach(int i in new[]{5,0,6,1,2,3,4})if(_tabTexts[i].Text.IndexOf(box.Text,StringComparison.CurrentCultureIgnoreCase)>=0)
                    list.Items.Add(new ListBoxItem{Content=_tabTexts[i].Text,Tag=i,Padding=new Thickness(8)});
                list.SelectedIndex=list.Items.Count>0?0:-1;
            };
            Action go=delegate{var item=list.SelectedItem as ListBoxItem;if(item!=null){dialog.Close();SwitchTab((int)item.Tag);}};
            box.TextChanged+=delegate{filter();};filter();
            list.MouseDoubleClick+=delegate{go();};
            dialog.PreviewKeyDown+=(s,e)=>{
                if(e.Key==System.Windows.Input.Key.Escape)dialog.Close();
                else if(e.Key==System.Windows.Input.Key.Enter)go();
                else if(e.Key==System.Windows.Input.Key.Down){list.SelectedIndex=Math.Min(list.Items.Count-1,list.SelectedIndex+1);e.Handled=true;}
                else if(e.Key==System.Windows.Input.Key.Up && list.Items.Count>0){list.SelectedIndex=Math.Max(0,list.SelectedIndex-1);e.Handled=true;}
            };
            dialog.Loaded+=delegate{box.Focus();};dialog.ShowDialog();
        }
        private bool _showThemes;
        private Button _generalButton, _themesButton;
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
            _deviceInfoText.MaxHeight=36;
            _deviceInfoText.TextTrimming=TextTrimming.CharacterEllipsis;
            _connection.Children.Add(_statusStack);
            _connection.Children.Add(_deviceCombo);
            var buttons=new Grid();
            buttons.ColumnDefinitions.Add(new ColumnDefinition());
            buttons.ColumnDefinitions.Add(new ColumnDefinition());
            _checkUsb=MakeSecondaryButton("",4,6);
            _checkUsb.Click+=async delegate{await ConnectSelectedDeviceAsync();};
            _refreshBtn.Padding=new Thickness(3,6,3,6);
            Grid.SetColumn(_checkUsb,1);
            buttons.Children.Add(_refreshBtn);buttons.Children.Add(_checkUsb);
            _connection.Children.Add(buttons);
            _connectBtn.Margin=new Thickness(0,7,0,0);
            _connection.Children.Add(_connectBtn);
            _connection.Margin=new Thickness(0,14,0,14);
            _railDevice.Children.Add(_connection);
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
                FontWeight=size>=17?FontWeights.Bold:FontWeights.Normal,Foreground=BrushHex(color),
                TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center};
        }
        private Button DashAction(string label,int tab,bool primary=false)
        {
            var b=MakeSecondaryButton(label,17,8);
            if(primary)b.Style=DarkTheme.CreateButtonStyle(true,3);
            b.MinHeight=44;b.FontSize=14;b.Click+=delegate{SwitchTab(tab);};return b;
        }
        private void ShowOverview()
        {
            if(_homePage==null||_carName==null)return;
            bool home=_currentTabIndex==5,shop=_currentTabIndex==6;
            bool connected=_selectedSerial!=null && !_connecting;
            _checkUsb.Content=_settings.Language=="az"?"Yoxla":_settings.Language=="ru"?"Проверить":"Check";
            _connectBtn.IsEnabled=!_connecting&&!_isInstalling&&_deviceCombo.SelectedItem!=null;
            _checkUsb.IsEnabled=!_connecting&&!_isInstalling&&_deviceCombo.SelectedItem!=null;
            if(!_connecting)_connectBtn.Content=MakeButtonContent(IconLink,connected?(_settings.Language=="az"?"Ayır":_settings.Language=="ru"?"Отключить":"Disconnect"):T("Connect"),BrushHex("OnAccent"));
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
            bool online=_selectedSerial!=null && _profile!=null;
            bool preview=!online && demo;
            var p=online?_profile:preview?DeviceProfile.Preview():null;
            string model=(_carName.Text??"").Split('·').Last().Trim();
            if(online&&DetectModel(_reportedModel)<0)model=_reportedModel;
            if(shop){
                var list=new StackPanel();
                for(int j=0;j<DeviceProfile.CatalogLinks.GetLength(0);j++){
                    string url=DeviceProfile.CatalogLinks[j,1];
                    var link=MakeSecondaryButton(DeviceProfile.CatalogLinks[j,0]+"   ↗",14,12);
                    link.Margin=new Thickness(0,14,0,0);link.HorizontalContentAlignment=HorizontalAlignment.Left;link.MinHeight=50;link.ToolTip=url;
                    link.Click+=delegate{try{System.Diagnostics.Process.Start(url);}catch(Exception ex){MessageBox.Show(ex.Message);}};
                    list.Children.Add(link);
                }
                _overviewHost.Child=Surface(list);
            }
            if(!home)return;
            bool wide=(ActualWidth>0?ActualWidth:Width)>=1240 && (ActualHeight>0?ActualHeight:Height)>=850;
            var stack=new StackPanel();
            var title=new Grid{Height=38,Margin=new Thickness(0,0,0,18)};
            title.Children.Add(DashLabel(T("Overview"),wide?31:27));
            var id=DashLabel((model??"").ToUpperInvariant(),12,"TextSecondary",true);
            id.HorizontalAlignment=HorizontalAlignment.Right;title.Children.Add(id);stack.Children.Add(title);
            var hero=new Grid();
            hero.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(0.44,GridUnitType.Star)});
            hero.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(0.56,GridUnitType.Star)});
            var info=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            info.Children.Add(DashLabel("●  "+(preview?"DEMO":online?T("UsbOnline"):T("PreviewCar").ToUpperInvariant()),12,"Accent",true));
            var name=DashLabel(model,wide?46:34);name.Margin=new Thickness(0,8,0,10);info.Children.Add(name);
            info.Children.Add(DashLabel(preview?"Android 9   ·   API 28   ·   arm64-v8a":online?"Android "+_androidRelease+"   ·   API "+p.Api+"   ·   "+(p.Abis??"").Split(',')[0]:T("ConnectHint"),14,"TextSecondary"));
            var actions=new WrapPanel{Margin=new Thickness(0,22,0,0)};
            var install=DashAction(T("TabInstall")+"   ↗",0,true);actions.Children.Add(install);
            var store=DashAction(T("Market"),6);store.Margin=new Thickness(14,0,0,0);actions.Children.Add(store);info.Children.Add(actions);
            hero.Children.Add(info);
            var art=new Image{Stretch=Stretch.Uniform};
            RenderOptions.SetBitmapScalingMode(art,BitmapScalingMode.NearestNeighbor);
            art.SetBinding(Image.SourceProperty,new System.Windows.Data.Binding("Source"){Source=_car});
            Grid.SetColumn(art,1);hero.Children.Add(art);
            var card=Surface(hero);card.Height=wide?265:232;
            var glow=new RadialGradientBrush(BrushHex("Accent").Color,BrushHex("Surface").Color);
            glow.Center=glow.GradientOrigin=new Point(.76,.6);glow.RadiusX=.54;glow.RadiusY=1;
            var tint=BrushHex("Accent").Color;
            glow.GradientStops[0].Color=Color.FromArgb(48,tint.R,tint.G,tint.B);
            glow.GradientStops[1].Color=Color.FromArgb(0,tint.R,tint.G,tint.B);
            var layer=new Grid{Width=wide?1016:840,Height=card.Height};layer.Children.Add(new System.Windows.Shapes.Rectangle{Fill=BrushHex("Surface"),RadiusX=16,RadiusY=16});
            layer.Children.Add(new System.Windows.Shapes.Rectangle{Fill=glow,RadiusX=16,RadiusY=16});
            var dots=new DrawingBrush(new GeometryDrawing(BrushHex("Accent"),null,new EllipseGeometry(new Point(9,9),1,1))){
                ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(0,0,18,18),ViewportUnits=BrushMappingMode.Absolute,Viewport=new Rect(0,0,18,18),TileMode=TileMode.Tile};
            layer.Children.Add(new System.Windows.Shapes.Rectangle{Fill=dots,Opacity=.17,Margin=new Thickness(0,6,6,6),Width=wide?505:355,HorizontalAlignment=HorizontalAlignment.Right});
            card.Background=new VisualBrush(layer){Stretch=Stretch.Fill};
            card.Padding=new Thickness(30,20,24,20);stack.Children.Add(card);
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
            stack.Children.Add(row);
            var q=new DockPanel();var open=DashAction(T("OpenQueue")+"   →",0);open.VerticalAlignment=VerticalAlignment.Center;
            DockPanel.SetDock(open,Dock.Right);q.Children.Add(open);
            var count=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            count.Children.Add(DashLabel(T("QueueName"),18));
            count.Children.Add(DashLabel(_selectedApkPaths.Count+" "+T("FileUnit")+(_selectedApkPaths.Count==0?"":"   ·   "+_selectedFileSize.Text),13,"TextSecondary"));
            var queueIcon=new Border{Width=47,Height=47,CornerRadius=new CornerRadius(11),Background=BrushHex("AccentSoft"),Margin=new Thickness(0,0,16,0),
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
            _queueHeader=Caption("Queue"); head.Children.Add(_queueHeader);
            _browseApkBtn.Style=DarkTheme.CreateButtonStyle(true,3);_browseApkBtn.MinHeight=42;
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
            var area=new Grid { Margin=new Thickness(0,7,0,6) };
            var empty=new StackPanel { VerticalAlignment=VerticalAlignment.Center };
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

        private void SelectSettingsPage(bool themes)
        {
            _showThemes=themes;
            _general.Visibility=themes ? Visibility.Collapsed : Visibility.Visible;
            _appearance.Visibility=themes ? Visibility.Visible : Visibility.Collapsed;
            _generalButton.Foreground=BrushHex(themes ? "TextSecondary" : "Accent");
            _themesButton.Foreground=BrushHex(themes ? "Accent" : "TextSecondary");
        }

        private void BuildThemePage(ScrollViewer scroll,StackPanel stack)
        {
            _general=stack;
            var pages=new Grid();
            pages.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(190)});
            pages.ColumnDefinitions.Add(new ColumnDefinition());
            var menu=new StackPanel();
            var pageTitle=Caption("TabSettings");pageTitle.Margin=new Thickness(0,0,0,15);menu.Children.Add(pageTitle);
            _generalButton=MakeSecondaryButton(T("BackGeneral"),16,7);
            _themesButton=MakeSecondaryButton(T("Themes"),16,7);
            _themesButton.Margin=new Thickness(0,8,0,0);
            _generalButton.HorizontalAlignment=_themesButton.HorizontalAlignment=HorizontalAlignment.Stretch;
            _generalButton.Click+=(s,e)=>SelectSettingsPage(false);
            _themesButton.Click+=(s,e)=>SelectSettingsPage(true);
            menu.Children.Add(_generalButton);menu.Children.Add(_themesButton);
            var rail=Surface(menu);rail.VerticalAlignment=VerticalAlignment.Top;rail.Margin=new Thickness(0,0,12,0);
            pages.Children.Add(rail);Grid.SetColumn(stack,1);pages.Children.Add(stack);
            _appearance=new StackPanel();
            Grid.SetColumn(_appearance,1);pages.Children.Add(_appearance);
            var body=new StackPanel();
            body.Children.Add(MakeSettingRow(out _themeLabel,out _themeDesc,_themeCombo));
            var title=Caption("AccentColor");title.Margin=new Thickness(0,16,0,10);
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
            row.Children.Add(import);body.Children.Add(row);
            var sample=MakeCheckBox(demo);sample.Content="Demo · Android 9";
            sample.Click+=delegate{demo=sample.IsChecked==true;SwitchTab(5);};
            body.Children.Add(sample);
            var intro=MakeCheckBox(_settings.Intro);intro.Content=T("StartupAnimation");
            intro.Margin=new Thickness(0,8,0,18);
            intro.Click+=(s,e)=>{_settings.Intro=intro.IsChecked==true;_settings.Save(_baseDir);};
            var motionRow=new DockPanel {Margin=new Thickness(0,4,0,12)};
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
            SelectSettingsPage(_showThemes);
            scroll.Content=pages;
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
