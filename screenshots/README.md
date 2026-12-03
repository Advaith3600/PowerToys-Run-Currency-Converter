# Screenshots

The images here are captured by the scripts in [`tools`](tools), so they can be regenerated after a UI change.

## Regenerating

1. Install the plugin build you want to show and start PowerToys. The capture uses the PowerToys Run shortcut `Ctrl + Alt + Space`.
2. In the plugin settings, set **Local currency** to `AED`, **Quick conversion currencies** to `USD, EUR, INR, BTC`, and turn on **Include in global result**. In the PowerToys Run settings, set **Number of results shown before scrolling** to `6`.
3. Capture the launcher shots. The script opens PowerToys Run over a black backdrop, types each query, waits for the results and saves the window to `tools\raw`. Don't touch the mouse or keyboard while it runs.

   ```powershell
   powershell -ExecutionPolicy Bypass -File screenshots\tools\capture.ps1
   ```

   Pass `-Only home,global` to capture just some of them.
4. Open PowerToys Settings on the PowerToys Run page, then capture the plugin card. The script expands the Currency Converter card with UI Automation and saves `tools\raw\settings.png`.

   ```powershell
   powershell -ExecutionPolicy Bypass -File screenshots\tools\settings.ps1
   ```

5. Add the gradient background, rounded corners and shadow, writing the results into this folder:

   ```powershell
   dotnet run screenshots\tools\beautify.cs -- screenshots\tools\raw screenshots
   ```

## Shot list

| File | Query typed in PowerToys Run |
| --- | --- |
| `home.png` | `$$` (examples, alias manager, currency list) |
| `conversion.png` | `$$ 100 usd to eur` |
| `conversion-quick.png` | `$$ 3600` |
| `conversion-math.png` | `$$ (2k aed + 500 usd) * 2 to eur` |
| `conversion-crypto.png` | `$$ 1 btc to usd` |
| `languages.png` | `$$ 100 долларов в рублях` |
| `cjk-numerals.png` | `$$ 5万円 to usd` |
| `number-formats.png` | `$$ 1,234 eur` |
| `typo-guess.png` | `$$ 1.234.56 usd to eur` |
| `aliases.png` | `$$ alias` |
| `aliases-create.png` | `$$ alias add holiday thb` |
| `global.png` | `10 eur to usd` (no action keyword) |
| `settings.png` | PowerToys Settings → PowerToys Run → Currency Converter |

## Look

`beautify.cs` reproduces the ShareX **Beautify image** settings used for the [Command Palette version](https://github.com/Advaith3600/Command-Palette-Currency-Converter/tree/main/screenshots):

| Setting | Value |
| --- | --- |
| Margin | `50px` |
| Padding | `0px` |
| Rounded corner | `14px` |
| Background | Diagonal gradient `#FF512F` → `#DD2476` |
| Shadow | Black, radius `30px`, opacity `80%`, distance `10px`, straight down |
