# Creating Quicklinks in the Startbar of Windows

## Installation

**Requirements**
- Windows 10 or 11 (x64)
- [.NET 10 Desktop Runtime (x64)](https://dotnet.microsoft.com/download/dotnet/10.0) (required, install it before starting the app)

**Install**
1. Download `AdiQuickLauncher.exe` from the [Releases](../../releases) page.
2. Run the setup. Default location: `C:\Program Files\AdiSoft\AdiQuickLauncher`.
3. Start **AdiQuickLauncher** from the Start menu (this is the Manager).

**First steps**
1. In the Manager click **+ Add Launcher** and give it a name.
2. Add folders or applications with **Add Folder** / **Add Item**. Right-click an entry to edit or remove it.
3. Optional: change the icon with **Change Icon**.
4. Click **Create Link on Desktop**.
5. Start the new desktop link. The list opens.
6. Right-click its icon in the taskbar and choose **Pin to taskbar**.
7. You can delete the desktop link now. Right-click the pinned icon to see all your links.

Each launcher gets its own link, so you can pin several (e.g. "Develop", "Office").

**Uninstall**: Windows Settings > Apps > AdiQuickLauncher.

## Why:
Since the StartMenu of Windows 10 or later I never could add some simple links to files, folder or applications.
OpenShell is nice but I have a lot of links and need more organization. Thats why I created this app just for me and published it if someone having the same problems.

## How to do:
With the AdiQuickLaunchManager you create a QuickLaunch-Profile and add Applications or Folder, change the main icon or change the link name.
After it you create a "link on the desktop". That link is a link to the AdiQuickLaunchItem, which starts a small list of your links.
If you open that list you just say "Pin to Taskbar" in the Taskbar menu (right mouse click on the applicatoin). The list will be pinned and you can access your list like like a StartMenu with the right mouse click. Left mouse will also show the list but it will start the AdiQuickLaunch-App. But it looks almost the same.

## Last changes:

### 26.12.13.13
- Launcher: right-click context menu with Run as administrator
- Manager: duplicate, export/import and delete profiles
- Environment variables in paths (e.g. %appdata%)
- Portable version (ZIP with portable.txt, profiles are stored in the Data folder)
- No pdb files or language folders in the release
 
### 26.12.12.15
- Drag & Drop of files, folders and shortcuts from Windows into the Manager and the Launcher
- Launcher: right-click context menu with Remove
- Installer checks for the .NET 10 Desktop Runtime and shows the download link if missing

### 26.5.7.16
- Pinned Launcher saved
- added optional parameter to each app/folder
- Add/Edit Item - Dialog will added

### 26.5.6.20
- link error in the launcher (wrong app pathes)

### 26.5.4.13
- let the user change the order of the itmes
- folder on top, files/apps bottom
- Pin the laucher instead close after losing focus
- switched to .NET 10
- fixed the version no problems

## A little bit technical stuff:
I used Jetbrains Rider and .NET 10. The setup I created with OpenSource Application Inno Setup Compiler ([Inno Setup Homepage](https://jrsoftware.org/isinfo.php)).
All profiles are saved under %APPDATA%\AdiSoft\AdiQuickLauncher\GUID.json with an ID, Name, IconPath, IsPinned and a list with items/links (Name, Path, IsDirectory, Order, Parameters).

## Still to do:

- Launcher: right-click context menu with Edit
- Add dialog: pick from installed apps (Start Menu shortcuts) instead of searching for the exe
- Resizeable Launcher
- Backup: move QuickItem into its own file (cleanup)

## Maybe:

- Separators / categories inside the Launcher window
- Custom icon per item
- Tray icon / autostart

Here how it looks like if I use the "Pin to taskbar" Windows function (right mouse click):

<img width="322" height="430" alt="Screenshot1" src="https://github.com/user-attachments/assets/e66a7119-0d5b-41e5-a36c-73d3bee69368" />

The Manager for all quick launcher. Red means is missing:
<img width="784" height="792" alt="manager" src="https://github.com/user-attachments/assets/fe616e94-7e75-40cc-ab1d-e02bca14e887" />


