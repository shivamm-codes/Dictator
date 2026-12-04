# Dictator

Dictator is a Windows 11 push-to-talk dictation app. Hold the configured shortcut, speak, and release it to transcribe and paste the result into the app that was active before recording.

## Features

- Push-to-talk shortcut (F9 by default); choose a key with Ctrl, Alt, and/or Shift modifiers in the app.
- Microphone level display and a small listening widget.
- Local Whisper transcription, which keeps recordings on the device.
- Optional cloud providers. OpenAI, Gemini, and DeepSeek receive the recording for transcription. Claude uses local Whisper first, then can receive transcript text to clean up punctuation and recognition typos; it does not receive the audio.
- Dictation language is chosen on the Home screen. Interface language is chosen in Settings (System default, English, Spanish, French, Hindi, Japanese, or Chinese).
- API keys are encrypted for the current Windows account with Windows DPAPI.
- Fixed creator contact links in Settings.

Cloud transcription sends your recording to the provider you select. Claude mode sends transcript text. Providers may charge for API use and have their own data policies. Cloud use is off by default; you must save a provider key and agree to the cloud notice. Check with a parent or guardian before using a paid API account.

## Windows requirements

- Windows 11, 64-bit.
- For running a published release: no .NET installation is needed (the app is published self-contained).
- For building from source: install the .NET 10 SDK.
- A microphone. Dictator may need Windows microphone permission.

The local Whisper model is downloaded the first time local transcription is used (about 150 MB). The Ryzen 7 / 24 GB system is suitable for the CPU model. The NVIDIA GPU is not currently required.

## Install from a release

1. Download and unzip the latest `Dictator-win-x64.zip` from the GitHub Releases page.
2. Open the extracted folder and run `Dictator.exe`.
3. Allow microphone access if Windows asks.
4. Hold F9 to speak, then release it. Select the text field or app where you want the words pasted before starting dictation.

Windows may show a SmartScreen notice for an unsigned community build. Only run releases you trust.

## Build from source

Install the .NET 10 SDK, then open PowerShell in the folder containing `Dictator.csproj` and run:

```powershell
dotnet restore .\Dictator.csproj
dotnet run --project .\Dictator.csproj
```

To create a self-contained Windows 64-bit publish folder:

```powershell
dotnet publish .\Dictator.csproj -c Release -r win-x64 --self-contained true -o .\publish
```

Zip the contents of `publish` for a GitHub release. The executable is `Dictator.exe`.

## Configure cloud transcription

1. Open **Settings → Speech model** and select a provider.
2. Create an API key in that provider's official developer console. Never paste a key into a public issue, chat, or source file.
3. Enter the key in Dictator and use **Test key & save securely**. Dictator stores the key encrypted for the current Windows user.
4. Enable the provider-specific cloud consent and save settings.
5. To stop using a provider, select **Whisper Base · on this device** or remove that provider's saved key.

Provider availability, model IDs, limits, data handling, and pricing may change. DeepSeek currently limits direct ASR uploads to 8 MB. Gemini uses a Gemini audio capable model. Claude mode transcribes locally and sends only text to Claude for cleanup.

## Data and privacy

Recordings are held in memory during transcription and discarded afterward. The local model and settings are stored under `%LOCALAPPDATA%\Dictator`. Provider keys are encrypted with DPAPI. Cloud mode sends content to the selected service as described above. Dictator briefly uses the clipboard to paste recognized text and attempts to restore its previous contents.

## GitHub setup

Create a repository named `Dictator` on GitHub, then from this project folder run:

```powershell
git init
git add .
git commit -m "Initial Dictator release"
git branch -M main
git remote add origin https://github.com/YOUR-USERNAME/Dictator.git
git push -u origin main
```

Replace `YOUR-USERNAME` with the GitHub account that owns the repository. Do not commit API keys, recordings, or generated build folders. The included `.gitignore` excludes build output.

## License

No license has been selected yet. Add a `LICENSE` file before inviting reuse or contributions.
