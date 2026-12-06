# iOS OTP Bridge for Windows

Bring iOS's one-tap **"From Messages"** verification code helper to Windows.

**Website & Interactive Setup Guide:** https://ios-otp-bridge.pages.dev

## Why this exists

Apple's SMS AutoFill works seamlessly between an iPhone and a Mac, but stops at Windows. Third-party workarounds usually route your 2FA codes through external cloud relays or overwrite your clipboard.

**iOS OTP Bridge** is a single ~56 KB native Windows tray app paired with a native Apple Shortcuts automation:

- **100% local, zero cloud:** Texts go straight from your iPhone to your Windows PC over USB Personal Hotspot or local Wi-Fi.
- **Never steals focus:** Uses `WS_EX_NOACTIVATE` + `MA_NOACTIVATE` so clicking the floating pill keeps your cursor inside your browser or app.
- **Keeps your clipboard clean:** Types ASCII digits directly with Win32 `SendInput` (`KEYEVENTF_UNICODE`), works across English and Persian keyboard layouts, and handles split 6-box React/bank OTP inputs. (Optional clipboard-preserving `Ctrl+V` mode included.)
- **Global paste hotkey:** Press `Ctrl+Alt+V` without even moving your mouse.
- **Smart multi-language parser:** Extracts English and Persian/Arabic (`۰-۹`, `٠-٩`) codes, WebOTP (`@domain #code`), Google `G-` codes, and `رمز پویا` / `کد تایید`, while ignoring normal chats and bank balance/withdrawal alerts.
- **Zero dependencies:** Compiles in under 1 second using Windows' built-in `.NET Framework` compiler (`csc.exe`).

## Quick Start

### 1. Run on Windows
Download the latest release zip from [Releases](https://github.com/mahdiElmi/ios-otp-bridge/releases/latest) (or run `.\build.ps1` to compile from source) and launch `OtpBridge.exe`.

- First run generates a random 32-character secret token in `config.json`.
- Right-click the green Messages tray icon -> **Allow Windows Firewall (Admin)** to allow local/USB-tether traffic on TCP port `47821`.
- Test from iPhone Safari by opening `http://<YOUR-PC-NAME>.local:47821/ping` (or your PC's local/USB-tether IP shown in the tray menu).

### 2. Create the iPhone Automation (Shortcuts)

#### On iOS 26 (Unified Shortcuts editor)
1. Open **Shortcuts** -> **Automation** tab -> `+` -> **Message**.
2. Tap the blue **`Sender`** word on row 1 and change it to **`Message`**, then remove the duplicate row (`-`).
3. Put a single space (` `) in `Message contains`.
4. Tap **`(>)`** next to `where` -> ensure **Automation** is ON and **Confirm Before Run** is OFF.
5. Below the trigger, add:
   - **Get Battery Status** -> change `Battery Level` to **`Is Connected to Charger`** *(optional guard so it stays quiet when unplugged away from your PC)*
   - **If** (`Is Connected to Charger` is `Yes`)
   - Inside the `If` block, add **Get Contents of URL**:
     - **URL:** `http://<YOUR-PC-NAME>.local:47821/otp` (or `http://<YOUR-PC-IP>:47821/otp`)
     - **Method:** `POST`
     - **Headers:** `X-OTP-Token` = your token from tray menu -> *Copy Secret Token*
     - **Request Body:** `JSON`
       - Text `text` -> `Shortcut Input` (`Content`)
       - Text `sender` -> `Shortcut Input` (`Sender`) *(optional)*
6. Tap **`(i)`** -> ensure **Allow Running When Locked** is enabled, then save.

#### On iOS 17 - 18
1. Open **Shortcuts** -> **Automation** tab -> `+` -> **Message**.
2. Leave **Sender** blank, put a single space (` `) in **Message Contains**, select **Run Immediately**, turn **Notify When Run** OFF, and tap **Next** -> **New Blank Automation**.
3. Add the same **Get Battery Status** -> **If** -> **Get Contents of URL** actions as above.

## Build & Test from Source

Requires Windows 10 or 11 (uses built-in `csc.exe`, no SDK install needed):

```powershell
# Compile OtpBridge.exe
.\build.ps1

# Run OTP parser unit tests (22 cases: English, Persian, false-positive filters)
.\test.ps1
```

## HTTP API (Local)

- `GET /ping` - Health & local IP discovery (no token required).
- `POST /otp` - Accepts JSON (`{"text":"...","sender":"..."}`), form-encoded, or raw text. Requires `X-OTP-Token` header, `Authorization: Bearer <token>`, `?token=`, or JSON `token`.
- `GET /latest` - Loopback-only (`127.0.0.1`) active unexpired OTP JSON for optional browser extensions.
- `POST /test` - Loopback-only test pill trigger.

## License

MIT
