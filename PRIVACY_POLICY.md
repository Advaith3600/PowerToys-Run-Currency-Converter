# Privacy Policy

**Currency Converter for PowerToys Run** ("this plugin") respects your privacy. This policy describes what data is handled on your device and what is sent over the network when you use the plugin.

**Last updated: 2026-12-03**
**Publisher:** Advaith A J

## Summary

This plugin does **not** collect, sell, or upload personal information to the publisher. There is no account system, analytics, advertising, or telemetry.

## Data stored on your device

| Data | Purpose |
| --- | --- |
| Settings (local currency, quick currencies, decimal separator, result style, cache duration, selected API, optional API key, global-result options) | Remember your preferences |
| Custom currency aliases (`alias.json`) | Your alias list |
| In-memory exchange-rate cache | Reduce repeat network requests while PowerToys is running |

Settings and aliases are saved in PowerToys Run's plugin settings folder under `%LOCALAPPDATA%\Microsoft\PowerToys\PowerToys Run\Settings\Plugins\Community.PowerToys.Run.Plugin.CurrencyConverter`. Alias exports are written to your Downloads folder only when you ask for one. You can remove this data by deleting that folder or uninstalling the plugin.

## Network requests

To fetch exchange rates, the plugin contacts the rate provider you select in settings:

1. **Default**: [fawazahmed0/currency-api](https://github.com/fawazahmed0/exchange-api) via the jsDelivr CDN, with a Cloudflare Pages fallback
2. **Frankfurter**: [frankfurter.dev](https://frankfurter.dev/)
3. **ExchangeRate-API**: [exchangerate-api.com](https://www.exchangerate-api.com/)
4. **CurrencyAPI**: [currencyapi.com](https://currencyapi.com/)
5. **Twelve Data**: [twelvedata.com](https://twelvedata.com/)

These requests include currency codes and, for providers that require one, the API key you enter in settings. Like any HTTPS request, the provider also receives standard connection metadata such as your IP address. Their own privacy policies apply to that data.

The self-updater checks this plugin's GitHub releases for new versions and downloads an update only when you choose to install it.

Flag and crypto icons are bundled with the plugin and are never fetched at runtime. Flag artwork is based on public country flags (via [flagcdn.com](https://flagcdn.com/) / [flagpedia.net](https://flagpedia.net)); most crypto icons are from the CC0 [cryptocurrency-icons](https://github.com/spothq/cryptocurrency-icons) set, and a few newer coins come from [CoinCap](https://coincap.io/) icon assets.

The plugin does not send your search queries, aliases, or settings to the publisher.

## Clipboard

When you choose a conversion result, the converted amount is copied to the system clipboard. Clipboard contents stay on your device unless you paste them elsewhere.

## Contact

Questions about this policy: open an issue on the [GitHub repository](https://github.com/Advaith3600/PowerToys-Run-Currency-Converter).

## Changes

If this policy is updated, the "Last updated" date above will change.
