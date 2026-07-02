using System;
using System.Text;

namespace Xandevelop.Wigwam.OutputTargets
{
    // Renders an "emit" template, e.g. "Driver.FindElement({target}).SendKeys({value});".
    //
    //   {name}          placeholder, rendered in the target's default style
    //   {name:raw}      placeholder, rendered verbatim (no quoting; controls render as their bare selector)
    //   {name:literal}  placeholder, forced to a string literal
    //   {{ and }}       literal braces (for target code that itself uses braces)
    public static class TemplateRenderer
    {
        public static string Render(string template, Func<string, string, string> resolvePlaceholder)
        {
            if (template == null) return "";

            var sb = new StringBuilder();
            int i = 0;
            while (i < template.Length)
            {
                char c = template[i];
                if (c == '{')
                {
                    if (i + 1 < template.Length && template[i + 1] == '{') { sb.Append('{'); i += 2; continue; }

                    int close = template.IndexOf('}', i + 1);
                    if (close < 0) { sb.Append(template.Substring(i)); break; } // Unterminated - emit as-is

                    string inner = template.Substring(i + 1, close - i - 1);
                    string name = inner;
                    string modifier = null;

                    int colon = inner.LastIndexOf(':');
                    if (colon >= 0)
                    {
                        string candidate = inner.Substring(colon + 1).Trim().ToLowerInvariant();
                        if (candidate == "raw" || candidate == "literal")
                        {
                            name = inner.Substring(0, colon);
                            modifier = candidate;
                        }
                    }

                    sb.Append(resolvePlaceholder(name.Trim(), modifier));
                    i = close + 1;
                }
                else if (c == '}' && i + 1 < template.Length && template[i + 1] == '}')
                {
                    sb.Append('}');
                    i += 2;
                }
                else
                {
                    sb.Append(c);
                    i++;
                }
            }
            return sb.ToString();
        }
    }
}
