# PC Health

A Windows app that checks a PC's health, explains each result in plain words and saves a report for IT support. It is for people who aren't technical, and for the support person who has to work out what is wrong from their ticket. It runs only when you open it. There is no server and no account. The app only reads information and never changes or repairs anything on the PC.

![A short animation: test mode is chosen under Settings, the checks run, the results appear with the problem first, and the support report page shows the text of the report](docs/demo.gif)

The animation and the pictures in this readme were taken in test mode, which shows a made-up PC.

## What it checks

One press of the button runs six checks. They take a few seconds.

| Check | Warning | Problem |
| --- | --- | --- |
| Free disk space | Under 20% free | Under 10% free |
| Memory in use | Over 80% | Over 90% |
| Time since last restart | Over 7 days | Over 30 days |
| Internet and DNS | The DNS lookup takes over 1 second, or DNS works but the test servers don't answer | No connection, or no DNS |
| Recent system errors | 1 or 2 critical events in the last 7 days | 3 or more |
| Disk health | Windows reports a warning for a disk | Windows reports a disk as unhealthy |

Where each number comes from:

- Free disk space: `DriveInfo`, for every fixed disk with a drive letter. The fullest disk decides the result. The advice for the Windows drive (empty the Recycle Bin, uninstall programs) is different from the advice for a data disk. A disk under 32 GB that Windows doesn't run from is listed but not counted. That keeps a recovery partition, which is small and full on purpose, from being reported as a problem.
- Memory in use: `GlobalMemoryStatusEx`, which gives the memory installed and the part that is free.
- Time since last restart: `Environment.TickCount64`.
- Internet and DNS: `Dns` looks up `www.microsoft.com`. At the same time `Ping` and a TCP connection on port 443 try `1.1.1.1` and `8.8.8.8`, and one answer is enough. The whole check stops after 3 seconds.
- Recent system errors: the Windows System event log, filtered to the level Critical and the last 7 days.
- Disk health: the WMI class `MSFT_PhysicalDisk`, the one behind the `Get-PhysicalDisk` command.

Each rule judges the same whole number the window shows. Free space is rounded down and memory in use is rounded up before the comparison, so a card never shows "20% free" next to a warning for under 20%.

The app runs as a normal user and doesn't ask for administrator rights.

## The window

![The health check page showing one problem and three warnings, each with what it means and what to do](docs/health-check.png)

- Results are sorted with problems first, then warnings, then checks that couldn't run, then everything that is OK.
- Every status has a word and an icon as well as a colour, so it can be read without telling the colours apart.
- Each card opens to show what the result means and what to do about it, plus details such as each disk or each event. Cards that need action start open.
- A check that fails shows "Couldn't check" with the reason in a sentence, such as "Windows refused access to the System event log." The other checks still finish.
- The checks run at the same time in the background. Each result appears when its check is done, a progress bar counts them, and the window keeps responding. A check that hasn't answered after 15 seconds is given up on.
- When a check ends, the result is announced to screen readers, and keyboard focus goes back to the check button, so the results are one press of Tab away.
- The window shrinks to fit a small or scaled screen. In a narrow window the buttons move below the headline.

Settings has two options: start the check when the app opens, and test mode.

## The support report

The Support report page shows the report as text before anything is saved, so you can read what you are about to pass on.

![The support report page with the Save report and Copy as text buttons above the report text](docs/support-report.png)

Save report writes one HTML file. The styles are inside the file and it has no scripts, images or links, so it opens in any browser, also from an email attachment, and it prints on paper. It has the explanation and the advice for every check. On paper each status word is dark text in a frame, because browsers leave background colours out when they print.

Copy as text puts a plain text version on the clipboard, ready to paste into a help desk ticket. It was made for [Deskline](https://github.com/charles340/helpdesk-app), a help desk app from the same author, where a ticket takes up to 5,000 characters. Results that need action keep their explanation and advice. Results that are OK get one line. Every result keeps its detail lines, such as each drive and each disk model, so the text on the page shows all the facts about the PC that the saved file holds. The page shows how long the text is. If a report ever comes out longer than 5,000 characters, the detail lines are dropped first and a note says so. Only after that is the text cut.

<img src="docs/saved-report.png" alt="The saved HTML report in a browser: a test mode notice, the date, the Windows version and one card per check" width="600">

## Privacy

Nothing leaves the PC unless you save or copy a report and pass it on yourself.

The report leaves out user names, file names, IP addresses and the name of the PC. A report gets pasted into tickets and forwarded to other people, so it carries only what support needs to find the fault. The GDPR calls this data minimisation (Article 5(1)(c)).

What a report contains: the date and time, the Windows edition and version, the six results and the version of the app.

How the code keeps to the rule:

- The event log reader takes the source, the number and the time of each event. It never asks for the message text, because event messages can contain user names and file paths.
- A check that fails shows a fixed sentence. An error nobody planned for shows only its type name and never its message, for the same reason.
- `HealthReport`, the record both report formats are built from, has no field for a user name, a PC name, a file path or an IP address.
- Disk health shows the model name of each disk. That describes the hardware and says nothing about the person who uses the PC.
- A test runs the checks on the PC it runs on, builds both report formats and searches them for the name of the PC, its network addresses and the user's folder.

The only network traffic is the internet check: a DNS lookup of `www.microsoft.com`, and a ping and a TCP connection on port 443 to `1.1.1.1` and `8.8.8.8`. The connections are closed as soon as they open, and nothing about the PC is sent. The app has no telemetry and doesn't look for updates.

The app keeps one settings file, `%APPDATA%\PcHealth\settings.json`. It holds one setting: whether the check starts when the app opens. If the file can't be read, it is copied to `settings.json.bad`, the defaults are used and the Settings page says so.

## Test mode

Test mode, under Settings, swaps the real PC for one of three made-up ones: a healthy PC, a PC with a full disk and a PC with no internet. The same rules judge the made-up readings, so between them the three show every kind of result (OK, warning, problem and couldn't check) without a PC that is in that state. Nothing on the real PC is read while test mode is on.

Made-up results are labelled so that nobody takes them for real ones: in the window title, in a banner above the results and above the report, on the check button, and at the top of the HTML and the text report. Test mode is not saved. The app always starts on the real PC.

## Getting started

You need Windows 10 or 11 (64-bit). The exe includes the .NET runtime, so nothing has to be installed.

1. Download `PcHealth.exe` from the [releases page](https://github.com/charles340/pc-health/releases) and run it. Windows SmartScreen warns about an unknown publisher because the exe isn't signed. Choose More info, then Run anyway.
2. Press Check this PC.
3. Read the cards from the top. The ones that need action are open and say what to do.
4. To pass the results on to IT support, open Support report and choose Save report or Copy as text.

## Limits

- The app has been tried on two PCs so far, one with Windows 11 and one with Windows 10.
- It shows the PC as it is at the moment of the check. It keeps no history, so it can't tell whether a value is getting worse.
- It doesn't repair anything. The advice says what to do, and a person does it.
- Disk health is only what Windows reports. The app doesn't read SMART values itself, and a disk Windows gives no health for is shown as "not reported".
- The internet check needs an answer to a ping or on port 443 from one of two public servers. On a network that blocks both it shows a warning, and the card says the connection may still work.
- The exe isn't signed.

Left for later: pending Windows updates, startup programs, history charts and a tray icon.

## How it is built

C# on .NET 10 with WPF.

| Part | What it holds |
| --- | --- |
| `src/PcHealth.Core` | The readings, the rules, the check runner, the reports, the made-up PCs and the settings. No windows or buttons. |
| `src/PcHealth` | The WPF app: the main window, three pages and their view models. |
| `tests/PcHealth.Tests` | xUnit tests for the rules, the runner, the reports, the made-up PCs, the settings and the view model. |

Reading the PC is kept apart from judging the result:

- `IPcReader` reads raw facts, such as the bytes free on a disk or the time since the last restart. `WindowsPcReader` is the real one, and the Windows calls all sit in the `Windows` folder behind it.
- The rules (`DiskSpaceRule`, `MemoryRule` and the others) are static and pure. Each turns a reading into a `CheckResult` with a status, a value, an explanation and advice. A rule never touches the PC.
- `HealthChecks.All` pairs each reading with its rule, one line per check.

Because of that split, the tests can hand a rule exact numbers. `DiskSpaceRuleTests` checks 25, 20, 19, 10 and 9 percent free without a disk that is that full. Test mode comes from the same split: `SamplePc` is one more `IPcReader` with fixed readings, and the window, the rules and the reports work with it unchanged.

`CheckRunner` gives each check its own task on a background thread and its own `try`. A check that throws, or takes longer than 15 seconds, becomes a "Couldn't check" result with a reason, and the other five carry on. Each result goes back to the window through `Progress<CheckResult>` as soon as its check finishes.

Numbers and dates in the results are formatted with the invariant culture, so the English sentences read the same whatever region the PC is set to.

GitHub Actions builds and tests every push (`build.yml`). A version tag builds the single exe and makes a release (`release.yml`).

## Building from source

You need Windows and the .NET 10 SDK.

```
dotnet build PcHealth.sln
dotnet test PcHealth.sln
dotnet run --project src/PcHealth
```

The single exe, built the way the release workflow builds it:

```
dotnet publish src/PcHealth/PcHealth.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -o publish
```

## License

MIT, see [LICENSE](LICENSE).
