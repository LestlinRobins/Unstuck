# Privacy Policy

Unstuck is designed to be **privacy-first and local-first**.

## What Unstuck Does NOT Collect
- No user accounts or sign-in.
- No analytics or telemetry.
- No cloud uploads or remote diagnostic storage.
- No AI/LLM calls on your network data.
- No browsing history, credentials, or Wi-Fi passwords.

## External Network Requests Made During Diagnostics
When you explicitly click **Check my connection**, Unstuck performs minimal, standard connectivity probes:
- **DNS resolution:** Queries `example.com`, `cloudflare.com`, and `microsoft.com` using your configured system DNS.
- **Direct IP reachability & stability:** Connects to TCP/443 or sends bounded ICMP probes to `1.1.1.1` / `8.8.8.8`.
- **Captive portal check:** Sends an HTTP GET to `http://www.msftconnecttest.com/connecttest.txt` (with redirects disabled) to detect Wi-Fi sign-in portals.
- **HTTPS/TLS check:** Sends an HTTPS HEAD request to `https://www.microsoft.com` (fallback `https://cloudflare.com`).

No background network monitoring occurs without your action.

## Local Storage
- Diagnostic history and settings are stored locally in `%LocalAppData%\Unstuck\` (`history.json` and `settings.json`).
- You can disable or clear diagnostic history anytime in **History** or **Settings**.

## Report Sharing & Redaction
Before exporting or copying a diagnostic report, Unstuck warns you that reports may contain IP addresses, Wi-Fi SSIDs, and adapter names, and enables automatic redaction by default.
