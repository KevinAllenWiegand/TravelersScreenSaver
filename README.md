This is a simple screensaver inspired by the Travelers TV Series.

The font was found here:  https://www.therpf.com/forums/threads/travelers-font.299039/.

To create a self-contained Windows x86 release that does not require the .NET Desktop Runtime to be installed, publish with the `Windows-x86` profile in Visual Studio, or run `dotnet publish TravelersScreenSaver\TravelersScreenSaver.csproj -c Release -p:PublishProfile=Windows-x86`. Distribute the contents of `TravelersScreenSaver\bin\Release\net10.0-windows\win-x86\publish` together as `Travelers.zip`.

To install this screensaver:

1) Go to the Releases section and download the Travelers.zip file.
2) Copy the contents of the zip file somehwere on your computer (e.g. "C:\Program Files (x86)")
3) Right click the "Travelers.scr" file, and choose "Install".

To show the screensaver on every connected display, open its settings and enable "Use Multiple Monitors". It runs one borderless window per display in a single process, so input on any display closes them all.

If you do not see an "Install" option for whatever reason, do the following:

1) Open the Registry Editor (RegEdit.exe).
2) Navigate to "HKEY_CURRENT_USER\Control Panel\Desktop".
3) Find the "SCRNSAVE.EXE" value, and update it to the scr path (e.g. "C:\Program Files (x86)\Travelers\Travelers.scr").
