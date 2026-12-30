using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

[assembly: AssemblyTitle("Disk Təmizləyici")]
[assembly: AssemblyProduct("Disk Təmizləyici")]
[assembly: AssemblyVersion("3.4.2.0")]

namespace DiskTemizle
{
    public class Row : INotifyPropertyChanged
    {
        public Item Item;
        bool isChecked;
        public event PropertyChangedEventHandler PropertyChanged;
        public Action Changed;

        public bool Checked
        {
            get { return isChecked; }
            set
            {
                if (isChecked == value) return;
                isChecked = value;
                if (PropertyChanged != null) PropertyChanged(this, new PropertyChangedEventArgs("Checked"));
                if (Changed != null) Changed();
            }
        }

        public string Name
        {
            get
            {
                if (Item.Kind == Kind.Big) return Path.GetFileName(Item.Path);
                return Item.Kind == Kind.Bin ? L.T("Zibil səbəti (") + Item.Path.TrimEnd('\\') + ")" : Item.Category;
            }
        }
        public string Where { get { return Item.Path; } }
        public string Size { get { return App.Format(Item.Size); } }
        public string Badge { get { return Item.Careful ? L.T("Diqqətli olun · ") + Item.Category : Item.Kind == Kind.Big ? Item.Category : L.T("Silmək olar"); } }
        public string Fore { get { return Item.Careful ? (Prefs.Light ? "#B91C1C" : "#FCA5A5") : Item.Kind == Kind.Big ? (Prefs.Light ? "#0369A1" : "#7DD3FC") : (Prefs.Light ? "#15803D" : "#86EFAC"); } }
        public string Back { get { return Item.Careful ? "#33F87171" : Item.Kind == Kind.Big ? "#3338BDF8" : "#334ADE80"; } }
    }

    public partial class App
    {
        const string Xaml = @"
<Window xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
        xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
        Title='Disk Təmizləyici' Width='1240' Height='780' MinWidth='860' MinHeight='540'
        WindowStartupLocation='CenterScreen' Background='#111A2B' Foreground='#E8EEF7'
        FontFamily='Segoe UI' FontSize='14' UseLayoutRounding='True'>
  <Window.Resources>
    <LinearGradientBrush x:Key='Accent' StartPoint='0,0' EndPoint='1,1'>
      <GradientStop Color='#7DD3FC' Offset='0'/><GradientStop Color='#22C3DD' Offset='1'/>
    </LinearGradientBrush>
    <Style TargetType='Button'>
      <Setter Property='Foreground' Value='#E5E7EB'/>
      <Setter Property='Background' Value='#27344B'/>
      <Setter Property='Padding' Value='18,9'/>
      <Setter Property='Margin' Value='0,0,10,0'/>
      <Setter Property='Cursor' Value='Hand'/>
      <Setter Property='Template'>
        <Setter.Value>
          <ControlTemplate TargetType='Button'>
            <Border x:Name='b' Background='{TemplateBinding Background}' CornerRadius='9' Padding='{TemplateBinding Padding}'>
              <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Opacity' Value='0.82'/></Trigger>
              <Trigger Property='IsEnabled' Value='False'><Setter TargetName='b' Property='Opacity' Value='0.35'/></Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
    <Style x:Key='Chip' TargetType='RadioButton'>
      <Setter Property='Foreground' Value='#A9B6CC'/>
      <Setter Property='Margin' Value='0,0,8,0'/>
      <Setter Property='Cursor' Value='Hand'/>
      <Setter Property='Template'>
        <Setter.Value>
          <ControlTemplate TargetType='RadioButton'>
            <Border x:Name='b' Background='#1A2538' CornerRadius='16' Padding='13,6'>
              <ContentPresenter/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property='IsChecked' Value='True'>
                <Setter TargetName='b' Property='Background' Value='{StaticResource Accent}'/>
                <Setter Property='Foreground' Value='#06121F'/>
              </Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
    <Style TargetType='CheckBox'>
      <Setter Property='Foreground' Value='#D1D5DB'/>
      <Setter Property='Cursor' Value='Hand'/>
      <Setter Property='Template'>
        <Setter.Value>
          <ControlTemplate TargetType='CheckBox'>
            <StackPanel Orientation='Horizontal' Background='Transparent'>
              <Border x:Name='box' Width='20' Height='20' CornerRadius='6' BorderThickness='2' BorderBrush='#5B6D8E' VerticalAlignment='Center'>
                <Path x:Name='tick' Data='M3,8 L7,12 L13,4' Stroke='#06121F' StrokeThickness='2.2' Visibility='Collapsed'/>
              </Border>
              <ContentPresenter Margin='9,0,0,0' VerticalAlignment='Center'/>
            </StackPanel>
            <ControlTemplate.Triggers>
              <Trigger Property='IsChecked' Value='True'>
                <Setter TargetName='box' Property='Background' Value='#38BDF8'/>
                <Setter TargetName='box' Property='BorderBrush' Value='#38BDF8'/>
                <Setter TargetName='tick' Property='Visibility' Value='Visible'/>
              </Trigger>
              <Trigger Property='IsEnabled' Value='False'><Setter TargetName='box' Property='Opacity' Value='0.25'/></Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
    <Style TargetType='ScrollBar'>
      <Setter Property='Width' Value='8'/>
      <Setter Property='MinWidth' Value='8'/>
      <Setter Property='Template'>
        <Setter.Value>
          <ControlTemplate TargetType='ScrollBar'>
            <Track x:Name='PART_Track' IsDirectionReversed='True'>
              <Track.Thumb>
                <Thumb>
                  <Thumb.Template>
                    <ControlTemplate TargetType='Thumb'><Border Background='#46597A' CornerRadius='4'/></ControlTemplate>
                  </Thumb.Template>
                </Thumb>
              </Track.Thumb>
            </Track>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
    <Style x:Key='Nav' TargetType='RadioButton'>
      <Setter Property='Foreground' Value='#A9B6CC'/>
      <Setter Property='Margin' Value='0,0,0,6'/>
      <Setter Property='Cursor' Value='Hand'/>
      <Setter Property='Template'>
        <Setter.Value>
          <ControlTemplate TargetType='RadioButton'>
            <Border x:Name='b' Background='Transparent' CornerRadius='10' Padding='14,12'>
              <StackPanel Orientation='Horizontal'>
                <TextBlock Text='{TemplateBinding Tag}' FontFamily='Segoe MDL2 Assets' FontSize='18' Width='32' VerticalAlignment='Center'/>
                <ContentPresenter VerticalAlignment='Center'/>
              </StackPanel>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='#1A2538'/></Trigger>
              <Trigger Property='IsChecked' Value='True'>
                <Setter TargetName='b' Property='Background' Value='{StaticResource Accent}'/>
                <Setter Property='Foreground' Value='#06121F'/>
              </Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
    <Style x:Key='Option' TargetType='RadioButton' BasedOn='{StaticResource Chip}'>
      <Setter Property='Template'>
        <Setter.Value>
          <ControlTemplate TargetType='RadioButton'>
            <Border x:Name='b' Background='#27344B' CornerRadius='16' Padding='18,7'><ContentPresenter/></Border>
            <ControlTemplate.Triggers>
              <Trigger Property='IsChecked' Value='True'>
                <Setter TargetName='b' Property='Background' Value='{StaticResource Accent}'/>
                <Setter Property='Foreground' Value='#06121F'/>
              </Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
    <!-- deaktiv olanda Windows siyahini ag rengleyirdi: oz sablonumuz -->
    <Style TargetType='ListBox'>
      <Setter Property='Template'>
        <Setter.Value>
          <ControlTemplate TargetType='ListBox'>
            <ScrollViewer Focusable='False' CanContentScroll='True' HorizontalScrollBarVisibility='Disabled' VerticalScrollBarVisibility='Auto'>
              <ItemsPresenter/>
            </ScrollViewer>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
    <Style x:Key='Cat' TargetType='RadioButton'>
      <Setter Property='Foreground' Value='#A9B6CC'/>
      <Setter Property='Margin' Value='0,0,0,4'/>
      <Setter Property='Cursor' Value='Hand'/>
      <Setter Property='Template'>
        <Setter.Value>
          <ControlTemplate TargetType='RadioButton'>
            <Border x:Name='b' Background='#1A2538' CornerRadius='9' Padding='14,8'><ContentPresenter/></Border>
            <ControlTemplate.Triggers>
              <Trigger Property='IsChecked' Value='True'>
                <Setter TargetName='b' Property='Background' Value='{StaticResource Accent}'/>
                <Setter Property='Foreground' Value='#06121F'/>
              </Trigger>
              <Trigger Property='IsEnabled' Value='False'><Setter TargetName='b' Property='Opacity' Value='0.4'/></Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
    <Style x:Key='DiskCard' TargetType='RadioButton'>
      <Setter Property='Margin' Value='0,0,0,6'/>
      <Setter Property='Foreground' Value='#E8EEF7'/>
      <Setter Property='Cursor' Value='Hand'/>
      <Setter Property='Template'>
        <Setter.Value>
          <ControlTemplate TargetType='RadioButton'>
            <Border x:Name='b' Background='#1A2538' BorderBrush='#1A2538' BorderThickness='2' CornerRadius='12' Padding='11,7'>
              <ContentPresenter/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='#22304A'/></Trigger>
              <Trigger Property='IsChecked' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#38BDF8'/></Trigger>
              <Trigger Property='IsEnabled' Value='False'><Setter TargetName='b' Property='Opacity' Value='0.5'/></Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
  </Window.Resources>

  <Grid>
    <DockPanel x:Name='Main'>
      <Border DockPanel.Dock='Left' Width='220' Background='#0C1423' Padding='14,20'>
        <DockPanel>
          <StackPanel DockPanel.Dock='Top'>
            <Image x:Name='Logo' Width='92' Height='92' RenderOptions.BitmapScalingMode='HighQuality'/>
            <TextBlock Text='Disk Təmizləyici' FontSize='18' FontWeight='Bold' HorizontalAlignment='Center' Margin='0,10,0,22'/>
            <RadioButton x:Name='NavClean' GroupName='nav' Style='{StaticResource Nav}' Tag='&#xE74D;' Content='Təmizləmə' IsChecked='True'/>
            <RadioButton x:Name='NavApps' GroupName='nav' Style='{StaticResource Nav}' Tag='&#xE71D;' Content='Proqramlar'/>
            <RadioButton x:Name='NavAbout' GroupName='nav' Style='{StaticResource Nav}' Tag='&#xE713;' Content='Ayarlar'/>
            <RadioButton x:Name='NavHelp' GroupName='nav' Style='{StaticResource Nav}' Tag='&#xE897;' Content='Kömək'/>
          </StackPanel>
          <StackPanel DockPanel.Dock='Bottom' VerticalAlignment='Bottom'>
            <TextBlock x:Name='SideVersion' FontWeight='SemiBold'/>
            <TextBlock x:Name='UpdateState' Foreground='#7C8AA5' FontSize='12' TextWrapping='Wrap' Margin='0,3,0,8'/>
            <Button x:Name='Update' Content='Yeni versiyanı quraşdır' Visibility='Collapsed' Background='#4ADE80' Foreground='#06121F' FontWeight='Bold' Margin='0'/>
          </StackPanel>
        </DockPanel>
      </Border>
      <Grid>
    <Grid x:Name='CleanPage' Margin='24,20'>
      <Grid.RowDefinitions>
        <RowDefinition Height='Auto'/><RowDefinition Height='*'/><RowDefinition Height='Auto'/>
      </Grid.RowDefinitions>
      <Grid.ColumnDefinitions>
        <ColumnDefinition Width='244'/><ColumnDefinition Width='*'/>
      </Grid.ColumnDefinitions>

      <DockPanel Grid.ColumnSpan='2' Margin='0,0,0,16'>
        <StackPanel DockPanel.Dock='Right' Orientation='Horizontal' VerticalAlignment='Center'>
          <Button x:Name='Admin' Content='Administrator kimi aç'/>
          <Button x:Name='Scan' Content='Diski yenidən yoxla' Background='{StaticResource Accent}' Foreground='#06121F' FontWeight='Bold' MinWidth='190' Margin='0'/>
        </StackPanel>
        <StackPanel VerticalAlignment='Center'>
          <TextBlock Text='Disk təmizləmə' FontSize='26' FontWeight='Bold'/>
          <TextBlock x:Name='Status' Foreground='#7C8AA5' TextTrimming='CharacterEllipsis' Margin='0,2,16,0'/>
        </StackPanel>
      </DockPanel>

      <Viewbox Grid.Row='1' StretchDirection='DownOnly' VerticalAlignment='Top' HorizontalAlignment='Left' Margin='0,0,16,0'>
        <StackPanel Width='228'>
          <TextBlock Text='1. Disk seçin' FontWeight='SemiBold' Margin='0,0,0,8'/>
          <StackPanel x:Name='Disks'/>
          <TextBlock Text='2. Nəyi göstərim' FontWeight='SemiBold' Margin='0,10,0,8'/>
          <RadioButton x:Name='FAll' GroupName='f' Style='{StaticResource Cat}' Content='Hamısı' IsChecked='True'/>
          <RadioButton x:Name='FJunk' GroupName='f' Style='{StaticResource Cat}' Content='Lazımsız fayllar'/>
          <RadioButton x:Name='FBig' GroupName='f' Style='{StaticResource Cat}' Content='Böyük fayllar'/>
          <RadioButton x:Name='FCare' GroupName='f' Style='{StaticResource Cat}' Content='Diqqətli olun'/>
          <RadioButton x:Name='FTree' GroupName='f' Style='{StaticResource Cat}' Content='Bütün qovluqlar'/>
          <StackPanel x:Name='MinPanel'>
            <TextBlock Text='Minimum fayl ölçüsü:' Foreground='#7C8AA5' Margin='0,10,0,8'/>
            <WrapPanel>
              <RadioButton x:Name='Min50' GroupName='min' Style='{StaticResource Chip}' Content='50 MB' Margin='0,0,4,0'/>
              <RadioButton x:Name='Min100' GroupName='min' Style='{StaticResource Chip}' Content='100 MB' IsChecked='True' Margin='0,0,4,0'/>
              <RadioButton x:Name='Min500' GroupName='min' Style='{StaticResource Chip}' Content='500 MB' Margin='0'/>
            </WrapPanel>
          </StackPanel>
        </StackPanel>
      </Viewbox>

      <DockPanel Grid.Row='1' Grid.Column='1'>
        <DockPanel x:Name='FolderBar' DockPanel.Dock='Top' Margin='0,0,0,10' Visibility='Collapsed'>
          <Button DockPanel.Dock='Left' x:Name='FolderUp' Content='Yuxarı qovluq'/>
          <TextBlock x:Name='FolderPath' Foreground='#A9B6CC' VerticalAlignment='Center' TextTrimming='CharacterEllipsis' Margin='4,0,0,0'/>
        </DockPanel>
        <Border Background='#1A2538' CornerRadius='14' Padding='6'>
          <Grid>
            <ListBox x:Name='List' Background='Transparent' BorderThickness='0' Foreground='#E5E7EB'
                   HorizontalContentAlignment='Stretch' ScrollViewer.HorizontalScrollBarVisibility='Disabled'>
            <ListBox.ItemContainerStyle>
              <Style TargetType='ListBoxItem'>
                <Setter Property='Template'>
                  <Setter.Value>
                    <ControlTemplate TargetType='ListBoxItem'>
                      <Border x:Name='b' Background='Transparent' CornerRadius='10' Padding='12,9'>
                        <ContentPresenter/>
                      </Border>
                      <ControlTemplate.Triggers>
                        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='#22304A'/></Trigger>
                        <Trigger Property='IsSelected' Value='True'><Setter TargetName='b' Property='Background' Value='#2A3B59'/></Trigger>
                      </ControlTemplate.Triggers>
                    </ControlTemplate>
                  </Setter.Value>
                </Setter>
              </Style>
            </ListBox.ItemContainerStyle>
            <ListBox.ItemTemplate>
              <DataTemplate>
                <Grid ToolTip='{Binding Where}'>
                  <Grid.ColumnDefinitions>
                    <ColumnDefinition Width='40'/><ColumnDefinition Width='*'/>
                    <ColumnDefinition Width='Auto'/><ColumnDefinition Width='110'/>
                  </Grid.ColumnDefinitions>
                  <CheckBox IsChecked='{Binding Checked, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}' VerticalAlignment='Center'/>
                  <StackPanel Grid.Column='1'>
                    <TextBlock Text='{Binding Name}' FontWeight='SemiBold' TextTrimming='CharacterEllipsis'/>
                    <TextBlock Text='{Binding Where}' FontSize='12' Foreground='#7C8AA5' TextTrimming='CharacterEllipsis'/>
                  </StackPanel>
                  <Border Grid.Column='2' Background='{Binding Back}' CornerRadius='11' Padding='11,3' Margin='14,0' VerticalAlignment='Center'>
                    <TextBlock Text='{Binding Badge}' Foreground='{Binding Fore}' FontSize='12'/>
                  </Border>
                  <TextBlock Grid.Column='3' Text='{Binding Size}' FontSize='15' FontWeight='Bold' HorizontalAlignment='Right' VerticalAlignment='Center'/>
                </Grid>
              </DataTemplate>
            </ListBox.ItemTemplate>
          </ListBox>
            <ListBox x:Name='FolderList' Visibility='Collapsed' Background='Transparent' BorderThickness='0' Foreground='#E8EEF7' HorizontalContentAlignment='Stretch'>
          <ListBox.ItemContainerStyle>
            <Style TargetType='ListBoxItem'>
              <Setter Property='Template'>
                <Setter.Value>
                  <ControlTemplate TargetType='ListBoxItem'>
                    <Border x:Name='b' Background='Transparent' CornerRadius='10' Padding='12,7'><ContentPresenter/></Border>
                    <ControlTemplate.Triggers>
                      <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='#22304A'/></Trigger>
                      <Trigger Property='IsSelected' Value='True'><Setter TargetName='b' Property='Background' Value='#2A3B59'/></Trigger>
                    </ControlTemplate.Triggers>
                  </ControlTemplate>
                </Setter.Value>
              </Setter>
            </Style>
          </ListBox.ItemContainerStyle>
          <ListBox.ItemTemplate>
            <DataTemplate>
              <Grid>
                <Grid.ColumnDefinitions>
                  <ColumnDefinition Width='40'/><ColumnDefinition Width='38'/><ColumnDefinition Width='*'/>
                  <ColumnDefinition Width='110'/><ColumnDefinition Width='110'/>
                </Grid.ColumnDefinitions>
                <CheckBox IsChecked='{Binding Checked, Mode=TwoWay}' IsEnabled='{Binding CanCheck, Mode=OneWay}' VerticalAlignment='Center'/>
                <TextBlock Grid.Column='1' Text='{Binding Glyph, Mode=OneWay}' FontFamily='Segoe MDL2 Assets' FontSize='20' Foreground='#38BDF8' VerticalAlignment='Center'/>
                <StackPanel Grid.Column='2'>
                  <TextBlock Text='{Binding Name, Mode=OneWay}' FontWeight='SemiBold' TextTrimming='CharacterEllipsis'/>
                  <TextBlock Text='{Binding Note, Mode=OneWay}' FontSize='12' Foreground='#7C8AA5'/>
                </StackPanel>
                <TextBlock Grid.Column='3' Text='{Binding Size, Mode=OneWay}' FontWeight='Bold' HorizontalAlignment='Right' VerticalAlignment='Center'/>
                <Button Grid.Column='4' Content='İçinə bax' Tag='{Binding}' Visibility='{Binding OpenVisible, Mode=OneWay}' Padding='12,5' Margin='14,0,0,0'/>
              </Grid>
            </DataTemplate>
          </ListBox.ItemTemplate>
        </ListBox>
            <StackPanel x:Name='Busy' VerticalAlignment='Center' HorizontalAlignment='Center' Visibility='Collapsed'>
              <ProgressBar IsIndeterminate='True' Width='260' Height='5' Background='#27344B' Foreground='#38BDF8' BorderThickness='0'/>
              <TextBlock x:Name='BusyText' Foreground='#A9B6CC' Margin='0,14,0,0' HorizontalAlignment='Center'/>
            </StackPanel>
          </Grid>
        </Border>
      </DockPanel>

      <DockPanel Grid.Row='2' Grid.ColumnSpan='2' Margin='0,16,0,0'>
        <StackPanel DockPanel.Dock='Right' Orientation='Horizontal'>
          <CheckBox x:Name='ToBin' IsChecked='True' Content='Silinənlər əvvəlcə səbətə getsin' Margin='0,0,18,0' VerticalAlignment='Center'/>
          <Button x:Name='Delete' Content='İşarələnənləri sil' Foreground='#FFFFFF' Background='#DC2626' FontWeight='Bold' MinWidth='170' Margin='0'/>
        </StackPanel>
        <StackPanel Orientation='Horizontal'>
          <Button x:Name='Safe' Content='Lazımsız faylları işarələ'/>
          <Button x:Name='None' Content='İşarələri götür'/>
          <Button x:Name='Open' Content='Faylın yerini aç'/>
        </StackPanel>
      </DockPanel>
    </Grid>

    <Grid x:Name='AppsPage' Margin='24,20' Visibility='Collapsed'>
      <Grid.RowDefinitions>
        <RowDefinition Height='Auto'/><RowDefinition Height='*'/><RowDefinition Height='Auto'/>
      </Grid.RowDefinitions>
      <DockPanel Margin='0,0,0,14'>
        <StackPanel DockPanel.Dock='Right' Orientation='Horizontal' VerticalAlignment='Center'>
          <TextBlock Text='Axtar:' Foreground='#7C8AA5' VerticalAlignment='Center' Margin='0,0,8,0'/>
          <Border Background='#1A2538' CornerRadius='9' Padding='10,7' Margin='0,0,10,0'>
            <TextBox x:Name='Search' Width='220' Background='Transparent' Foreground='#E8EEF7' CaretBrush='#E8EEF7' BorderThickness='0'/>
          </Border>
          <Button x:Name='Reload' Content='Siyahını təzələ'/>
          <Button x:Name='WinApps' Content='Windows-da aç' Margin='0'/>
        </StackPanel>
        <StackPanel>
          <TextBlock Text='Proqramlar' FontSize='26' FontWeight='Bold'/>
          <TextBlock x:Name='AppsStatus' Foreground='#7C8AA5'/>
        </StackPanel>
      </DockPanel>
      <Border Grid.Row='1' Background='#1A2538' CornerRadius='14' Padding='10'>
        <ListBox x:Name='Programs' Background='Transparent' BorderThickness='0' Foreground='#E8EEF7'
                 ScrollViewer.HorizontalScrollBarVisibility='Disabled'>
          <ListBox.ItemsPanel>
            <ItemsPanelTemplate><WrapPanel/></ItemsPanelTemplate>
          </ListBox.ItemsPanel>
          <ListBox.ItemContainerStyle>
            <Style TargetType='ListBoxItem'>
              <Setter Property='Template'>
                <Setter.Value>
                  <ControlTemplate TargetType='ListBoxItem'>
                    <Border x:Name='b' Background='Transparent' BorderBrush='Transparent' BorderThickness='1' CornerRadius='12' Margin='3' Padding='6,12'>
                      <ContentPresenter/>
                    </Border>
                    <ControlTemplate.Triggers>
                      <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='#22304A'/></Trigger>
                      <Trigger Property='IsSelected' Value='True'>
                        <Setter TargetName='b' Property='Background' Value='#2A3B59'/>
                        <Setter TargetName='b' Property='BorderBrush' Value='#38BDF8'/>
                      </Trigger>
                    </ControlTemplate.Triggers>
                  </ControlTemplate>
                </Setter.Value>
              </Setter>
            </Style>
          </ListBox.ItemContainerStyle>
          <ListBox.ItemTemplate>
            <DataTemplate>
              <StackPanel Width='128' ToolTip='{Binding Name}'>
                <Grid Width='48' Height='48'>
                  <TextBlock Text='{Binding Letter}' FontSize='26' FontWeight='Bold' Foreground='#38BDF8' HorizontalAlignment='Center' VerticalAlignment='Center'/>
                  <Image Source='{Binding Icon}' Width='40' Height='40'/>
                </Grid>
                <TextBlock Text='{Binding Name}' TextWrapping='Wrap' TextTrimming='CharacterEllipsis' TextAlignment='Center' FontSize='12' Height='34' Margin='0,8,0,2'/>
                <TextBlock Text='{Binding Size}' TextAlignment='Center' FontSize='11' Foreground='#7C8AA5'/>
              </StackPanel>
            </DataTemplate>
          </ListBox.ItemTemplate>
        </ListBox>
      </Border>
      <DockPanel Grid.Row='2' Margin='0,16,0,0'>
        <StackPanel DockPanel.Dock='Right' Orientation='Horizontal'>
          <Button x:Name='Folder' Content='Proqramın qovluğunu aç'/>
          <Button x:Name='Uninstall' Content='Proqramı sil' Foreground='#FFFFFF' Background='#DC2626' FontWeight='Bold' MinWidth='170' Margin='0'/>
        </StackPanel>
        <StackPanel VerticalAlignment='Center' Margin='0,0,16,0'>
          <TextBlock x:Name='SelName' FontWeight='SemiBold' TextTrimming='CharacterEllipsis'/>
          <TextBlock x:Name='SelInfo' FontSize='12' Foreground='#7C8AA5' TextTrimming='CharacterEllipsis'/>
        </StackPanel>
      </DockPanel>
    </Grid>

    <DockPanel x:Name='HelpPage' Margin='24,20' Visibility='Collapsed'>
      <TextBlock DockPanel.Dock='Top' Text='Kömək: hansı düymə nə edir' FontSize='26' FontWeight='Bold' Margin='0,0,0,8'/>
      <ScrollViewer VerticalScrollBarVisibility='Auto'>
        <StackPanel Margin='0,0,12,0'>
          <TextBlock Text='Təmizləmə bölməsi' FontSize='17' FontWeight='Bold' Foreground='#38BDF8' Margin='0,8,0,10'/>
          <Border Background='#1A2538' CornerRadius='10' Padding='16,11' Margin='0,0,0,8'><StackPanel><TextBlock Text='Diski yenidən yoxla' FontWeight='SemiBold'/><TextBlock Text='Diskləri təzədən axtarır. Axtarış gedəndə &#8221;Axtarışı dayandır&#8221; olur.' Foreground='#A9B6CC' TextWrapping='Wrap' Margin='0,3,0,0'/></StackPanel></Border>
          <Border Background='#1A2538' CornerRadius='10' Padding='16,11' Margin='0,0,0,8'><StackPanel><TextBlock Text='Administrator kimi aç' FontWeight='SemiBold'/><TextBlock Text='Proqramı Windows icazəsi ilə açır. &#8221;(administrator)&#8221; yazılan faylları yalnız belə silmək olur.' Foreground='#A9B6CC' TextWrapping='Wrap' Margin='0,3,0,0'/></StackPanel></Border>
          <Border Background='#1A2538' CornerRadius='10' Padding='16,11' Margin='0,0,0,8'><StackPanel><TextBlock Text='Axtarılacaq disk' FontWeight='SemiBold'/><TextBlock Text='Hansı diskin axtarılacağını seçin, sonra &#8221;Diski yoxla&#8221; basın.' Foreground='#A9B6CC' TextWrapping='Wrap' Margin='0,3,0,0'/></StackPanel></Border>
          <Border Background='#1A2538' CornerRadius='10' Padding='16,11' Margin='0,0,0,8'><StackPanel><TextBlock Text='50 MB / 100 MB / 500 MB' FontWeight='SemiBold'/><TextBlock Text='Siyahıda yalnız bu ölçüdən böyük fayllar görünür.' Foreground='#A9B6CC' TextWrapping='Wrap' Margin='0,3,0,0'/></StackPanel></Border>
          <Border Background='#1A2538' CornerRadius='10' Padding='16,11' Margin='0,0,0,8'><StackPanel><TextBlock Text='Lazımsız faylları işarələ' FontWeight='SemiBold'/><TextBlock Text='Silinməsi təhlükəsiz olan fayllara və zibil səbətinə işarə qoyur. Özü heç nə silmir.' Foreground='#A9B6CC' TextWrapping='Wrap' Margin='0,3,0,0'/></StackPanel></Border>
          <Border Background='#1A2538' CornerRadius='10' Padding='16,11' Margin='0,0,0,8'><StackPanel><TextBlock Text='İşarələri götür' FontWeight='SemiBold'/><TextBlock Text='Bütün işarələri ləğv edir.' Foreground='#A9B6CC' TextWrapping='Wrap' Margin='0,3,0,0'/></StackPanel></Border>
          <Border Background='#1A2538' CornerRadius='10' Padding='16,11' Margin='0,0,0,8'><StackPanel><TextBlock Text='Faylın yerini aç' FontWeight='SemiBold'/><TextBlock Text='Siyahıda kliklədiyiniz faylın olduğu qovluğu açır.' Foreground='#A9B6CC' TextWrapping='Wrap' Margin='0,3,0,0'/></StackPanel></Border>
          <Border Background='#1A2538' CornerRadius='10' Padding='16,11' Margin='0,0,0,8'><StackPanel><TextBlock Text='İşarələnənləri sil' FontWeight='SemiBold'/><TextBlock Text='İşarə qoyduqlarınızı silir. Əvvəlcə sizdən soruşur.' Foreground='#A9B6CC' TextWrapping='Wrap' Margin='0,3,0,0'/></StackPanel></Border>
          <Border Background='#1A2538' CornerRadius='10' Padding='16,11' Margin='0,0,0,8'><StackPanel><TextBlock Text='Silinənlər əvvəlcə səbətə getsin' FontWeight='SemiBold'/><TextBlock Text='İşarəlidirsə, böyük faylları səbətdən geri qaytarmaq olar. Yer isə səbət boşaldılandan sonra açılır.' Foreground='#A9B6CC' TextWrapping='Wrap' Margin='0,3,0,0'/></StackPanel></Border>
          <TextBlock Text='Bütün qovluqlar' FontSize='17' FontWeight='Bold' Foreground='#38BDF8' Margin='0,8,0,10'/>
          <Border Background='#1A2538' CornerRadius='10' Padding='16,11' Margin='0,0,0,8'><StackPanel><TextBlock Text='İçinə bax' FontWeight='SemiBold'/><TextBlock Text='Diski seçin: qovluqlar ölçüsünə görə düzülür. Qovluğu bütöv işarələyin, ya da içinə girib ayrı faylları seçin.' Foreground='#A9B6CC' TextWrapping='Wrap' Margin='0,3,0,0'/></StackPanel></Border>
          <TextBlock Text='Proqramlar bölməsi' FontSize='17' FontWeight='Bold' Foreground='#38BDF8' Margin='0,8,0,10'/>
          <Border Background='#1A2538' CornerRadius='10' Padding='16,11' Margin='0,0,0,8'><StackPanel><TextBlock Text='Proqramı sil' FontWeight='SemiBold'/><TextBlock Text='Seçdiyiniz proqramın öz silicisini açır. Silinəndən sonra qalıqları axtarır.' Foreground='#A9B6CC' TextWrapping='Wrap' Margin='0,3,0,0'/></StackPanel></Border>
          <Border Background='#1A2538' CornerRadius='10' Padding='16,11' Margin='0,0,0,8'><StackPanel><TextBlock Text='Qalıqlar pəncərəsi' FontWeight='SemiBold'/><TextBlock Text='Proqramdan qalan qovluq, qısayol və qeydləri göstərir. Yalnız işarəlilər silinir. Tanımadığınıza toxunmayın.' Foreground='#A9B6CC' TextWrapping='Wrap' Margin='0,3,0,0'/></StackPanel></Border>
          <Border Background='#1A2538' CornerRadius='10' Padding='16,11' Margin='0,0,0,8'><StackPanel><TextBlock Text='Proqramın qovluğunu aç' FontWeight='SemiBold'/><TextBlock Text='Proqramın quraşdırıldığı qovluğu açır.' Foreground='#A9B6CC' TextWrapping='Wrap' Margin='0,3,0,0'/></StackPanel></Border>
          <Border Background='#1A2538' CornerRadius='10' Padding='16,11' Margin='0,0,0,8'><StackPanel><TextBlock Text='Siyahını təzələ' FontWeight='SemiBold'/><TextBlock Text='Proqramların siyahısını yenidən oxuyur.' Foreground='#A9B6CC' TextWrapping='Wrap' Margin='0,3,0,0'/></StackPanel></Border>
          <Border Background='#1A2538' CornerRadius='10' Padding='16,11' Margin='0,0,0,8'><StackPanel><TextBlock Text='Windows-da aç' FontWeight='SemiBold'/><TextBlock Text='Windows-un öz proqram siyahısını açır.' Foreground='#A9B6CC' TextWrapping='Wrap' Margin='0,3,0,0'/></StackPanel></Border>
          <TextBlock Text='Yeni versiya' FontSize='17' FontWeight='Bold' Foreground='#38BDF8' Margin='0,8,0,10'/>
          <Border Background='#1A2538' CornerRadius='10' Padding='16,11' Margin='0,0,0,8'><StackPanel><TextBlock Text='Yeni versiyanı yoxla' FontWeight='SemiBold'/><TextBlock Text='İnternetdən yeni versiya olub-olmadığına baxır. Proqram açılanda bunu özü də edir.' Foreground='#A9B6CC' TextWrapping='Wrap' Margin='0,3,0,0'/></StackPanel></Border>
          <Border Background='#1A2538' CornerRadius='10' Padding='16,11' Margin='0,0,0,8'><StackPanel><TextBlock Text='Yeni versiyanı quraşdır' FontWeight='SemiBold'/><TextBlock Text='Yalnız yeni versiya olanda görünür. Yükləyir və proqramı yenidən açır.' Foreground='#A9B6CC' TextWrapping='Wrap' Margin='0,3,0,0'/></StackPanel></Border>
          <Border Background='#1A2538' CornerRadius='10' Padding='16,11' Margin='0,0,0,8'><StackPanel><TextBlock Text='Dil və görünüş' FontWeight='SemiBold'/><TextBlock Text='Ayarlar bölməsindən dili və tünd və ya açıq görünüşü seçin. Proqram yenidən açılacaq.' Foreground='#A9B6CC' TextWrapping='Wrap' Margin='0,3,0,0'/></StackPanel></Border>
        </StackPanel>
      </ScrollViewer>
    </DockPanel>

    <StackPanel x:Name='AboutPage' Margin='24,20' Visibility='Collapsed'>
      <TextBlock Text='Ayarlar' FontSize='26' FontWeight='Bold'/>
      <Border Background='#1A2538' CornerRadius='14' Padding='22' Margin='0,16,0,0' HorizontalAlignment='Left' Width='560'>
        <StackPanel>
          <TextBlock Text='Dil' FontWeight='SemiBold' Margin='0,0,0,10'/>
          <StackPanel Orientation='Horizontal'>
            <RadioButton x:Name='LangAz' GroupName='lang' Style='{StaticResource Option}' Content='Azərbaycan'/>
            <RadioButton x:Name='LangEn' GroupName='lang' Style='{StaticResource Option}' Content='English'/>
            <RadioButton x:Name='LangRu' GroupName='lang' Style='{StaticResource Option}' Content='Русский'/>
          </StackPanel>
          <TextBlock Text='Görünüş' FontWeight='SemiBold' Margin='0,20,0,10'/>
          <StackPanel Orientation='Horizontal'>
            <RadioButton x:Name='ThemeDark' GroupName='theme' Style='{StaticResource Option}' Content='Tünd'/>
            <RadioButton x:Name='ThemeLight' GroupName='theme' Style='{StaticResource Option}' Content='Açıq'/>
          </StackPanel>
        </StackPanel>
      </Border>
      <Border Background='#1A2538' CornerRadius='14' Padding='22' Margin='0,16,0,0' HorizontalAlignment='Left' Width='560'>
        <StackPanel>
          <TextBlock x:Name='AboutVersion' FontSize='22' FontWeight='Bold'/>
          <TextBlock Text='Proqram hər açılanda internet varsa yeni versiyanı yoxlayır.' Foreground='#A9B6CC' TextWrapping='Wrap' Margin='0,8,0,16'/>
          <Button x:Name='Check' Content='Yeni versiyanı yoxla' HorizontalAlignment='Left' Margin='0'/>
        </StackPanel>
      </Border>
    </StackPanel>
      </Grid>
    </DockPanel>

    <Grid x:Name='Overlay' Background='#C0000000' Visibility='Collapsed'>
      <Border Background='#1C283D' CornerRadius='16' Padding='28' Width='560' VerticalAlignment='Center'>
        <StackPanel>
          <TextBlock x:Name='DlgTitle' FontSize='20' FontWeight='Bold'/>
          <ScrollViewer MaxHeight='300' Margin='0,14,0,22' VerticalScrollBarVisibility='Auto'>
            <TextBlock x:Name='DlgText' TextWrapping='Wrap' Foreground='#D1D5DB'/>
          </ScrollViewer>
          <ScrollViewer x:Name='DlgScroll' MaxHeight='320' Margin='0,-8,0,22' Visibility='Collapsed' VerticalScrollBarVisibility='Auto'>
            <ItemsControl x:Name='DlgList'>
              <ItemsControl.ItemTemplate>
                <DataTemplate>
                  <CheckBox IsChecked='{Binding Checked, Mode=TwoWay}' Margin='0,0,0,12'>
                    <StackPanel Width='440'>
                      <TextBlock Text='{Binding Path}' TextWrapping='Wrap' FontSize='13'/>
                      <TextBlock FontSize='12' Foreground='#7C8AA5'><Run Text='{Binding Type, Mode=OneWay}'/> · <Run Text='{Binding Note, Mode=OneWay}'/></TextBlock>
                    </StackPanel>
                  </CheckBox>
                </DataTemplate>
              </ItemsControl.ItemTemplate>
            </ItemsControl>
          </ScrollViewer>
          <StackPanel Orientation='Horizontal' HorizontalAlignment='Right'>
            <Button x:Name='DlgNo' Content='Ləğv et'/>
            <Button x:Name='DlgYes' Content='Bəli, sil' Foreground='#FFFFFF' Background='#DC2626' Margin='0'/>
          </StackPanel>
        </StackPanel>
      </Border>
    </Grid>
  </Grid>
</Window>";

        Window win;
        Scanner scanner;
        bool scanning, deleting;
        readonly List<Row> rows = new List<Row>();
        Action confirmed;
        readonly DispatcherTimer timer = new DispatcherTimer();
        string shot, page = "clean", drive = "";

        T Get<T>(string name) where T : class { return win.FindName(name) as T; }

        public static string Format(long b)
        {
            if (b >= 1L << 30) return (b / (double)(1L << 30)).ToString("N2") + " GB";
            if (b >= 1L << 20) return (b / (double)(1L << 20)).ToString("N0") + " MB";
            return Math.Ceiling(b / 1024.0).ToString("N0") + " KB";
        }

        static Brush Hex(string c) { return (Brush)new BrushConverter().ConvertFromString(Prefs.Color(c)); }

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        [STAThread]
        static void Main(string[] args)
        {
            App app = new App();
            Updater.Cleanup(ExePath);
            Prefs.Load();
            if (args.Length >= 2 && args[0] == "--shot") app.shot = args[1];
            if (args.Length == 3 && app.shot != null) app.page = args[2];
            app.Start();
        }

        void Start()
        {
            win = (Window)XamlReader.Parse(Prefs.Theme(L.Xaml(Xaml)));
            BitmapFrame icon = BitmapFrame.Create(Assembly.GetExecutingAssembly().GetManifestResourceStream("icon.png"), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            win.Icon = icon;
            Get<Image>("Logo").Source = icon;
            if (shot != null)
            {
                win.WindowStartupLocation = WindowStartupLocation.Manual;
                win.Left = -20000; win.ShowInTaskbar = false; win.ShowActivated = false;
                string[] size = (Environment.GetEnvironmentVariable("DT_SIZE") ?? "").Split('x'); // yoxlama ucun olcu
                if (size.Length == 2) { win.Width = double.Parse(size[0]); win.Height = double.Parse(size[1]); }
            }
            // pencere kicik olanda butun gorunus mutenasib kicilir, duzulus pozulmur
            win.Width = Math.Min(win.Width, SystemParameters.WorkArea.Width);
            win.Height = Math.Min(win.Height, SystemParameters.WorkArea.Height);
            win.SizeChanged += delegate { Fit(); };
            win.SourceInitialized += delegate
            {
                int on = Prefs.Light ? 0 : 1; // basliq zolagi
                IntPtr handle = new WindowInteropHelper(win).Handle;
                DwmSetWindowAttribute(handle, 20, ref on, 4);
                int caption = Prefs.Light ? 0x00F8F2EE : 0x002B1A11; // #111A2B (BGR), Windows 11
                DwmSetWindowAttribute(handle, 35, ref caption, 4);
            };

            Click("Scan", delegate { if (scanning) scanner.Cancel = true; else if (TreeMode) RescanTree(); else Scan(); });
                  Click("Admin", RestartAsAdmin);
            Click("Safe", delegate { foreach (Row r in rows) if (r.Item.Kind != Kind.Big) r.Checked = true; });
            Click("None", delegate { if (TreeMode) ClearMarked(); else foreach (Row r in rows) r.Checked = false; });
            Click("Open", delegate { if (TreeMode) ExploreTree(); else OpenFolder(); });
            Click("Delete", delegate { if (TreeMode) AskDeleteMarked(); else AskDelete(); });
            Get<RadioButton>("FTree").Checked += delegate { ShowMode(); };
            Get<RadioButton>("FTree").Unchecked += delegate { ShowMode(); };
            Click("DlgNo", delegate { Get<Grid>("Overlay").Visibility = Visibility.Collapsed; Get<DockPanel>("Main").IsEnabled = true; });
            Click("DlgYes", delegate
            {
                Get<Grid>("Overlay").Visibility = Visibility.Collapsed;
                Get<DockPanel>("Main").IsEnabled = true;
                if (confirmed != null) confirmed();
            });
            foreach (string f in new string[] { "FAll", "FJunk", "FBig", "FCare" })
                Get<RadioButton>(f).Checked += delegate { Filter(); };
            foreach (string m in new string[] { "Min50", "Min100", "Min500" })
                Get<RadioButton>(m).Checked += delegate { if (scanner != null && !scanning && !deleting) Scan(); };

            using (WindowsIdentity id = WindowsIdentity.GetCurrent())
                if (new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator))
                    Get<Button>("Admin").Visibility = Visibility.Collapsed;

            SetupPages();
            SetupFolders();
            ShowDisks();
            timer.Interval = TimeSpan.FromMilliseconds(200);
            timer.Tick += delegate
            {
                if (scanning) Get<TextBlock>("BusyText").Text = L.T("Axtarılır... ") + scanner.Results.Count + L.T(" nəticə");
                if (scanning) Get<TextBlock>("Status").Text = scanner.Current;
            };
            win.ContentRendered += delegate
            {
                if (page == "dlg") { Get<RadioButton>("NavApps").IsChecked = true; return; }
                if (page != "clean")
                {
                    if (page == "folders") { ShowDisks(); Get<RadioButton>("FTree").IsChecked = true; OpenDrive(Scanner.Drives()[0].RootDirectory.FullName); return; }
                    Get<RadioButton>(page == "apps" ? "NavApps" : page == "help" ? "NavHelp" : "NavAbout").IsChecked = true;
                    if (page != "apps") SaveShot();
                    return;
                }
                if (shot != null) { Scan(); return; }
                // axtaris ozu baslamir: istifadeci duymeni basir
                ShowDisks();
                Get<Button>("Scan").Content = L.T("Diski yoxla");
                Get<TextBlock>("Status").Text = L.T("Axtarışa başlamaq üçün \"Diski yoxla\" düyməsini basın");
                CheckUpdate(false);
            };
            win.Closing += delegate(object s, CancelEventArgs e)
            {
                if (deleting) e.Cancel = true;
                else if (scanner != null) scanner.Cancel = true;
            };
            new Application().Run(win);
        }

        double scale = 1;

        // 1220x720 duzulusun rahat sigdigi olcudur
        void Fit()
        {
            FrameworkElement view = (FrameworkElement)win.Content;
            double w = win.ActualWidth - 16, h = win.ActualHeight - 39; // cerceve ve basliq
            scale = Math.Max(0.5, Math.Min(1, Math.Min(w / 1220, h / 720)));
            view.LayoutTransform = new ScaleTransform(scale, scale);
        }

        void Click(string name, Action action)
        {
            Get<Button>(name).Click += delegate { action(); };
        }

        // disk kartlari ozu secim duymesidir
        void ShowDisks()
        {
            StackPanel panel = Get<StackPanel>("Disks");
            panel.Children.Clear();
            StackPanel all = new StackPanel();
            all.Children.Add(new TextBlock { Text = L.T("Bütün disklər"), FontWeight = FontWeights.SemiBold });
            AddDiskCard(panel, all, "");
            foreach (DriveInfo d in Scanner.Drives())
            {
                double used = 1 - d.AvailableFreeSpace / (double)d.TotalSize;
                StackPanel s = new StackPanel();
                DockPanel head = new DockPanel { Margin = new Thickness(0, 0, 0, 5) };
                TextBlock free = new TextBlock { Text = Format(d.AvailableFreeSpace) + L.T(" boş"), FontSize = 15, FontWeight = FontWeights.Bold };
                DockPanel.SetDock(free, Dock.Right);
                head.Children.Add(free);
                head.Children.Add(new TextBlock { Text = L.T("Disk ") + d.Name.TrimEnd('\\'), VerticalAlignment = VerticalAlignment.Center, Foreground = Hex("#A9B6CC") });
                s.Children.Add(head);
                s.Children.Add(new ProgressBar { Maximum = 1, Value = used, Height = 5, BorderThickness = new Thickness(0), Background = Hex("#2C3A54"), Foreground = Hex(used > 0.9 ? "#F87171" : used > 0.75 ? "#FBBF24" : "#38BDF8") });
                s.Children.Add(new TextBlock { Text = L.T("Cəmi ") + Format(d.TotalSize) + " · " + (used * 100).ToString("N0") + L.T("% dolu"), FontSize = 12, Foreground = Hex("#7C8AA5"), Margin = new Thickness(0, 4, 0, 0) });
                AddDiskCard(panel, s, d.RootDirectory.FullName);
            }
        }

        void AddDiskCard(StackPanel panel, UIElement content, string root)
        {
            RadioButton card = new RadioButton();
            card.Style = (Style)win.FindResource("DiskCard");
            card.GroupName = "drive";
            card.Content = content;
            card.IsChecked = drive == root;
            card.Checked += delegate
            {
                drive = root;
                // kohne netice basqa diske aiddir: temizlenir, axtarisi istifadeci baslayir
                rows.Clear();
                Filter();
                UpdateSelected();
                Get<TextBlock>("Status").Text = L.T("Axtarışa başlamaq üçün \"Diski yoxla\" düyməsini basın");
                Get<Button>("Scan").Content = L.T("Diski yoxla");
                ResetTree();
            };
            panel.Children.Add(card);
        }

        void SetBusy(bool busy)
        {
            Get<StackPanel>("Disks").IsEnabled = !busy;
            Get<RadioButton>("FTree").IsEnabled = !busy;
            Get<StackPanel>("Busy").Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
            foreach (string n in new string[] { "Safe", "None", "Open", "Delete" }) Get<Button>(n).IsEnabled = !busy;
            foreach (string n in new string[] { "Min50", "Min100", "Min500" }) Get<RadioButton>(n).IsEnabled = !busy;
        }

        void Scan()
        {
            ShowDisks();
            rows.Clear();
            Filter();
            scanner = new Scanner();
            scanner.OnlyDrive = drive;
            scanner.MinBytes = (Get<RadioButton>("Min50").IsChecked == true ? 50L : Get<RadioButton>("Min500").IsChecked == true ? 500L : 100L) << 20;
            scanning = true;
            SetBusy(true);
            Get<Button>("Scan").Content = L.T("Axtarışı dayandır");
            UpdateSelected();
            timer.Start();
            tree = null; // qovluq olculeri teze axtarisda yeniden oxunacaq
            Scanner current = scanner;
            Background(delegate { current.Setup(); current.Run(); }, delegate
            {
                timer.Stop();
                scanning = false;
                SetBusy(false);
                Get<Button>("Scan").Content = L.T("Diski yenidən yoxla");
                current.Results.Sort(delegate(Item a, Item b) { return b.Size.CompareTo(a.Size); });
                foreach (Item i in current.Results) rows.Add(new Row { Item = i, Changed = UpdateSelected });
                Filter();
                long total = 0; foreach (Row r in rows) total += r.Item.Size;
                Get<TextBlock>("Status").Text = (current.Cancel ? L.T("Axtarış dayandırıldı") : L.T("Hazırdır")) + " · " + rows.Count + L.T(" nəticə, ") + Format(total);
                if (shot != null) SaveShot();
            });
        }

        void Background(Action work, Action done)
        {
            Thread t = new Thread(delegate()
            {
                try { work(); }
                catch (Exception ex) { win.Dispatcher.BeginInvoke((Action)delegate { Message(L.T("Xəta"), ex.Message); }); }
                win.Dispatcher.BeginInvoke(done);
            });
            t.SetApartmentState(ApartmentState.STA);
            t.IsBackground = true;
            t.Start();
        }

        void Filter()
        {
            List<Row> shown = rows.FindAll(delegate(Row r)
            {
                if (Get<RadioButton>("FJunk").IsChecked == true) return r.Item.Kind != Kind.Big;
                if (Get<RadioButton>("FBig").IsChecked == true) return r.Item.Kind == Kind.Big;
                if (Get<RadioButton>("FCare").IsChecked == true) return r.Item.Careful;
                return true;
            });
            Get<ListBox>("List").ItemsSource = shown;
        }

        List<Row> Selected() { return rows.FindAll(delegate(Row r) { return r.Checked; }); }

        void UpdateSelected()
        {
            if (TreeMode) { UpdateMarked(); return; }
            List<Row> sel = Selected();
            long sum = 0; foreach (Row r in sel) sum += r.Item.Size;
            Get<Button>("Delete").Content = sel.Count == 0 ? L.T("İşarələnənləri sil") : L.T("İşarələnənləri sil (") + sel.Count + ") · " + Format(sum);
        }

        void Dialog(string title, string text, Action yes) { Dialog(title, text, L.T("Bəli, sil"), yes); }

        void Dialog(string title, string text, string yesText, Action yes)
        {
            Get<Button>("DlgYes").Content = yesText;
            Get<ScrollViewer>("DlgScroll").Visibility = Visibility.Collapsed;
            Get<TextBlock>("DlgTitle").Text = title;
            Get<TextBlock>("DlgText").Text = text;
            confirmed = yes;
            Get<Button>("DlgYes").Visibility = yes == null ? Visibility.Collapsed : Visibility.Visible;
            Get<Button>("DlgNo").Content = yes == null ? L.T("Bağla") : L.T("Ləğv et");
            Get<DockPanel>("Main").IsEnabled = false;
            Get<Grid>("Overlay").Visibility = Visibility.Visible;
        }

        void Message(string title, string text) { Dialog(title, text, null); }

        void AskDelete()
        {
            // secilenler filtr altinda gizli qalsa da siyahida gosterilir
            List<Row> sel = Selected();
            if (sel.Count == 0) { Message(L.T("Heç nə seçilməyib"), L.T("Silmək istədiyiniz sətirləri işarələyin.")); return; }
            bool toBin = Get<CheckBox>("ToBin").IsChecked == true;
            long sum = 0; string names = ""; bool junk = false, big = false;
            foreach (Row r in sel)
            {
                sum += r.Item.Size;
                names += "\n• " + r.Item.Path + "  (" + r.Size + ")";
                if (r.Item.Kind == Kind.Big) big = true; else junk = true;
            }
            string text = "";
            if (junk) text += L.T("Zibil və səbət həmişəlik silinəcək.\n");
            if (big) text += toBin ? L.T("Böyük fayllar səbətə atılacaq.\n") : L.T("DİQQƏT: böyük fayllar həmişəlik silinəcək!\n");
            Dialog(sel.Count + L.T(" sətir silinsin? (") + Format(sum) + ")", text + names, delegate { DoDelete(sel, toBin); });
        }

        void DoDelete(List<Row> sel, bool toBin)
        {
            deleting = true;
            SetBusy(true);
            Get<Button>("Scan").IsEnabled = false;
            Get<TextBlock>("BusyText").Text = L.T("Silinir...");
            Get<ListBox>("List").Visibility = Visibility.Hidden;
            // evvel sebet bosaldilir ki, indi sebete atilanlar silinmesin
            sel.Sort(delegate(Row a, Row b) { return (a.Item.Kind != Kind.Bin).CompareTo(b.Item.Kind != Kind.Bin); });
            List<Row> gone = new List<Row>();
            List<string> failed = new List<string>();
            Scanner current = scanner;
            Background(delegate
            {
                foreach (Row r in sel)
                {
                    try { current.Delete(r.Item, toBin); gone.Add(r); }
                    catch (Exception ex) { failed.Add(r.Item.Path + " : " + ex.Message); }
                }
            }, delegate
            {
                deleting = false;
                SetBusy(false);
                Get<Button>("Scan").IsEnabled = true;
                Get<ListBox>("List").Visibility = Visibility.Visible;
                foreach (Row r in gone) rows.Remove(r);
                tree = null;
                Filter();
                UpdateSelected();
                ShowDisks();
                string text = gone.Count + L.T(" sətir silindi.");
                if (toBin && gone.Exists(delegate(Row r) { return r.Item.Kind == Kind.Big; }))
                    text += L.T("\n\nSəbətə atılanlar hələ yer tutur. Yer açmaq üçün 'Diski yenidən yoxla' basıb 'Zibil səbəti'ni silin.");
                if (failed.Count > 0) text += L.T("\n\nSilinməyənlər:\n") + string.Join("\n", failed.ToArray());
                Message(L.T("Bitdi"), text);
            });
        }

        void OpenFolder()
        {
            Row r = Get<ListBox>("List").SelectedItem as Row;
            if (r == null) { Message(L.T("Sətir seçilməyib"), L.T("Əvvəlcə siyahıda bir sətrin üstünə klikləyin.")); return; }
            if (r.Item.Kind == Kind.Bin) Process.Start("explorer.exe", "shell:RecycleBinFolder");
            else if (r.Item.Kind == Kind.Junk) Process.Start("explorer.exe", "\"" + r.Item.Path + "\"");
            else Process.Start("explorer.exe", "/select,\"" + r.Item.Path + "\"");
        }

        void RestartAsAdmin()
        {
            if (deleting) return;
            try
            {
                ProcessStartInfo p = new ProcessStartInfo(Assembly.GetExecutingAssembly().Location);
                p.Verb = "runas";
                Process.Start(p);
                win.Close();
            }
            catch (Win32Exception) { } // istifadeci imtina etdi
        }

        void SaveShot()
        {
            win.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, (Action)delegate
            {
                FrameworkElement root = (FrameworkElement)win.Content;
                RenderTargetBitmap bmp = new RenderTargetBitmap((int)(root.ActualWidth * scale), (int)(root.ActualHeight * scale), 96, 96, PixelFormats.Pbgra32);
                DrawingVisual v = new DrawingVisual();
                using (DrawingContext c = v.RenderOpen())
                {
                    Rect area = new Rect(0, 0, root.ActualWidth * scale, root.ActualHeight * scale);
                    c.DrawRectangle(win.Background, null, area);
                    c.DrawRectangle(new VisualBrush(root) { ViewboxUnits = BrushMappingMode.Absolute, Viewbox = area }, null, area);
                }
                bmp.Render(v);
                PngBitmapEncoder png = new PngBitmapEncoder();
                png.Frames.Add(BitmapFrame.Create(bmp));
                using (FileStream f = File.Create(shot)) png.Save(f);
                win.Close();
            });
        }
    }
}
