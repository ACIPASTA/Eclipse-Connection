<p align="center">
  <img src="assets/logo.png" width="104" alt="Eclipse Connection icon">
</p>

<h1 align="center">Eclipse Connection</h1>

<p align="center">
  A lightweight Windows app that keeps Discord and the programs you choose working past DPI blocking, touching nothing but those programs.
</p>

<p align="center">
  <b>English</b> · <a href="README.tr.md">Türkçe</a> · <a href="README.es.md">Español</a>
</p>

<p align="center">
  <a href="LICENSE">MIT License</a> ·
  Windows 10 / 11 (x64, x86) ·
  .NET Framework 4.8 · WinDivert 2.2.2
</p>

---

## Why Eclipse Connection?

- **No extra ping.** There is no VPN and no remote server. Your traffic leaves through your own connection, on its usual route. The app only reshapes the first TLS packet of a connection so the DPI box can't read it.
- **Touches only your targets.** The kernel filter sees only TLS handshakes, DNS queries and QUIC initial packets, and handles them only if they belong to a program on your list. Games, browsers and downloads are left alone.
- **Light on resources.** Worker threads sleep until a packet arrives. Closing the panel frees its memory and leaves only the tray icon.
- **Tuned to your provider.** Türk Telekom, Superonline, Vodafone, TurkNet, Kablonet and others have their own recommended order. A one-click test finds the method that really works on your line and selects it.
- **Heals itself.** If connections start failing, the app finds a working method on its own and remembers the best one for every network you use.
- **Gentle with everything else.** If you add a browser, only the sites that need the full method get it. Other sites get a light touch measured on your own line, so their styles, images and videos keep loading.
- **Shows what your connection is doing.** Latency, jitter, packet loss, DNS and outages are measured, explained in plain sentences and kept as a history on your PC. You can also see which programs are using the network.
- **Shares with your home.** Phones, tablets and other devices on your home network can reach Discord through your PC, even when the PC itself is a desktop on an Ethernet cable.
- **One-file setup.** Download the Setup program and run it. The WinDivert driver is inside. Running a newer Setup removes the old version, keeps your settings and installs the new one.
- **Fully open source.** MIT licensed, no third-party libraries.

## Features

| Feature | Description |
|---|---|
| Simple panel | One power button, provider choice, active method card and automatic test on a single screen |
| 14 built-in methods + custom | Fake packet type, TTL, repeat count, split points, order, mirrored hello, wrapping, name masking and sequence overlap can be set by hand |
| Automatic test | Measures every method with real TLS connections to Discord, marks the winner **BEST** and selects it |
| Deep scan | If the built-in methods are not enough, tries 78 combinations on your line, compares the ones that work and saves the best as your custom method |
| Fake reset guard | Recognizes disconnect (RST) packets forged by the network and holds them back while the real server answers |
| Speed test | Download, upload, ping and jitter. Keeps the last 10 results and compares protection on and off in one click |
| Live Discord latency | Ping, jitter and loss to Discord with a small graph on the Connection tab |
| Network monitoring | Measures latency, jitter, packet loss, DNS and interruptions, gives a score with its reasons and says in plain words whether the trouble is at home, at the provider, in DNS or at one server |
| Connection history | Daily, weekly, monthly or custom periods with charts, comparison with the previous period, a day table and an event timeline |
| Program traffic | Lists the programs using the network with their connections and, where Windows allows it, the amounts it measured. Shows only, never blocks or closes anything |
| Self-healing protection | Watches whether target connections succeed. If they keep failing, it re-tests in the background and switches to a working method |
| Gentle method for other sites | Sites outside your list that a listed browser opens get the lightest treatment that works on your line. If a site has trouble, only that site is handled differently |
| Per-network profiles | Remembers the best method for each Wi-Fi or network and switches automatically when you move between them |
| Home network sharing | Phones, tablets and consoles on the same network reach your target apps through this PC by using it as their DNS server |
| Connection report | Diagnoses DNS, the type of block (DNS, SNI or IP), server distance and every method, then explains the result in plain words |
| Languages | English, Turkish and Spanish. Picked from the Windows language automatically, changeable in Settings |
| Update check | Manual by default. Optional daily check that tells you when a new version is out |
| Program list | Discord (Stable, PTB, Canary, with its updater and voice engine) comes built in. Roblox is one click away. Add any `.exe` together with its domains |
| Secure DNS (DoH) | Target domains are resolved over Cloudflare, Google, AdGuard or OpenDNS, so the provider's wrong DNS answers stop mattering. If one provider doesn't answer, another takes over within about half a second |
| Nearby media servers | When all DNS queries are encrypted or shared with your home, names outside your list are asked from the provider that finds the closest image and video servers |
| QUIC blocking | QUIC is refused at once for target domains and for Discord, so they fall back to stable TCP without waiting. Other sites opened by a listed browser keep using QUIC |
| Voice connection guard | Sends decoy UDP packets before Discord voice's IP discovery packet |
| Start with Windows | Uses Task Scheduler, starts in the tray at sign-in without a UAC prompt |
| Windows service | Installs as a service in one click. Protection starts before sign-in and keeps running when the panel is closed |
| Logs | Recent events can be viewed in the panel and copied in one click |

## How it works

The Discord block in Turkey is applied in two places:

1. **DNS:** The provider's DNS server returns wrong answers for Discord addresses.
2. **SNI inspection (DPI):** The unencrypted server name (SNI) in the first packet of an HTTPS connection is read and the connection is reset.

Eclipse Connection uses the [WinDivert](https://reqrypt.org/windivert.html) driver to capture only these packets:

- **TLS ClientHello:** Before the target program's first packet, a decoy handshake (SNI `www.google.com`) is sent. The decoy reaches the DPI box but not the server: thanks to a low TTL, a bad checksum, an invalid sequence number, an MD5 signature or a missing ACK flag it is dropped on the way or ignored by the server. In some methods the decoy is a copy of the real request with a different name, so the DPI box cannot tell it apart by size or content. The real packet is also split into pieces and sent in reverse order when needed. The DPI box sees the decoy name while the server reassembles the real request.
- **DNS:** Queries for target domains are resolved over DNS-over-HTTPS and the answer is handed straight back to the program. Results are cached until they expire. If the provider you chose doesn't answer quickly, the others are asked as well. If no DoH server can be reached, the query goes to resolvers on alternate ports that providers don't interfere with: Quad9 `9.9.9.9:9953`, then Yandex `77.88.8.8:1253` (the approach used by GoodbyeDPI-Turkey). If those fail too, an answer that expired less than an hour ago is used. Names of devices in your home (such as `.local` and `.lan`) always stay with your router, even when all DNS queries are encrypted.
- **HTTP:** The `Host` line in unencrypted (port 80) requests of target programs is hidden with the same methods.
- **QUIC:** The server name inside the first QUIC packet is read. For target domains and for Discord the attempt is refused with an ICMP message, so the program switches to TCP at once. QUIC to other sites passes unchanged, unless that site turned out to need the full method.
- **Fake RST:** Disconnect packets arriving from ports 443 and 80 are checked (see below).

Everything after the connection is set up (messages, video, voice, files) flows untouched. That's why ping and speed don't change.

For the **Eclipse Adaptive** and **Auto TTL** methods, the decoy's TTL is calculated from the TTL of the server's SYN-ACK, i.e. from the distance to the server. The decoy passes the DPI box but dies before reaching the server.

### Self-healing

While protection is on, the engine passively watches the replies to the handshakes it reshaped: a TLS ServerHello means the method works; a reset or six seconds of silence means it failed. After three failures in a row on target domains, the app first checks quietly whether the current method still reaches Discord. If it does, nothing is interrupted. If it does not, all methods are tested in the background while protection stays on, and the app switches to the best working one and shows a notification. It retries at most every 10 minutes (30 minutes after a failed attempt). Turn it off in **Settings → Protection** if you prefer to only be notified. Problems with sites outside your list never trigger a test.

### Gentle method for other sites

The full method is made for blocked sites. Some ordinary servers don't accept its decoys or very small first pieces, and then a page opens without its styles, images or videos. That is why sites outside your list that a listed browser opens are treated differently:

1. The app measures how far away the filter is on your line, using Discord's servers. This takes a few seconds after protection starts and is repeated about every six hours.
2. Other sites get a single decoy that only just reaches the filter and dies long before the server. The real request is sent whole and unchanged.
3. If a site still doesn't answer, only that site moves on to the full method, or to no treatment at all, and this is remembered for six hours.

With **Settings → Network → Gentle method for other sites** off, every site gets the selected method, as in earlier versions.

> The gentle method arrived in 1.3.0. It was developed with measurements from a home line in Turkey, checked with automatic tests and a simulated network of 380 sites, and then used on that same line, where Discord connected and pages in a listed browser loaded completely. Other providers have not been tried yet. If a site gives you trouble, please open an issue with a connection report.

### Nearby media servers

Large sites keep their images and videos on many servers around the world, and the DNS provider you ask decides which one you get. When **Encrypt all DNS queries** or **Home network sharing** is on, the app compares the four DoH providers about every six hours by measuring how quickly ten well-known media servers answer. If another provider finds clearly closer servers, names outside your list are asked from it. Target domains always use the provider you chose. Turn it off in **Settings → Network**.

### Deep scan

**Methods → Deep scan** is for lines where the built-in methods don't work, or when you want something better. It combines different TTL values, decoy types, split points and orders, and tries 78 settings against Discord's servers. The eight best working ones are measured for three more rounds; settings with a safety margin are preferred over ones that only just work. The winner is saved as your **Custom** method and selected. Protection is paused during the scan and you can press **Stop** at any time. If you stop it, your current method stays as it was.

### Fake reset guard

Some DPI boxes cut a connection with a forged RST packet that pretends to come from the server. That packet travels a different path, so its TTL is different too. The app compares the TTL of the server's SYN-ACK with the TTL of the RST and holds the packet back if they differ by more than three. If the real server answers, the forged packet is thrown away. If nothing arrives within 1.5 seconds, it is handed back, so the program can try again at once instead of waiting. This applies only to target connections the app has just handled; every other RST is passed on immediately and unchanged. Some DPI boxes copy the server's TTL into the forged packet (the one on the development line does), and there the guard has no effect; the bypass methods do the work. It can be turned off in **Settings → Protection**.

### Speed test

The **Speed** tab measures your internet speed inside the app: ping and jitter first, then about eight seconds each of download and upload. The measurement server is Cloudflare (`speed.cloudflare.com`) and it is contacted only when you press **Start**. A test uses 10–350 MB depending on your line, so be careful on metered connections. If Cloudflare temporarily limits tests from your connection, the app stops at once and tells you when to try again.

**Compare on/off** measures the speed with protection on, then with protection briefly paused, and shows the difference. Differences of a few percent are normal line variation. The last 10 results are kept on your PC with their date and protection state, and **Clear** removes them.

### Live Discord latency

While the panel is open on the **Connection** tab, `gateway.discord.gg` is pinged every two seconds and the median latency, jitter and loss are shown. This graph is not updated while the panel is closed. Voice servers depend on the region, so the ping on Discord's voice screen can be different.

### Network monitoring

**Network → Status** shows how your connection is doing. While the app is running, it sends a small ping to your modem, Cloudflare DNS (`1.1.1.1`), Google DNS (`8.8.8.8`), one external server (`gateway.discord.gg` unless you change it) and, if you enter one, an address of your own. Once a minute it also times one DNS query to the DNS server Windows uses. The interval can be 5, 10, 30 or 60 seconds; the default is 10.

The score covers the last ten minutes. It starts at 100 and loses points only for measured values:

| Measured value | Points lost |
|---|---|
| Average latency | none up to 40 ms, 25 at 250 ms or more |
| Jitter | none up to 5 ms, 20 at 60 ms or more |
| Packet loss | 35 at 10 % or more |
| Consistency (share of measurements far from the usual value) | none up to 5 %, 10 at 30 % or more |
| Interruptions | 5 for each, plus the share of time without a connection |

Latency and jitter come from the faster of the two public DNS servers, and a server that doesn't answer at all is left out while the other one works, so one blocked server doesn't lower the score. An interruption is counted only after three failed rounds in a row, and sleep or a clock change is recorded as a pause, not as an outage.

After an hour of measurements, values are compared with what is normal for that network. The app then tells you about unusually high latency, packet loss, an unstable line, slow or failing DNS, a single server that is slow while the rest is fine, and a time of day at which the connection repeatedly gets worse. Whether your modem answers well decides if the cause is probably inside your home or beyond it.

Turn it off with **Settings → Network monitoring → Measure the connection**. Servers, interval and how long the history is kept are under **Servers and history**.

### Connection history

**Network → History** keeps one record per minute: average, lowest and highest latency, jitter, packet loss, DNS time, interruptions and score. Look at one day, 7 days, 30 days or dates of your choice; the arrows move to the previous and next period. Charts, a comparison with the previous period, a table of days and a timeline of events (connection lost and restored, high latency, packet loss, DNS failure, instability) show what happened and when.

The records are small text files on your PC, about 100 KB per day, kept for 90 days by default (7, 30, 90 or 180). Older days are deleted automatically, damaged lines are skipped, and **Clear history** removes everything. Your own address and your network's name are not written to them. Records are made only while the app is in the tray or its panel is open; the Windows service alone does not measure.

### Program traffic

**Network → Traffic** lists the programs that are using the network: name, process ID, file location, remote address and port, protocol and connection state. You can search by name, address, port or process ID, filter for active or background programs and open a program to see every connection. Programs without an open window and programs running from a temporary folder are marked, because that is where unexpected activity usually shows up. A mark is a hint, not a verdict.

- **Measured, not guessed.** Per-program amounts come from Windows' own network events (ETW) and count TCP and UDP data without packet headers. The totals at the top come from your network adapter and include headers, so they are a little higher.
- If Windows doesn't allow that measurement, for example because another tool uses up its trace sessions or on 32-bit Windows, connections and totals are still shown and the app says that program amounts are unavailable.
- Amounts start at zero when you open the tab, and measuring stops when you leave it.
- This page only shows. It never closes a program, blocks a connection or changes a firewall rule.

### Per-network profiles

Each network is recognized by the Windows network list (or by the router's hardware address) and stored with its own method and test results. When you choose a method or run the test, it is saved for the current network. When you come back to a network, its saved method is applied automatically. **Forget** in Settings clears the list. Up to 24 networks are kept.

### Home network sharing

When **Settings → Network → Home network sharing** is on and protection is running, this PC becomes a small DNS server and SNI proxy for your local network:

1. A phone uses the PC as its DNS server.
2. For target domains (such as `discord.com`) the PC answers with its own address; every other name is resolved over secure DNS and answered normally.
3. The phone connects to the PC on port 443. The PC reads only the server name, connects to the real server, applies the DPI bypass to that connection and then relays the encrypted data without looking at it.

The PC does not need Wi-Fi and does not create a Wi-Fi network of its own. Your modem or router already joins its cable ports and its Wi-Fi into one home network, so a desktop plugged into the modem with an Ethernet cable can serve a phone that is on the modem's Wi-Fi. Any mix works: PC on cable or Wi-Fi, devices on Wi-Fi or cable.

How to connect a device:

1. Connect it to the same modem or router as the PC, by Wi-Fi or by cable (not the guest network).
2. Set its DNS to the PC's address shown in the app (Android: **Wi-Fi → IP settings → Static → DNS 1**; iPhone: **Wi-Fi → (i) → Configure DNS → Manual**; another PC or a console: its IPv4 / DNS settings). To cover every device at once, enter the PC's address as the DNS server in your router's DHCP settings.
3. Turn off Private DNS (Android) and any VPN on the device.
4. Fully close and reopen the app. Connecting can take a minute or two while the device forgets the old addresses it cached; if it still doesn't connect, turn the device's Wi-Fi off and on.

Notes: the PC must stay on with protection enabled. Only connections to the apps in your list go through the PC; everything else connects directly. Voice chat may not work on other devices. Windows must treat the network as **Private** (the firewall rule is limited to private networks and the local subnet); the app warns you if it is **Public**. To change it: **Settings → Network & internet → Ethernet → Network profile type → Private network** (on Wi-Fi: **Wi-Fi → your network → Network profile type**). Giving the PC a fixed address (DHCP reservation in the router) keeps the setup working after restarts.

### Connection report

**Settings → Maintenance → Connection report** pauses protection for about a minute and checks:

- each DoH provider, the alternate ports, plain DNS and your system DNS (and whether the system DNS returns a block page);
- a direct TLS connection to Discord compared with a control name on the same server, which tells an SNI block from a silent drop or an IP block;
- server distance (TTL), the automatic fake TTL and the gentle method for other sites;
- which DNS provider finds the nearest media servers;
- every method, one by one.

It ends with a plain-language summary. The report contains no personal data (no local IP, computer name or user name), so it is safe to paste when asking for help.

## Methods

| Method | What it does | Rough GoodbyeDPI / zapret equivalent |
|---|---|---|
| **Eclipse Adaptive** | Decoy with a distance-based TTL (TTL 5 if unknown), split at byte 2 and the SNI middle, reverse order | `-5 --set-ttl 5` plus an SNI split |
| **Classic TTL 5** | TTL 5 decoy, split at byte 2, reverse order | `--set-ttl 5 -e 2 --reverse-frag` |
| **Auto TTL** | Decoy only at a safe distance, reverse split at byte 2 | `-5` |
| **Deep Scramble** | Decoy with a bad checksum and a past sequence number, reverse split | `-9` |
| **Short TTL 3** | TTL 3 decoy only, no split | `--set-ttl 3` |
| **Light Split** | No decoy, a single split at the SNI middle | `-e` split |
| **Reverse Order** | No decoy, multiple splits in reverse order | `--reverse-frag` |
| **Mirror Hello** | The decoy is a copy of the real request with a random name; distance-based TTL, multiple splits in reverse order | zapret `fake` + `--dpi-desync-fake-tls-mod` |
| **Wrapped Split** | Every piece of the real request travels between two decoy pieces | zapret `fakedsplit` |
| **Name Mask** | Only the site name is hidden: it is sent in two halves between decoys that carry a false name, and the rest of the request stays whole | zapret `hostfakesplit` |
| **Reverse Wrap** | Pieces of the real request travel between decoys copied from it, and the second half goes first | zapret `fakeddisorder` |
| **Signed Decoy** | Decoy with a TCP MD5 signature; the server doesn't expect one and ignores it, independent of distance | zapret `--dpi-desync-fooling=md5sig` |
| **Silent Decoy** | Decoy without the ACK flag; ignored by the server, independent of distance | zapret `--dpi-desync-fooling=datanoack` |
| **Sequence Overlap** | No separate decoy; the first piece is preceded by decoy data that the server trims off | zapret `--dpi-desync-split-seqovl` |
| **Custom** | Everything by hand: decoy type, TTL (1–20), repeat (1–5), split points (such as `2,sni`), reverse order, mirrored hello, wrapping, name masking, sequence overlap | — |

Custom split points accept a byte offset (`1`–`1400`), `host` (start of the server name), `sni` (its middle) and `end` (its end).

## Recommendations by provider

When you pick your provider, methods are tried in the order below and the first one is marked **RECOMMENDED**.

| Provider | Recommended order |
|---|---|
| Not sure / Other | Eclipse Adaptive → Classic TTL 5 → Mirror Hello → Auto TTL |
| Türk Telekom | Classic TTL 5 → Eclipse Adaptive → Mirror Hello → Auto TTL |
| Turkcell Superonline | Auto TTL → Mirror Hello → Deep Scramble → Signed Decoy |
| Vodafone Net | Classic TTL 5 → Eclipse Adaptive → Mirror Hello → Signed Decoy |
| TurkNet | Eclipse Adaptive → Light Split → Mirror Hello → Reverse Order |
| Kablonet / Türksat | Eclipse Adaptive → Classic TTL 5 → Mirror Hello → Auto TTL |
| Millenicom, D-Smart and other resellers | Classic TTL 5 → Eclipse Adaptive → Mirror Hello → Auto TTL |
| Mobile line or modem | Eclipse Adaptive → Mirror Hello → Deep Scramble → Signed Decoy |

> During development, a measurement on a home line in Turkey showed the DPI box resetting the connection within 10–15 ms of seeing `discord.com` in the SNI. Decoys with a TTL between 3 and 8 and MD5-signed decoys got past it: Eclipse Adaptive, Classic TTL 5, Auto TTL, Short TTL 3, Mirror Hello, Wrapped Split and Signed Decoy each connected in 36 of 36 attempts. Splitting, reverse order or sequence overlap alone, bad-checksum decoys and decoys without ACK did not get past it on that line; they are included because other providers use different equipment. These orders are starting points drawn from that measurement and from community experience. Providers change their DPI settings often, and results can differ by region even on the same provider. For a definite answer, press **Find the best method automatically**. The test picks the highest-ranked method that works on your line and shows the results in milliseconds on the **Methods** tab.
>
> **Name Mask** and **Reverse Wrap** arrived in 1.4.0. They got through six kinds of filters on a simulated network but have not been measured on a real line yet, which is why they come after the proven methods in every order.

## Installation

**Requirements:** Windows 10 or 11 (64 or 32 bit) and an administrator account. ARM64 devices are not supported because WinDivert has no ARM64 driver.

### With Setup (recommended)

1. Download `EclipseConnection-Setup-1.5.0.exe` from the [Releases](../../releases) page and run it.
2. Approve the administrator prompt and press **Install**.
3. Press **Open**, then the power button. On first use, **Find the best method automatically** is recommended.

Setup is not signed with a paid certificate, so Windows may show "Windows protected your PC". Compare the file's SHA-256 with the one on the release page, then choose **More info → Run anyway**.

### Updating

Download the Setup of the new version and run it. It recognizes the installed version by itself, stops it, removes its files and installs the new ones. Your settings, programs, network profiles, service mode and startup option are kept, and the service and the panel are started again. This also works from versions that were installed with `Kur.bat` (1.3.1 and older).

If something goes wrong on the way, for example because a file is locked, the old version is put back and started again.

Running the Setup of the version you already have repairs its files. An older Setup asks before it replaces a newer version.

### What does Setup do?

1. Asks for administrator permission and checks the processor architecture (x64 and x86 are supported).
2. If .NET Framework 4.7.2 or newer is missing, downloads .NET Framework 4.8 from Microsoft, verifies the Microsoft signature and installs it silently. This is the only time Setup uses the internet.
3. Unpacks the app and WinDivert 2.2.2 and compares the SHA-256 of every file with the value fixed when Setup was built. On a mismatch, it stops before touching anything.
4. Installs the app to `C:\Program Files\Eclipse Connection`, creates the shortcuts and adds it to **Installed apps** together with its uninstaller.

Setup and the uninstaller speak the language chosen in the app, or the Windows language on a first installation (English, Turkish or Spanish). What was done is written to `setup.log` in the settings folder.

For unattended installation, run Setup with `/quiet`. The exit code is `0` for success, `2` if Windows has to be restarted to finish the .NET Framework update and `1` for a failure.

### From source

Download the repository with **Code → Download ZIP** or `git clone`, run `build.bat` and then `build\EclipseConnection-Setup.exe`. The compiler ships with the .NET Framework, so Visual Studio or other tools are not needed.

## Usage

| Tab | Contents |
|---|---|
| **Connection** | Power button, provider choice, active method and automatic test |
| **Methods** | All methods, test results, **BEST** and **RECOMMENDED** badges, deep scan, custom method editor |
| **Programs** | Tunneled programs. Each can be switched on or off in one click; new ones can be added |
| **Speed** | Internet speed test, comparison with protection on and off, recent results |
| **Network** | Connection status with score, history with charts and events, programs using the network |
| **Settings** | Language, startup, service, self-healing, fake reset guard, network profiles, DNS, nearby media servers, QUIC, voice guard, gentle method, home network sharing, network monitoring, updates, connection report, logs |

Closing the panel doesn't close the app; it keeps running in the tray. To quit, right-click the tray icon and choose **Exit**. While the panel is open, `Ctrl+1`…`Ctrl+6` switch tabs.

### Adding another program

**Programs → Add program…**:

- **Display name:** The name shown in the list.
- **Program file:** File names such as `Spotify.exe` or path endings such as `Discord\Update.exe`, comma-separated. **Browse…** picks one for you.
- **Domains (optional):** Domains to resolve over secure DNS. Subdomains are covered automatically. They are also the names answered by home network sharing.

With **Apply in browsers too** turned on, protection applies to the listed domains no matter which program connects to them (for example discord.com in a browser).

### Updates

Update checks are **off by default**: the app never contacts GitHub on its own unless you allow it.

- **Settings → Updates → Check** asks for confirmation, then contacts `api.github.com` once and tells you whether a newer release exists.
- **Check for updates automatically** does the same at most once a day. When a new version is out, the panel and a tray notification say *"A new version of the app is available. Please update for the best experience."* Clicking it opens the release page in your browser.

The request contains only the app version in its User-Agent. Updates are never downloaded or installed automatically: to update, download the new Setup and run it.

### Language

The language is taken from Windows: Turkish and Spanish are used when Windows is set to them, every other language falls back to English. **Settings → General → Language** lets you pick one by hand.

### Service mode

With **Settings → Run as a Windows service** on, protection moves to a Windows service named `EclipseConnection`. The service starts with the computer, restarts itself if it crashes and keeps running while the panel is closed. The panel then controls the service: the power button starts or stops it and setting changes are applied to it immediately. Self-healing, network profiles and home network sharing all run inside the service as well.

### Command line

| Parameter | Description |
|---|---|
| `--autostart` | Used at sign-in. Doesn't show the panel when **Start silently in the tray** is on |
| `--uninstall` | Opens the uninstaller. With `--quiet`, uninstalls silently |
| `--service` | Used by the Windows service. Don't run it by hand |

## Uninstalling

Remove **Eclipse Connection** from **Settings → Apps → Installed apps**, or run `Uninstaller.exe` in `C:\Program Files\Eclipse Connection`.

The uninstaller removes the service, the startup task, the firewall rule, the shortcuts, the program files and the WinDivert driver entry. Your settings are deleted too, unless you turn on **Keep my settings**, which keeps the connection history as well. Files you put into the program folder yourself are left alone.

`Uninstaller.exe --quiet` removes everything, including the settings, without asking.

## Building from source

```powershell
.\build.bat
.\build.bat -Package
```

- Output goes to `build\`: the app, `Uninstaller.exe` and `EclipseConnection-Setup.exe`, which contains the other two. WinDivert 2.2.2 is downloaded from its official GitHub release, compared with SHA-256 values fixed in `scripts/windivert.ps1` and placed in `build\x64` and `build\x86`.
- The version number is written only in `src/Version.cs`.
- To run straight from `build\`, copy `WinDivert.dll` and `WinDivert64.sys` (on 32-bit Windows, `WinDivert32.sys` from the `x86` folder) next to the exe. For security, **Windows service** and **Start with Windows** can only be enabled for an app installed under `Program Files`, because they launch the app with administrator rights.
- `-Package` creates `dist\EclipseConnection-Setup-1.5.0.exe` and prints its SHA-256.
- The build uses the .NET Framework compiler that ships with Windows (`csc.exe`, C# 5).
- `.github/workflows/build.yml` builds every push. Pushing a tag that starts with `v` (such as `v1.5.0`) uploads the Setup to GitHub Releases automatically.

### Project structure

```
assets/            Icon and logo
scripts/           Build scripts
setup/             Setup and uninstaller: windows, file replacement with rollback, texts
src/Engine.cs      Packet engine: splitting, decoys, DNS, QUIC, fake RST guard
src/Flows.cs       Open handshakes, retries and health watch
src/Sites.cs       Remembers which treatment each site needs
src/Driver.cs      Repairs a stuck WinDivert driver entry, reads the Windows driver policy
src/Host.cs        Runs the engine with self-healing, network profiles and sharing
src/Strategy.cs    Methods and provider recommendations
src/Prober.cs      Automatic test and deep scan
src/SpeedTest.cs   Internet speed test
src/Latency.cs     Latency probes and live Discord latency
src/Monitor.cs     Network monitoring: servers, rounds, settings
src/Tracker.cs     Detects outages, high latency, loss and DNS trouble
src/Quality.cs     Statistics and the connection score
src/Insight.cs     Turns measurements and events into sentences
src/History.cs     Connection history files, summaries and repeating patterns
src/Traffic.cs     Programs using the network and their connections
src/TrafficTrace.cs Measured traffic per program from Windows network events
src/Report.cs      Connection report
src/Network.cs     Network identification and per-network profiles
src/Lan.cs         Home network sharing: DNS server and SNI proxy
src/Updater.cs     Update check
src/Lang.cs        English, Turkish and Spanish texts
src/Doh.cs         DNS-over-HTTPS client
src/Dns.cs         DNS messages and cache
src/Near.cs        Finds the DNS provider with the nearest media servers
src/Quic.cs        Reads the server name in QUIC initial packets
src/Owners.cs      Finds which program owns a connection
src/Tls.cs         TLS ClientHello and HTTP parsing, decoy requests
src/Packet.cs      IPv4/IPv6, TCP and UDP headers
src/Divert.cs      WinDivert definitions
src/Native.cs      Windows API definitions
src/Paths.cs       Program and settings folders and their protection
src/Version.cs     Version number shared by the app, Setup and the uninstaller
src/ServiceHost.cs Windows service
src/SystemTools.cs Startup task, service setup, firewall rule
src/Ui/            Panel, tray icon and dialogs
build.bat          Build
```

## FAQ

**My antivirus or SmartScreen shows a warning.**
SmartScreen warns about every program without a paid signing certificate; see [Installation](#installation). WinDivert is a driver that can capture and modify network packets, so some antivirus products flag it as "RiskTool" or "HackTool", and Microsoft Defender has flagged the official WinDivert archive as `Malgent` ([WinDivert issue 411](https://github.com/basil00/WinDivert/issues/411)). The installed WinDivert files are identical to the official release and verified with SHA-256. You can also build the app from source yourself.

**Does it work alongside GoodbyeDPI, zapret or similar tools?**
Don't run them at the same time. Both tools try to modify the same packets and connections break. Eclipse Connection refuses to turn on while `goodbyedpi.exe`, `winws.exe` or `winws2.exe` (zapret) is running and shows a warning. In service mode, protection turns on by itself within a minute after the other tool is closed. If you installed GoodbyeDPI as a service, remove that service with its own uninstall script first. A WinDivert 2.x driver left behind by another tool is fine. If an old 1.x driver is still loaded, the app stops it and retries; if that fails the panel shows error `654` and a restart fixes it.

**Does it affect ping or download speed?**
No. Traffic is not routed through any other server. Only the first packet of a connection is handled. To see it for yourself, use **Speed → Compare on/off**.

**Discord opens but voice chat won't connect.**
First update to 1.4.0 or newer: newer Discord versions run voice and video in a separate program (`discord_media.exe`) that earlier versions of this app did not cover. If it still doesn't connect, turn on **Settings → Voice connection guard**.

**A game with a kernel anti-cheat won't start or crashes.**
There is a [single user report](https://github.com/cagritaskn/GoodbyeDPI-Turkey/issues/178) of Riot Vanguard conflicting with WinDivert in another tool. It has not been reproduced here. If you see something similar, turn protection off before you start the game.

**My phone can't connect through home network sharing.**
Check that the app shows the PC's address in green, that Windows treats the network as **Private**, that the phone's DNS is exactly that address and that Private DNS / VPN are off on the phone. Some routers isolate Wi-Fi clients from each other ("AP isolation" or "guest network") or put Wi-Fi and cable devices in separate networks; sharing can't work there.

**My PC has no Wi-Fi (a desktop on a cable). Can it share?**
Yes. The PC never broadcasts Wi-Fi itself; the modem does. Plug the PC into the modem or router with an Ethernet cable, connect the phone to the modem's Wi-Fi and follow the steps above. The only setup that can't work is a PC that dials the internet itself (a PPPoE connection on the PC with the modem in bridge mode): then there is no home network between the PC and other devices, and the app shows "No home network found".

**No method works.**
Try **Methods → Deep scan** first. If that fails, change the **Secure DNS** provider and run the test again, then create a **connection report**: its summary shows whether the block is at the DNS, SNI or IP level. An IP-level block can't be solved by local packet shaping; it needs a VPN.

**A site opens without its styles, images or videos, or feels slow.**
By default only programs on the list are affected. If you added a browser or turned on **Apply in browsers too**, update to 1.3.0 or newer: earlier versions used the full method on every site such a browser opened and blocked QUIC for all of them, and some servers don't accept that. Then check that **Settings → Network → Gentle method for other sites** is on. If you use **Encrypt all DNS queries**, keep **Nearby media servers** on too. If one site still has trouble, reload it once or twice: the app changes its treatment for that site by itself.

**I get a driver could not be loaded error.**
The error code in the panel tells you why: `577` the driver signature couldn't be verified, `1058` the driver's Windows entry is stuck as disabled, `1275` the driver was blocked by security software or by the new Windows driver policy, `1753` the Windows Base Filtering Engine (BFE) service isn't running. WinDivert is signed and works with Secure Boot enabled.

For `1058`, version 1.3.1 and newer remove the disabled entry and retry by themselves. If the error stays, close GoodbyeDPI, zapret and similar tools and choose **Restart** (not **Shut down**: with Fast Startup, Windows may keep the old state). If it still comes back, run `sc.exe delete WinDivert` in a terminal opened as administrator and restart once more. This removes only the entry; the app creates it again.

For `1275`, first check whether your antivirus blocked or quarantined `WinDivert64.sys`. If it didn't, the cause may be the [Windows driver policy](https://support.microsoft.com/windows/the-windows-driver-policy-ecd2a78c-750c-415d-93f2-e37302ce0443) that Microsoft is rolling out to Windows 11: it only accepts drivers signed through Microsoft's own program, and WinDivert 2.2.2 is signed the older way. Where the policy is enforced, no tool built on WinDivert can start ([WinDivert issue 414](https://github.com/basil00/WinDivert/issues/414)). Windows has no exception for a single driver, and there is no WinDivert release with the new signature yet, so the app can't fix this by itself. The connection report shows whether the policy is off, only watching or enforced on your PC.

**Where are the settings and logs?**
In `%ProgramData%\Eclipse Connection`: `config.ini`, `panel.log`, `service.log`, `setup.log` and the `history` folder with the connection history. Only administrators can write to this folder.

## Security and privacy

- No telemetry, ads or remote servers. The only connections the app makes by itself are DNS queries to the DoH provider you chose (or, if unreachable, to the alternate ports of Quad9 and Yandex), test connections to Discord while measuring the gentle method (after start and about every six hours) and during the automatic test, deep scan, self-healing and the connection report, — only with **Nearby media servers** and either **Encrypt all DNS queries** or **Home network sharing** on, and during the connection report — a comparison of the four DoH providers with ten well-known media servers about every six hours, the ping to `gateway.discord.gg` while the **Connection** tab is open, — while **Measure the connection** is on — the small pings to your modem, `1.1.1.1`, `8.8.8.8`, `gateway.discord.gg` or the server you chose and your own address, together with a DNS query for `www.msftconnecttest.com` once a minute, — only when you start it — the speed test with `speed.cloudflare.com`, and — only if you allow it — a single request to `api.github.com` to check for updates. During a speed test Cloudflare sees your IP address like any website you visit; results are stored only on your PC.
- With **Nearby media servers** in use, names outside your list may be asked from another of the four DoH providers than the one you chose. Turn the option off to use only your choice.
- Home network sharing is off by default. When on, it listens only on private addresses, answers only devices on the same local subnet, proxies only the domains on your list, and the Windows firewall rule is limited to the app, the local subnet and private networks.
- The app is installed under `Program Files` and its settings live in a folder only administrators can write to, so an unprivileged user can't tamper with files that run as administrator.
- Setup checks every file it installs against a fixed SHA-256 value, writes it straight into `Program Files` and never runs anything from a temporary folder. If it has to download the .NET Framework, it verifies the Microsoft signature first.
- Of the outgoing packets, the engine captures only the ones listed above. Incoming traffic is read from a copy, only to measure distance (TTL) and connection health. The one exception is the fake reset guard: RST packets arriving from ports 443 and 80 are checked, forged ones are held back for up to 1.5 seconds or dropped, and the others are passed on unchanged. Incoming packets that carry data are never held or modified. The filter uses `!impostor` so the engine never re-captures its own packets.
- The connection history stays on your PC and is never sent anywhere. Program traffic is read only while its tab is open and is not saved.
- The connection report contains no local IP address, computer name or user name. Logs and saved network names stay on your PC.

## License

Eclipse Connection is distributed under the [MIT License](LICENSE).

[WinDivert](https://github.com/basil00/WinDivert), included in the Setup, is © basil00 and licensed under LGPL-3.0 (or GPL-2.0). It is distributed unmodified; its license text is in `WinDivert-LICENSE.txt` in the install folder.

## Thanks

Thanks to [GoodbyeDPI](https://github.com/ValdikSS/GoodbyeDPI), [GoodbyeDPI-Turkey](https://github.com/cagritaskn/GoodbyeDPI-Turkey) and [zapret](https://github.com/bol-van/zapret) for showing the way on DPI bypass techniques, and to [WinDivert](https://github.com/basil00/WinDivert). Eclipse Connection contains no code from these projects.

## Disclaimer

This software only changes network traffic on your own computer and never routes traffic through another server. Making sure your use complies with the laws of your country and your provider's terms of service is your responsibility. The software is provided "as is", without any warranty.
