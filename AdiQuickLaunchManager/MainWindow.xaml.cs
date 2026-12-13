using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Windows.UI.Shell;
using AdiQuickLaunchLib;
using Windows.Foundation.Metadata; // For ApiInformation

using ComTypes = System.Runtime.InteropServices.ComTypes;

namespace AdiQuickLaunchManager
{
   /// <summary>
   /// Interaction logic for MainWindow.xaml
   /// </summary>
   public partial class MainWindow : Window
   {
      public ObservableCollection<QuickLauncher> Launchers { get; set; }
      private readonly Dictionary<QuickLauncher, string> _editOriginals = new();
      private Point _dragStartPoint;
      private QuickLauncher.QuickItem? _draggedItem;
      
      public MainWindow()
      {
         InitializeComponent();


         Launchers = Shared.LoadLaunchers();
         DataContext = this;
      }


      private string GetUniqueLauncherName()
      {
         int counter = Launchers.Count + 1;
         string baseName = "New Launcher";
         string newName;

         do
         {
            newName = $"{baseName} {counter}";
            counter++;
         }
         while (Launchers.Any(l => string.Equals(l.Name, newName, StringComparison.OrdinalIgnoreCase)));

         return newName;
      }

      private void AddLauncher_Click(object sender, RoutedEventArgs e)
      {

         string uniqueName = GetUniqueLauncherName();


         var launcher = new QuickLauncher { Name = uniqueName }; // start empty
         Launchers.Add(launcher);
         LaunchersList.SelectedItem = launcher;

         // mark editing and remember original (empty)
         _editOriginals[launcher] = "";
         launcher.IsEditing = true;

         // ensure the visual exists and focus the editor
         Dispatcher.BeginInvoke(new Action(() =>
         {
            if (LaunchersList.ItemContainerGenerator.ContainerFromItem(launcher) is ListBoxItem item)
            {
               var tb = FindVisualChild<TextBox>(item);
               if (tb != null)
               {
                  tb.Focus();
                  tb.SelectAll();
                  LaunchersList.ScrollIntoView(launcher);
               }
            }
         }), System.Windows.Threading.DispatcherPriority.ContextIdle);
      }

      private void EditorTextBox_Loaded(object sender, RoutedEventArgs e)
      {
         if (sender is TextBox tb && tb.DataContext is QuickLauncher launcher)
         {
            // keep original if not stored yet
            if (!_editOriginals.ContainsKey(launcher))
               _editOriginals[launcher] = launcher.Name;

            // if the model says we're editing, focus/select
            if (launcher.IsEditing)
            {
               Dispatcher.BeginInvoke(new Action(() =>
               {
                  tb.Focus();
                  tb.SelectAll();
                  LaunchersList.ScrollIntoView(launcher);
               }), System.Windows.Threading.DispatcherPriority.Input);
            }
         }
      }

      private void EditorTextBox_KeyDown(object sender, KeyEventArgs e)
      {
         if (sender is TextBox tb && tb.DataContext is QuickLauncher launcher)
         {
            if (e.Key == Key.Enter)
            {
               // commit
               launcher.IsEditing = false;
               e.Handled = true;
               _editOriginals.Remove(launcher);
               LaunchersList.Focus(); // move focus away so visual swaps back
            }
            else if (e.Key == Key.Escape)
            {
               // cancel - restore original
               if (_editOriginals.TryGetValue(launcher, out var orig))
                  launcher.Name = orig;
               launcher.IsEditing = false;
               e.Handled = true;
               _editOriginals.Remove(launcher);
               LaunchersList.Focus();
            }
         }
      }

      private void EditorTextBox_LostFocus(object sender, RoutedEventArgs e)
      {
         if (sender is TextBox tb && tb.DataContext is QuickLauncher launcher)
         {
            // If user left it blank and this was a brand-new empty item, remove it.
            if (string.IsNullOrWhiteSpace(launcher.Name))
            {
               if (_editOriginals.TryGetValue(launcher, out var orig) && string.IsNullOrWhiteSpace(orig))
               {
                  // new empty launcher -> remove
                  Launchers.Remove(launcher);
               }
               else if (_editOriginals.TryGetValue(launcher, out var orig2))
               {
                  // restore previous value if we have it
                  launcher.Name = orig2;
               }
            }

            launcher.IsEditing = false;
            _editOriginals.Remove(launcher);
         }
      }

      private T FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
      {
         for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
         {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T correctlyTyped)
               return correctlyTyped;

            var result = FindVisualChild<T>(child);
            if (result != null)
               return result;
         }
         return null;
      }

      private void CreateLauncher_Click(object sender, RoutedEventArgs e)
      {
         if (LaunchersList.SelectedItem is QuickLauncher launcher)
         {
            CreateExecutableAndShortcut(launcher);
         }
         else
         {
            MessageBox.Show("Please select a launcher first.",
               "No Launcher Selected",
               MessageBoxButton.OK,
               MessageBoxImage.Warning);
         }
      }

      private void CreateExecutableAndShortcut(QuickLauncher launcher)
      {
         string manufacturer = "AdiSoft";
         string productName = "AdiQuickLauncher";

         string sQLauncherPath = GetApplicationInstallPath();
#if DEBUG
         sQLauncherPath = @"D:\Development\AdiSoft\AdiQuickLaunch\AdiQuickLaunch\bin\x64\Debug\net10.0-windows10.0.22621.0";
#endif
         string sQLaunchAppl = Path.Combine(sQLauncherPath, @"AdiQuickLaunch.exe");



         string sDestLink = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), $"{launcher.Name}.lnk");

         string lauchnerProfile = Path.Combine(Shared.GetDataFolder(), $"{launcher.Id}.json");

         CreateShortcut(sDestLink, sQLaunchAppl, lauchnerProfile, launcher.IconPath);

         MessageBox.Show(
            $"Shortcut '{launcher.Name}' created on Desktop.\n\n" +
            $"To add to taskbar:\n" +
            $"1. Find '{launcher.Name}' on your Desktop\n" +
            $"2. Right-click it → 'Pin to taskbar'\n" +
            $"3. You can then delete the desktop shortcut",
            "Pin to Taskbar",
            MessageBoxButton.OK,
            MessageBoxImage.Information);

         //PinToTaskbarButton_Click(null, null);
      }
      
      // private async void PinToTaskbarButton_Click(object sender, RoutedEventArgs e)
      // {
      //    // 1. Check if the TaskbarManager API is available on the current Windows version.
      //    if (ApiInformation.IsTypePresent("Windows.UI.Shell.TaskbarManager"))
      //    {
      //       TaskbarManager taskbarManager = TaskbarManager.GetDefault();
      //
      //       // 2. Check if the app is already pinned.
      //       if (!await taskbarManager.IsCurrentAppPinnedAsync())
      //       {
      //          // 3. Request pin. This will show the user confirmation dialog.
      //          bool isPinned = await taskbarManager.RequestPinCurrentAppAsync();
      //
      //          if (isPinned)
      //          {
      //             // Success!
      //             MessageBox.Show("App successfully pinned to the taskbar.");
      //          }
      //          else
      //          {
      //             // User clicked 'No' or dismissed the prompt.
      //             MessageBox.Show("Pin request declined or failed.");
      //          }
      //       }
      //       else
      //       {
      //          MessageBox.Show("App is already pinned to the taskbar.");
      //       }
      //    }
      //    else
      //    {
      //       MessageBox.Show("Taskbar pinning API is not supported on this version of Windows.");
      //    }
      // }

      private string GetApplicationInstallPath()
      {
         
         string sBaseDir = AppDomain.CurrentDomain.BaseDirectory;
         string sPath = Path.Combine(sBaseDir, "AdiQuickLaunchItem");
         return sPath;
      }
      
      private void CreateShortcut(string shortcutPath, string targetExe, string? arguments = null, string? iconPath = null)
      {
         var shellLink = (AdiQuickLaunchLib.IconHelper.IShellLink)new AdiQuickLaunchLib.IconHelper.ShellLink();

         shellLink.SetPath(targetExe);
         shellLink.SetWorkingDirectory(Path.GetDirectoryName(targetExe) ?? "");
         shellLink.SetShowCmd(1); // SW_SHOWNORMAL

         if (!string.IsNullOrEmpty(arguments))
            shellLink.SetArguments(arguments);

         if (!string.IsNullOrEmpty(iconPath))
            shellLink.SetIconLocation(iconPath, 0);
         else
            shellLink.SetIconLocation(targetExe, 0);

         var persist = (ComTypes.IPersistFile)shellLink;
         persist.Save(shortcutPath, false);
      }

      private void AddFolder_Click(object sender, RoutedEventArgs e)
      {
         if (LaunchersList.SelectedItem is QuickLauncher launcher)
         {
            var dialog = new EditItemDialog(isDirectory: true) { Owner = this };
            if (dialog.ShowDialog() == true)
            {
               launcher.Items.Add(new QuickLauncher.QuickItem
               {
                  Name = dialog.ItemName,
                  Path = dialog.ItemPath,
                  IsDirectory = dialog.ItemIsDirectory,
                  Order = launcher.Items.Count
               });
               Shared.SaveLauncher(launcher);
            }
         }
         else
         {
            MessageBox.Show("Please select a launcher first.",
               "No Launcher Selected",
               MessageBoxButton.OK,
               MessageBoxImage.Warning);
         }
      }
      
      private void AddItem_Click(object sender, RoutedEventArgs e)
      {
         if (LaunchersList.SelectedItem is QuickLauncher launcher)
         {
            var dialog = new EditItemDialog(isDirectory: false) { Owner = this };
            if (dialog.ShowDialog() == true)
            {
               launcher.Items.Add(new QuickLauncher.QuickItem
               {
                  Name = dialog.ItemName,
                  Path = dialog.ItemPath,
                  Parameters = dialog.ItemParameters,
                  IsDirectory = dialog.ItemIsDirectory,
                  Order = launcher.Items.Count
               });
               Shared.SaveLauncher(launcher);
            }
         }
         else
         {
            MessageBox.Show("Please select a launcher first.",
               "No Launcher Selected",
               MessageBoxButton.OK,
               MessageBoxImage.Warning);
         }
      }

      private void RemoveFolder_Click(object sender, RoutedEventArgs e)
      {
         if (LaunchersList.SelectedItem is QuickLauncher launcher && FoldersList.SelectedItem is QuickLauncher.QuickItem item)
         {
            var result = MessageBox.Show(
               $"Remove '{item.Name}'?", "Confirm Remove",
               MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
               launcher.Items.Remove(item);
               Shared.SaveLauncher(launcher);
            }
         }
         else
         {
            MessageBox.Show("Please select a launcher first.",
               "No Launcher Selected",
               MessageBoxButton.OK,
               MessageBoxImage.Warning);
         }
      }

      private void ChangeIcon_Click(object sender, RoutedEventArgs e)
      {
         if (LaunchersList.SelectedItem is QuickLauncher launcher)
         {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
               Title = "Select Icon",
               Filter = "Icon Files (*.ico)|*.ico|Image Files (*.png;*.jpg)|*.png;*.jpg|Executable Files (*.exe)|*.exe|All Files (*.*)|*.*"
            };

            if (dialog.ShowDialog() == true)
            {
               // Save the selected icon path
               launcher.IconPath = dialog.FileName;
               Shared.SaveLauncher(launcher);
            }
         }
         else
         {
            MessageBox.Show("Please select a launcher first.",
               "No Launcher Selected",
               MessageBoxButton.OK,
               MessageBoxImage.Warning);
         }
      }

      private void MainWindow_Closing(object? sender, CancelEventArgs e)
      {
         foreach (QuickLauncher laucher in LaunchersList.Items)
         {
            if(laucher.CheckIsDirty())
               Shared.SaveLauncher(laucher);
         }
      }
      
      private void FoldersList_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
      {
         _dragStartPoint = e.GetPosition(null);
         _draggedItem = (e.OriginalSource as FrameworkElement)?.DataContext as QuickLauncher.QuickItem;
      }

      private void FoldersList_PreviewMouseMove(object sender, MouseEventArgs e)
      {
         if (e.LeftButton != MouseButtonState.Pressed || _draggedItem == null) return;

         var diff = _dragStartPoint - e.GetPosition(null);
         if (Math.Abs(diff.X) < SystemParameters.MinimumHorizontalDragDistance &&
             Math.Abs(diff.Y) < SystemParameters.MinimumVerticalDragDistance) return;

         DragDrop.DoDragDrop(FoldersList, new DataObject(typeof(QuickLauncher.QuickItem), _draggedItem), DragDropEffects.Move);
         _draggedItem = null;
      }
      
      private void HandleFileDrop(DragEventArgs e)
      {
         var launcher = LaunchersList.SelectedItem as QuickLauncher;
         if (launcher == null) return;

         var paths = (string[])e.Data.GetData(DataFormats.FileDrop);
         foreach (string path in paths)
         {
            string resolvedPath = path;
            bool isDir = Directory.Exists(path);

            if (!isDir && Path.GetExtension(path).Equals(".lnk", StringComparison.OrdinalIgnoreCase))
            {
               string resolved = Shared.ResolveShortcut(path);
               if (!string.IsNullOrEmpty(resolved))
               {
                  resolvedPath = resolved;
                  isDir = Directory.Exists(resolved);
               }
            }

            if (launcher.Items.Any(i => i.Path.Equals(resolvedPath, StringComparison.OrdinalIgnoreCase)))
               continue;

            launcher.Items.Add(new QuickLauncher.QuickItem
            {
               Name = Path.GetFileNameWithoutExtension(path),
               Path = resolvedPath,
               IsDirectory = isDir,
               Order = launcher.Items.Count
            });
         }
         Shared.SaveLauncher(launcher);
         return;
      }

      private void HandleReorderDrop(DragEventArgs e)
      {
         var draggedItem = e.Data.GetData(typeof(QuickLauncher.QuickItem)) as QuickLauncher.QuickItem;
         if (draggedItem == null) return;

         var target = (e.OriginalSource as FrameworkElement)?.DataContext as QuickLauncher.QuickItem;
         if (target == null || target == draggedItem) return;
         
         // Block cross-type drops
         if (draggedItem.IsDirectory != target.IsDirectory) return;

         var launcher = LaunchersList.SelectedItem as QuickLauncher;
         if (launcher == null) return;

         int oldIndex = launcher.Items.IndexOf(draggedItem);
         int newIndex = launcher.Items.IndexOf(target);
         if (oldIndex < 0 || newIndex < 0) return;

         launcher.Items.Move(oldIndex, newIndex);
         Shared.SaveLauncher(launcher);
      }

      private void FoldersList_Drop(object sender, DragEventArgs e)
      {
         if (e.Data.GetDataPresent(DataFormats.FileDrop))
         {
            HandleFileDrop(e);
         }
         
         HandleReorderDrop(e);
      }

      private void EditItem_Click(object sender, RoutedEventArgs e)
      {
         if (LaunchersList.SelectedItem is not QuickLauncher launcher ||
             FoldersList.SelectedItem is not QuickLauncher.QuickItem item) return;

         var dialog = new EditItemDialog(item.IsDirectory, item.Name, item.Path, item.Parameters)
            { Owner = this };

         if (dialog.ShowDialog() == true)
         {
            item.Name = dialog.ItemName;
            item.Path = dialog.ItemPath;
            item.Parameters = dialog.ItemParameters;
            item.IsDirectory = dialog.ItemIsDirectory;
            item.RefreshState();
            
            Shared.SaveLauncher(launcher);
         }
      }

      private void ContextRemoveItem_Click(object sender, RoutedEventArgs e)
      {
         RemoveFolder_Click(sender, e);
      }

      private void DuplicateLauncher_Click(object sender, RoutedEventArgs e)
      {
         if (LaunchersList.SelectedItem is not QuickLauncher source) return;

         string json = JsonSerializer.Serialize(source);
         var copy = JsonSerializer.Deserialize<QuickLauncher>(json);
         if (copy == null) return;

         copy.Id = Guid.NewGuid();
         copy.Name = source.Name + " (Copy)";
         copy.IsPinned = false;

         Launchers.Add(copy);
         Shared.SaveLauncher(copy);
      }
      
      private void ExportLauncher_Click(object sender, RoutedEventArgs e)
      {
         if (LaunchersList.SelectedItem is not QuickLauncher launcher) return;

         var dlg = new Microsoft.Win32.SaveFileDialog
         {
            FileName = launcher.Name + ".json",
            Filter = "Launcher profile (*.json)|*.json"
         };
         if (dlg.ShowDialog() != true) return;

         File.WriteAllText(dlg.FileName,
            JsonSerializer.Serialize(launcher, new JsonSerializerOptions { WriteIndented = true }));
      }

      private void ImportLauncher_Click(object sender, RoutedEventArgs e)
      {
         var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "Launcher profile (*.json)|*.json" };
         if (dlg.ShowDialog() != true) return;

         try
         {
            var launcher = JsonSerializer.Deserialize<QuickLauncher>(File.ReadAllText(dlg.FileName));
            if (launcher == null) return;

            // neue Id, damit kein bestehendes Profil überschrieben wird
            launcher.Id = Guid.NewGuid();
            launcher.IsPinned = false;

            Launchers.Add(launcher);
            Shared.SaveLauncher(launcher);
         }
         catch (JsonException)
         {
            MessageBox.Show("Not a valid profile file.", "Import", MessageBoxButton.OK, MessageBoxImage.Warning);
         }
      }
      
      private void DeleteLauncher_Click(object sender, RoutedEventArgs e)
      {
         if (LaunchersList.SelectedItem is not QuickLauncher launcher) return;

         var result = MessageBox.Show(
            $"Delete launcher '{launcher.Name}' with all its links?", "Confirm Delete",
            MessageBoxButton.YesNo, MessageBoxImage.Question);

         if (result != MessageBoxResult.Yes) return;

         Shared.DeleteLauncher(launcher);
         Launchers.Remove(launcher);
      }
   }
}