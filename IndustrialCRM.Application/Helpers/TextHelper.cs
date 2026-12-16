using System;
using System.Collections.Generic;
using System.Text;

namespace IndustrialCRM.Application.Helpers
{
    public static class TextHelper
    {

        public static string Normalize(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return string.Empty;

            var sb = new StringBuilder(input.Length);
            var lastWasSpace = true;

            foreach (var ch in input)
            {
                char c = ch switch
                {
                    'ي' => 'ی',
                    'ك' => 'ک',
                    '‌' => ' ',
                    >= '۰' and <= '۹' => (char)('0' + (ch - '۰')),
                    >= '٠' and <= '٩' => (char)('0' + (ch - '٠')),
                    _ => char.ToLowerInvariant(ch)
                };

                if (char.IsWhiteSpace(c))
                {
                    if (lastWasSpace) continue;
                    sb.Append(' ');
                    lastWasSpace = true;
                }
                else
                {
                    sb.Append(c);
                    lastWasSpace = false;
                }
            }

            return sb.ToString().Trim();
        }
    }
}
