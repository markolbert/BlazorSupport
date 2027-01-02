using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;

namespace J4JSoftware.BlazorSupport;

public sealed record GlossaryPopupItem(int Id, string Phrase, string DescriptionHtml);

public sealed record GlossaryProcessResult(
    string Html,
    IReadOnlyList<GlossaryPopupItem> MatchedItems);

public static class GlossaryHtmlProcessor
{
    private static readonly HtmlParser Parser = new();

    private static readonly HashSet<string> SkippedTags = new(StringComparer.OrdinalIgnoreCase)
    {
        "a", "code", "pre", "h1", "h2", "h3", "h4", "h5", "h6",
        "script", "style", "button", "textarea", "input", "select", "option"
    };

    private sealed record TermPattern(GlossaryEntry Entry, string Term);

    public static GlossaryProcessResult Apply(
        string? html,
        IReadOnlyCollection<GlossaryEntry> entries,
        bool matchFirstOccurrenceOnly = true)
    {
        if (string.IsNullOrWhiteSpace(html) || entries.Count == 0)
        {
            return new GlossaryProcessResult(html ?? string.Empty, []);
        }

        // Expand Phrase + Aliases and sort longest first so more specific phrases win
        var patterns = new List<TermPattern>();
        foreach (var entry in entries)
        {
            if (!string.IsNullOrWhiteSpace(entry.Phrase))
            {
                patterns.Add(new TermPattern(entry, entry.Phrase.Trim()));
            }

            if (!string.IsNullOrWhiteSpace(entry.Aliases))
            {
                foreach (var alias in entry.Aliases.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    if (!string.Equals(alias, entry.Phrase.Trim(), StringComparison.OrdinalIgnoreCase))
                    {
                        patterns.Add(new TermPattern(entry, alias));
                    }
                }
            }
        }

        if (patterns.Count == 0)
        {
            return new GlossaryProcessResult(html, []);
        }

        var termToEntry = new Dictionary<string, GlossaryEntry>(StringComparer.OrdinalIgnoreCase);
        var orderedUniqueTerms = new List<string>();
        foreach (var p in patterns.OrderByDescending(x => x.Term.Length))
        {
            if (termToEntry.TryAdd(p.Term, p.Entry))
            {
                orderedUniqueTerms.Add(p.Term);
            }
        }

        var alternation = string.Join('|', orderedUniqueTerms.Select(Regex.Escape));
        var regex = new Regex(
            $@"(?<!\w)(?:{alternation})(?!\w)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        var document = Parser.ParseDocument($"<body>{html}</body>");
        var body = document.Body;
        if (body is null)
        {
            return new GlossaryProcessResult(html, []);
        }

        var matchedIds = new HashSet<int>();
        var matchedItems = new List<GlossaryPopupItem>();
        var textNodes = new List<IText>();

        CollectEligibleTextNodes(body, textNodes);

        foreach (var textNode in textNodes)
        {
            var text = textNode.TextContent;
            if (string.IsNullOrWhiteSpace(text))
                continue;

            var matches = regex.Matches(text);
            if (matches.Count == 0)
                continue;

            var parent = textNode.Parent;
            if (parent is null)
                continue;

            var replacements = new List<INode>();
            var cursor = 0;
            var anyReplaced = false;

            foreach (Match match in matches)
            {
                if (!termToEntry.TryGetValue(match.Value, out var entry))
                    continue;

                if (matchFirstOccurrenceOnly && matchedIds.Contains(entry.Id))
                    continue;

                if (match.Index > cursor)
                {
                    replacements.Add(document.CreateTextNode(text[cursor..match.Index]));
                }

                var trigger = document.CreateElement("span");
                trigger.SetAttribute("role", "button");
                trigger.SetAttribute("tabindex", "0");
                trigger.SetAttribute("class", "blog-glossary-term");
                trigger.SetAttribute("data-glossary-id", entry.Id.ToString());
                trigger.TextContent = match.Value;
                replacements.Add(trigger);

                if (matchedIds.Add(entry.Id))
                {
                    matchedItems.Add(new GlossaryPopupItem(
                        entry.Id,
                        entry.Phrase,
                        BlogHtmlSanitizer.Sanitize(entry.Description)));
                }

                cursor = match.Index + match.Length;
                anyReplaced = true;
            }

            if (!anyReplaced)
                continue;

            if (cursor < text.Length)
            {
                replacements.Add(document.CreateTextNode(text[cursor..]));
            }

            foreach (var node in replacements)
            {
                parent.InsertBefore(node, textNode);
            }

            parent.RemoveChild(textNode);
        }

        return new GlossaryProcessResult(body.InnerHtml, matchedItems);
    }

    private static void CollectEligibleTextNodes(INode node, List<IText> results)
    {
        foreach (var child in node.ChildNodes)
        {
            if (child is IElement element)
            {
                if (SkippedTags.Contains(element.TagName)
                    || element.ClassList.Contains("blog-glossary-term"))
                {
                    continue;
                }

                CollectEligibleTextNodes(element, results);
            }
            else if (child is IText text)
            {
                results.Add(text);
            }
        }
    }
}

