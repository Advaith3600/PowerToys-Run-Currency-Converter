using System.Diagnostics;
using Wox.Plugin.Logger;

namespace Community.PowerToys.Run.Plugin.CurrencyConverter
{
    /// <summary>What a result's context menu can offer.</summary>
    internal sealed class ResultContext
    {
        public string? Copy { get; init; }

        public string? CopyPlain { get; init; }

        public string? Link { get; init; }

        public string? RemoveAliasKey { get; init; }
    }

    internal static class Helper
    {
        public static bool Copy(string text)
        {
            try
            {
                Clipboard.SetText(text);
            }
            catch (Exception ex)
            {
                Log.Exception("Could not copy to the clipboard", ex, typeof(Helper));
            }

            return true;
        }

        public static bool OpenLink(string target)
        {
            try
            {
                Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Log.Exception("Could not open " + target, ex, typeof(Helper));
            }

            return true;
        }
    }
}
