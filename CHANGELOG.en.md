# Changelog

What changes in each version of Timonel, written for the people who use it. The Spanish original is
[CHANGELOG.md](CHANGELOG.md): when the two disagree, the Spanish one is right.

Versions follow [Semantic Versioning](https://semver.org/). New changes go under “Unreleased”, in both files, and
`release.ps1` adds the number and the date when it publishes them.

## [Unreleased]

### Changed
- Service names can be read in full: they have more room and, if needed, two lines.
- Progress and results in Programs and Cleanup appear below the buttons, which no longer move just as you were about to click them.
- With the window maximized, the title of Home, Performance, and Settings is in the same place as in the other sections.
- The uninstaller says that deleting your settings also deletes the service changes you could undo from Timonel.

### Fixed
- In Programs, the result from one tab no longer stays when you switch to another. If a job ends while you’re in another tab, the message
  says which tab it belongs to.
- In several lists, the column headers didn’t line up exactly with their columns.
- When Windows opened Timonel straight into the tray, it kept reading your PC every two seconds until you showed the window. Now it uses
  nothing while nobody is looking.

## [0.7.0] — 2026-12-30

### Added
- Analyzing and cleaning up temporary files can be canceled. When you cancel a cleanup, it says how much was already deleted.

### Changed
- Searching in Services and Installed responds faster, and what you had selected stays selected if the search doesn’t hide it.
- Analyzing temporary files reads each folder only once, and stops looking at one as soon as it sees it’s in use.
- In a short window, lists show four to six rows where sometimes only one used to fit: the title sits next to the tabs, the margins shrink,
  and the headers you can’t sort by are hidden.
- If what you can search for doesn’t fit, the box says “Search” instead of half a sentence. Point at it to see it whole.
- Processes are now always “closed”, not sometimes closed and sometimes ended: the button, the question, and the result say the same.
- In Services, what was called “Startup” is now “Startup type”, as in Windows, so it isn’t confused with the Startup section.
- Updates and Large files have headers that say what each value is, and pointing at “Major”, “Minor”, or “Patch” explains what it means.
- “Last checked” also shows the day.

### Fixed
- If the state of your PC can’t be read, Performance tells you, instead of leaving the last values as if they were current.
- Services shows that it’s reading the list, instead of staying blank.
- When Windows doesn’t allow a change, or something can’t be cleaned up, the message says what to try.
- Checking for updates again no longer clears what you had selected or the reason the failed ones failed, and the daily check doesn’t change
  the list while a question is open.
- Processes and Connections no longer show a stray “Ctrl+F” anywhere on the page: the search box tells you the shortcut.

## [0.6.0] — 2026-12-30

### Changed
- When you close several processes at once, Enter no longer closes them as soon as the question opens: you have to choose the button.
- “Clear” in a history asks before deleting it.
- In Startup, disabling a scheduled task that also runs at other times warns you first that it will stop running at all of them.

### Fixed
- With “Ask for permission only once”, a batch of several programs could stop halfway, saying that the administrator process had closed.
- The crash log (`crash.log`) says which version of Timonel and Windows it was, and records crashes that used to close Timonel without a trace.
- With the keyboard, the focus no longer jumps elsewhere when the button you just pressed is disabled while Timonel works.
- A screen reader now says what each setting is for, what error it has, and what each “Remove”, “Show” or “Undo” acts on. It also says what a
  process reads and writes, and the identifier of each program in Install and Updates, and it can jump between the cards in Home and
  Performance.
- Large files no longer shows a “Cancel” that did nothing while files are being moved to the Recycle Bin.

## [0.5.0] — 2026-12-29

### Changed
- The window can no longer be made as short as before, so that more rows fit in the lists. Snapping it to a side or a corner of the
  screen works the same.

### Added
- You can move along the charts in Performance with the left and right arrow keys, and a screen reader tells the current, average, and
  maximum values.

### Security
- When Timonel updates itself, it always runs the installer that was checked, even if another program redirects the folder meanwhile.
- An imported list of programs can’t hide what is going to be installed: the question starts with each program’s identifier, and names
  take a single line.
- After uninstalling a program, a folder that contains the one of another installed program is no longer offered as a leftover, nor one
  that is behind a link.

### Fixed
- A screen reader now tells the errors and notices that appear on the page, without having to look for them, and whether a group in
  Processes or Connections is collapsed or expanded, or which program a row belongs to.
- Home, Performance, and questions with a long list can be scrolled with the keyboard.
- With Windows’ text size increased, rows, columns, cards, and the menu grow with it instead of cutting off the letters.
- In a narrow window no button is out of sight anymore: the ones that don’t fit move to another line. “Move to Recycle Bin” was missing
  in Large files, and “Undo changes” in Services.
- In a narrow window, the summary in Processes is no longer written over the tabs, and Connections always shows the program’s name.
- When closing a program with a process that had already ended, it no longer says that “some are still open”.
- With Auto-Kill or Zombie Finder on, the CPU in Processes no longer jumps for a moment.
- If you answer no when Windows warns that a file doesn’t fit in the Recycle Bin, it’s no longer reported as a failure, and the summary in
  Large files is updated when files are removed.
- If Windows doesn’t allow opening the installer of a new version, Timonel says so, instead of saying that you didn’t give permission.
- A winget failure is no longer mistaken for a cancellation because “1223” appears inside a version or an address.
- If something can’t be saved, because the disk is full or another program is holding the file, Timonel tells you. A setting changed just
  before closing can no longer be lost.
- A settings or history file with empty values no longer prevents Timonel from opening, and a power cut while saving doesn’t leave it blank.
- If the settings can’t be read, the notice also says that the protected programs aren’t protected.
- If you go to another section while a program is being uninstalled, you’re offered any leftovers when you come back to Installed.
- If a service stops and doesn’t start again when restarting it, or its startup only changes halfway, Timonel says so, and that change can
  be undone.
- If something cuts off the network measurement from outside, Timonel says so instead of showing zeros.
- A batch of updates with a single permission no longer keeps waiting, nor closes Timonel, if its process fails.

## [0.4.0] — 2026-12-29

### Changed
- Timonel no longer needs .NET: it installs without downloading anything else, opens faster, and uses slightly less memory.

### Added
- In Programs, Installed has a button to check again what is installed. It also checks by itself after updating, installing, or
  uninstalling, and when the list is more than ten minutes old.

### Security
- A program without permissions can no longer slip its code into the Timonel that opens as administrator through .NET’s
  environment variables.

### Fixed
- Memory no longer grows as you switch between sections, and when you come back to one it’s where you left it.
- In Cleanup, a project’s large files (`node_modules`, `.git`, and other folders that start with a dot) can no longer be moved to the
  Recycle Bin outside your user folder either.
- When you measure network usage with the window minimized, programs that close still show up under their name.
- In Installed, “Save the list” could stay disabled when everything was up to date.
- Programs with Chinese, Japanese, or Korean names didn’t show up in searches, or couldn’t be installed or uninstalled.
- “Update all” could include programs pinned in winget when they were the only ones with a new version.
- If winget doesn’t answer within three minutes, Timonel says so and you can try again. Before, you had to close it. The download of a
  new Timonel version is also stopped after half a minute without receiving anything.
- If a Timonel update is cut short, just run the installer again. Before, it could refuse to continue.
- If another program was holding your settings or a history just as Timonel opened, they were taken as empty and lost on the
  next save. Now they are kept, and a notice tells you.
- If another program was reading your settings or a history just as Timonel saved them, the change was silently lost. Now Timonel
  keeps trying for a moment until it can save.
- In Cleanup, “Temporary files” checks that the folder really is a temporary one: if Windows points to one of yours, such as
  your profile or your documents, it isn’t touched. It also shows which folder it’s about to clean.
- In Services, “Undo changes” takes each service’s name from Windows, shows its internal name too, and only offers the ones that
  are still as Timonel left them. If undoing would leave a non-development service disabled, it asks first.
- In Cleanup, what you clear in Temporary stays clear when you switch tabs or sections, until you analyze again.
- You can change the Auto-Kill limit before turning it on. If any process is already over it when you do, it tells you which ones it
  will close and asks.

## [0.3.0] — 2026-12-28

### Added
- **Scheduled tasks, in Startup**: programs that a scheduled task opens when you sign in are listed too, and you can disable
  them. Windows’ own tasks aren’t shown.

### Fixed
- In Startup, when you disabled a program whose file no longer exists, Timonel said it was still installed.

## [0.2.0] — 2026-12-28

### Added
- **The GPU, in Performance**: how busy it is, its name, and its memory. With several cards, each one has its own figures.

### Fixed
- In Connections, if you started measuring with the keyboard, the list could stay unsorted by usage.

## [0.1.0] — 2026-12-28

The first version of Timonel.

### Added
- **Processes**, by program, one by one, or by user, with their ports. Development ones show their project and script.
- **Performance**, with CPU, memory, disk, and network charts.
- **Connections** of each program, and how much each one uses.
- **Programs**: install, update, and uninstall with winget, and take your list to another computer.
- **Cleanup** of temporary files and caches, and a search for large files.
- **Startup**: what opens with Windows, and how to turn it off without uninstalling anything.
- Windows **services**, with the development ones on their own.
- In Spanish and English, and it can stay next to the clock.
- Timonel tells you about its new versions and updates itself only when you ask.
