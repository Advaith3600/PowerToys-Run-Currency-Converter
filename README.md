# Currency Converter

![GitHub Downloads (all assets, all releases)](https://img.shields.io/github/downloads/advaith3600/PowerToys-Run-Currency-Converter/total)
![GitHub Release](https://img.shields.io/github/v/release/advaith3600/PowerToys-Run-Currency-Converter)
[![Mentioned in Awesome PowerToys Run Plugins](https://awesome.re/mentioned-badge.svg)](https://github.com/hlaueriksson/awesome-powertoys-run-plugins)

Convert fiat and crypto currencies from [PowerToys Run](https://learn.microsoft.com/windows/powertoys/run). Type the way you talk, in your own language and number format, and do the maths in the same line.

> PowerToys is moving to [Command Palette](https://learn.microsoft.com/windows/powertoys/command-palette/overview). The same converter, with pins and a dock band on top, is available as [Currency Converter for Command Palette](https://github.com/Advaith3600/Command-Palette-Currency-Converter).

![Converting 100 USD to EUR](screenshots/conversion.png)

## Why you'll love it

- **Natural language**: codes, symbols, and mixed styles all work (`100 inr to usd`, `$100 to €`, `₽100`)
- **Speaks your language**: `100 долларов в рублях`, `Rs. 500`, `100美元换人民币`, `100달러를 원으로`, and `$` means pesos in Mexico
- **Maths built in**: BODMAS/PEMDAS, and mixed currencies in one line (`(2k aed + 500 usd) * 2 to eur`)
- **Shorthands in many languages**: `5k`, `1.5m`, `2 crore`, `5万円`, `3 Mio.`
- **Any number format**: `1.234,56`, `1,234.56`, `1,00,000`, `١٢٫٥`, `三千五百` and `삼만원` all read correctly, and typos like `12..5` or `5x100` are fixed for you
- **Fiat and crypto**: convert in either direction with the free default API
- **Flags and coin icons** on every result, plus the unit rate and when it was updated
- **Aliases**: built-in currency symbols and names, plus your own, managed right from PowerToys Run
- **Free by default**: unlimited daily rates with no API key required

## Requirements

- **PowerToys 0.90 or newer.** The plugin targets .NET 9, so it runs on PowerToys releases built on .NET 9 and on 0.100+, which moved to .NET 10.
- x64 or ARM64 Windows.

## Installation

### Method 1: Winget

```
winget install advaith.CurrencyConverterPowerToys
```

### Method 2: Installer

1. Download the `.exe` for your architecture from the [releases page](https://github.com/advaith3600/powertoys-run-currency-converter/releases).
2. Run it and follow the steps. Close PowerToys first.
3. Start PowerToys again.

### Method 3: Manual

1. Download the `.zip` for your architecture from the [releases page](https://github.com/advaith3600/powertoys-run-currency-converter/releases).
2. Exit PowerToys, then extract the zip into `%LOCALAPPDATA%\Microsoft\PowerToys\PowerToys Run\Plugins`.
3. Start PowerToys again.

You only need to exit PowerToys when updating the plugin. The plugin can also update itself: when a new version is out, it appears at the top of the results.

## Usage

Type `$$` followed by a conversion. Currency codes, symbols, and mixed styles all work:

```
$$ 100 inr to usd
$$ eur 100 in usd
$$ $100
$$ 100R$
$$ ₹100 to eur
$$ 100$ to euro
```

Press **Enter** to copy the converted amount and **Ctrl + Enter** to copy it without thousands separators (handy for spreadsheets). Hover a result to see the unit rate, the inverse rate and when the rate was fetched.

`$$` with nothing after it shows examples, the alias manager and the list of supported currencies.

![The home list](screenshots/home.png)

### Changing / removing the prefix

You can change the `$$` prefix in the PowerToys Run settings. To convert without any prefix, turn on **Include in global result**:

```
1 eur to usd
```

![A conversion in the global results](screenshots/global.png)

Without the prefix you get the same conversions, but warnings are hidden unless you turn them on in [settings](#settings).

### Quick conversions

Type just a number to convert from your local currency into your quick conversion currencies, and from each of them back into your local currency. A currency on its own (`$$ 100 eur`) converts to your local currency and every quick conversion currency.

```
$$ 102.2
```

![Quick conversion of 3600 AED](screenshots/conversion-quick.png)

### Crypto and other currencies

The default API converts between fiat and crypto in either direction. See the [full list of supported currencies](https://cdn.jsdelivr.net/npm/@fawazahmed0/currency-api@latest/v1/currencies.json).

```
$$ 1 btc to usd
$$ 1000 usd to btc
```

![Converting 1 BTC to USD](screenshots/conversion-crypto.png)

### Mathematical calculations

Expressions are evaluated with BODMAS/PEMDAS before converting. Supported operators are `+`, `-`, `*`, `/` and brackets:

```
$$ (12.4 - 34) / 3.3 + 43.3 * 2.22
```

### Mixing currencies

Add or subtract amounts in different currencies and get the total in one currency. With no target, the total is shown in your local currency and every quick conversion currency:

```
$$ 200 aed + 20 usd to eur
$$ (2k aed + 500 usd) * 2 to eur
$$ $100 - €20
```

![Converting a mixed-currency calculation](screenshots/conversion-math.png)

Once more than one currency appears, a bare number is in your local currency: in `200 aed + 5 + 20 usd`, the `5` is 5 of your local currency. Use brackets to apply a currency to a whole calculation: `200 aed + (5 + 20) usd` adds 25 USD. Money can be multiplied or divided by plain numbers, but not by other money.

### Large-number shorthands

A unit can touch the number or follow it after a space, and works anywhere a number does (`2k + 500 usd`):

| Language | Units |
|---|---|
| English | `k` thousand, `m` / `mn` / `mil` million, `b` / `bn` billion, `t` / `tn` trillion, and the full words |
| Indian | `lac` / `lakh` (10⁵), `cr` / `crore` (10⁷), `हज़ार`, `लाख`, `करोड़` |
| Chinese / Japanese | `百` 10², `千` 10³, `万` / `萬` 10⁴, `亿` / `億` 10⁸, `兆` 10¹² |
| Korean | `백`, `천`, `만`, `억`, `조` |
| German / Italian / Dutch / French | `Tsd.`, `Mio.`, `Mln`, `Mrd.`, `Mld`, `Md`, `Bio.` (10¹²), `Tausend`, `Millionen`, `Milliarden`, `mila`, `milioni`, `miliardi` |
| Spanish / Portuguese | `mil` (10³), `millones`, `mi`, `bi`, `tri`, `milhões`, `bilhões` (10⁹) |
| Russian / Ukrainian | `к`, `тыс.` / `тис.`, `тысяч`, `млн`, `миллионов`, `лям`, `млрд`, `миллиардов`, `трлн` |
| Arabic | `ألف`, `مليون`, `مليار`, `تريليون` |

```
$$ 5k usd to eur
$$ 2 crore inr
$$ 5万円 to usd
$$ 3 Mio. € in usd
```

![Japanese numerals with a 万 shorthand](screenshots/cjk-numerals.png)

A Latin or Cyrillic unit only counts when no letter follows it, so `5mxn` is still 5 MXN. `mil` is a thousand when your Windows regional language is Spanish or Portuguese, and `bn` is 10¹² when it is French.

### Your language and region

Currency names and the word for "to" work in many languages, and symbols that several countries share follow your local currency:

| Language | Currencies | "to" |
|---|---|---|
| Russian / Ukrainian | `руб`, `рублей`, `₽`, `доллар`, `долларов`, `евро`, `юань`, `грн`, `гривен`, `тенге` | `в`, `во` |
| Spanish / Portuguese | `dólares`, `pesos`, `reais`, `libras` | `a`, `en`, `para`, `em` |
| German / Italian / French | `Franken`, `Pfund`, `dollari`, `sterline`, `livres` | `in`, `nach`, `a`, `en` |
| Hindi / Indian English | `Rs`, `Rs.`, `rupees`, `रुपये`, `रु` | `to`, `in` |
| Chinese | `元`, `块`, `人民币`, `美元`, `欧元`, `日元`, `港币`, `新台币` | `换`, `兑换`, `换成`, `到`, `是多少` |
| Japanese | `円`, `ドル`, `米ドル`, `ユーロ`, `人民元`, `ウォン` | `を…に`, `は何…` |
| Korean | `원`, `달러`, `유로`, `엔`, `위안`, with particles like `달러를`, `원으로` | spaces are enough |

Arrows (`→`, `->`, `=>`) mean "to" in every language.

![A query in Russian](screenshots/languages.png)

| Typed | Means | Unless your local currency is |
|---|---|---|
| `$` | USD | another dollar or a peso (MXN, CAD, AUD, ARS, …) |
| `dollar`, `bucks` | USD | another dollar (CAD, AUD, SGD, …) |
| `peso`, `pesos` | MXN | another peso (PHP, ARS, COP, …) |
| `¥` | JPY | CNY |
| `元`, `块` | CNY | TWD, HKD or MOP |
| `kr` | SEK | NOK, DKK or ISK |
| `Rs`, `rupees` (or `₨`) | INR (or LKR) | another rupee (PKR, NPR, …) |

Your own alias for one of these, such as `$` to `eur`, always wins. On a Russian or Ukrainian keyboard layout, `12ю5` reads as 12.5 and a code typed in the wrong layout is recognised (`гыв` is USD).

### Number formats

The converter reads the shape of each number instead of assuming one style:

| You type | Read as | Why |
|---|---|---|
| `12,50` or `12.50` | 12.5 | One separator before 1, 2 or 4+ digits is the decimal |
| `1.234,56` or `1,234.56` | 1234.56 | With both, the last one is the decimal |
| `1.234.567` or `1,00,000` | 1234567, 100000 | A repeated separator groups digits, including Indian grouping |
| `1 234,56`, `1'234.50` | 1234.56, 1234.5 | Spaces and apostrophes only group thousands |
| `1,234` or `1.500` | Depends | Could be either, so your region decides and the other reading is listed last |

![1,234 EUR with the other reading listed last](screenshots/number-formats.png)

Only the last row depends on your region; pick a fixed style in [settings](#settings) to stop seeing the other reading. Arabic, Persian, Devanagari, Thai and full-width digits, the `−`, `×` and `÷` signs, and Chinese, Japanese and Korean numerals (`三千五百`, `삼만원`, `3万5千`) all work.

Small slips are fixed for you: `12.`, `12..5`, `5x100`, `100 usd =` and a missing `)` at the end. When a broken number has one clearly likely reading (`1.234.56`, `1 23 usd`), it is used and the guess is shown under the result. Anything else, such as `1,2,3`, gives an error that says what is wrong.

![A typo guess for 1.234.56](screenshots/typo-guess.png)

## Aliases

Aliases map your own words to currency codes, for example `bucks` to `usd`. The common symbols and names ship as defaults.

| Type | What it does |
|---|---|
| `$$ alias` | Lists your aliases. Select one and press **Ctrl + Delete** to remove it |
| `$$ alias euro` | Filters the list |
| `$$ alias add bucks usd` | Adds an alias (Enter saves it) |
| `$$ alias remove bucks` | Removes an alias after you confirm |
| `$$ alias export` | Saves a copy to your Downloads folder |
| `$$ alias reset` | Restores the defaults after you confirm |

![The alias list](screenshots/aliases.png)

![Adding an alias](screenshots/aliases-create.png)

Alias names can contain letters, currency symbols and `_`, but no digits or spaces. You can also edit the file directly: `$$ alias` has an **Open the alias file** entry, and changes apply as soon as you save. The file is `%LOCALAPPDATA%\Microsoft\PowerToys\PowerToys Run\Settings\Plugins\Community.PowerToys.Run.Plugin.CurrencyConverter\alias.json`.

## Settings

Open PowerToys Settings → PowerToys Run → Plugins → Currency Converter.

![Plugin settings](screenshots/settings.png)

| Setting | What it does |
|---|---|
| **Local currency** | Base currency for quick conversions and for amounts typed without a currency |
| **Quick conversion currencies** | Comma-separated targets (for example `USD, EUR, BTC`) |
| **Quick conversion direction** | Whether local → others or others → local is listed first |
| **Decimal separator** | How to read a number that fits either style: follow your region and also show the other reading, or always treat the dot or the comma as the decimal |
| **Result style** | Full (`2 USD → 1.86 EUR`) or Short (`1.86 EUR`) |
| **Show warnings in global results** | Show errors when typing without the prefix |
| **Rate cache duration** | How long rates are reused, in hours (min `0.5`, max `24`) |
| **Conversion API** | Rate provider (see below) |
| **Conversion API key** | Required for ExchangeRate-API, CurrencyAPI and Twelve Data |

## Conversion API

1. **Default: [fawazahmed0/exchange-api](https://github.com/fawazahmed0/exchange-api)**: refreshed daily, free and unlimited, no API key, fiat and crypto. Keep this unless you have a strong reason to switch.
2. **[Frankfurter](https://frankfurter.dev/)**: free central-bank rates, no API key, no crypto.
3. **[ExchangeRate-API](https://www.exchangerate-api.com/)**: updated through the day, free tier of 1,500 requests a month, no crypto, needs a key.
4. **[CurrencyAPI](https://currencyapi.com)**: updated through the day, needs a key.
5. **[Twelve Data](https://twelvedata.com/)**: real-time forex and crypto pairs, free tier of 8 credits a minute and 800 a day, needs a key.

None of these APIs are affiliated with this plugin. To suggest another provider, open a pull request.

## Building

You need the .NET 9 SDK or newer. The plugin targets .NET 9 so it loads in both older and current PowerToys.

```
dotnet test --solution Community.PowerToys.Run.Plugin.CurrencyConverter.sln -p:Platform=x64
./build.ps1
```

`build.ps1` makes the x64 and ARM64 zips in `bin\`, then the installers with [NSIS](https://nsis.sourceforge.io/) and the [nsProcess](https://nsis.sourceforge.io/NsProcess_plugin) plugin. The plugin can sit in the NSIS folder or in `%LOCALAPPDATA%\NSIS-Plugins\nsProcess` (with `Include` and `Plugins\x86-unicode` folders). Use `./build.ps1 -zipOnly` to skip the installers.

## Privacy

The plugin has no analytics or telemetry. Settings and aliases stay on your device, and rates are fetched from the API you select. See the [privacy policy](PRIVACY_POLICY.md).

## License

Free software under the [GNU General Public License v3.0 or later](LICENSE). Versions up to 1.5.4 were released under the MIT License.
