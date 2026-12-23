# HeyClicky Local browser extension

This build connects Chrome or Brave to the HeyClicky app running locally on this Windows PC. It uses the app's `com.heyclicky.browser` native-messaging host and loopback bridge; it does not call an online browser-control service.

## Install

1. Start the local HeyClicky app.
2. In the app, open **Settings → Integrations → Chrome** and press **Connect**. The app registers its native host for installed Chromium browsers.
3. If HeyClicky offers its browser setup/drag-and-drop flow, finish that flow in the browser.
4. To load this folder yourself, open `chrome://extensions` in Chrome or `brave://extensions` in Brave, enable **Developer mode**, choose **Load unpacked**, and select this extension folder.
5. Open the extension menu. Its status should change to **Connected**. If it says **Paused**, connect the browser profile currently in use from Clicky's Integrations settings.

## What it can access

The extension requests `nativeMessaging`, `debugger`, `tabs`, `storage`, `alarms`, `tabGroups`, and `downloads`, with `<all_urls>` host access. These permissions let a Clicky browser task inspect and operate pages in the connected browser. Keep the local app open while browser tasks are running; stop a task in Clicky or from the extension popup.

The public extension key is retained so the local native host recognizes this extension ID. No provider API key is stored in this folder.
