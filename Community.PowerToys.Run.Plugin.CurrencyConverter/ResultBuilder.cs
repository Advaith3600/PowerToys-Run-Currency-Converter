using Community.PowerToys.Run.Plugin.CurrencyConverter.Core;
using Wox.Plugin;

namespace Community.PowerToys.Run.Plugin.CurrencyConverter
{
    /// <summary>
    /// Turns a <see cref="ConversionOutcome"/> into a PowerToys Run result. PowerToys Run has no
    /// details pane, so the rates and update time go into the subtitle and tooltip.
    /// </summary>
    internal static class ResultBuilder
    {
        internal const string ErrorSubtitle = "Press Enter to open the list of supported currencies";

        public static Result Build(ConversionOutcome outcome, Settings settings, string? note, string iconPath, string warningIconPath)
        {
            if (!outcome.IsSuccess)
            {
                string? link = outcome.HelpUrl;
                return new Result
                {
                    Title = outcome.Title,
                    SubTitle = link is null ? string.Empty : ErrorSubtitle,
                    IcoPath = warningIconPath,
                    ContextData = link is null ? null : new ResultContext { Link = link },
                    Action = _ => link is null || Helper.OpenLink(link),
                };
            }

            string toCode = outcome.ToCurrency.ToUpperInvariant();
            string shortTitle = $"{outcome.ToFormatted} {toCode}";
            bool full = settings.OutputStyle != (int)OutputStyleMode.Compact;
            string toCopy = outcome.ToFormatted;
            string plain = Core.CurrencyConverter.ToPlainNumber(toCopy);

            return new Result
            {
                Title = full ? outcome.Title : shortTitle,
                SubTitle = note ?? BuildSubtitle(outcome, full),
                QueryTextDisplay = shortTitle,
                IcoPath = CurrencyIconManager.For(outcome.ToCurrency) ?? iconPath,
                ToolTipData = new ToolTipData(outcome.Title, BuildToolTip(outcome, note)),
                ContextData = new ResultContext { Copy = toCopy, CopyPlain = plain },
                Action = _ => Helper.Copy(toCopy),
            };
        }

        internal static string BuildSubtitle(ConversionOutcome outcome, bool full)
        {
            List<string> parts = [];
            if (!full)
            {
                parts.Add("from " + outcome.SourceFormatted);
            }

            // A mixed total lists one rate per currency; the first one keeps the line short.
            ConversionDetail? rate = outcome.Details.FirstOrDefault(d => d.Key != "Updated at" && d.Key != "Inverse rate");
            if (rate is not null)
            {
                parts.Add(rate.Text);
            }

            ConversionDetail? updated = outcome.Details.FirstOrDefault(d => d.Key == "Updated at");
            if (updated is not null && updated.Text != "—")
            {
                parts.Add("Updated " + updated.Text);
            }

            return string.Join(" · ", parts);
        }

        internal static string BuildToolTip(ConversionOutcome outcome, string? note)
        {
            IEnumerable<string> lines = outcome.Details.Select(d => $"{d.Key}: {d.Text}");
            if (!string.IsNullOrEmpty(note))
            {
                lines = lines.Prepend("Note: " + note);
            }

            return string.Join(Environment.NewLine, lines.Append("Enter to copy, Ctrl+Enter to copy the plain number"));
        }
    }
}
