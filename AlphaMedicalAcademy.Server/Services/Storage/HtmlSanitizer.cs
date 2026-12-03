using System.Text;
using System.Text.RegularExpressions;
using AngleSharp.Html.Parser;
using AngleSharp.Dom;

namespace AlphaMedicalAcademy.Server.Services.Storage;

public static class HtmlSanitizerService
{
    private static readonly Lazy<HtmlSanitizerConfig> _config = new(() => new HtmlSanitizerConfig());

    public static string Sanitize(string html, SanitizeMode mode = SanitizeMode.LessonContent)
    {
        if (string.IsNullOrWhiteSpace(html)) return string.Empty;
        return _config.Value.GetSanitizer(mode).Sanitize(html);
    }

    public static string SanitizeForPreview(string html)
    {
        return Sanitize(html, SanitizeMode.Preview);
    }

    public static bool IsValidHtml(string html)
    {
        if (string.IsNullOrWhiteSpace(html)) return true;
        try
        {
            var sanitized = Sanitize(html);
            return !string.IsNullOrEmpty(sanitized);
        }
        catch
        {
            return false;
        }
    }
}

public enum SanitizeMode
{
    LessonContent,
    Preview,
    ResourceDescription
}

internal sealed class HtmlSanitizerConfig
{
    private readonly IHtmlSanitizer _lessonSanitizer;
    private readonly IHtmlSanitizer _previewSanitizer;
    private readonly IHtmlSanitizer _descriptionSanitizer;

    public HtmlSanitizerConfig()
    {
        _lessonSanitizer = CreateLessonSanitizer();
        _previewSanitizer = CreatePreviewSanitizer();
        _descriptionSanitizer = CreateDescriptionSanitizer();
    }

    public IHtmlSanitizer GetSanitizer(SanitizeMode mode)
    {
        return mode switch
        {
            SanitizeMode.LessonContent => _lessonSanitizer,
            SanitizeMode.Preview => _previewSanitizer,
            SanitizeMode.ResourceDescription => _descriptionSanitizer,
            _ => _lessonSanitizer
        };
    }

    private IHtmlSanitizer CreateLessonSanitizer()
    {
        return new CustomHtmlSanitizer(new CustomHtmlSanitizer.Options
        {
            AllowedTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "p", "br", "hr",
                "h1", "h2", "h3", "h4", "h5", "h6",
                "strong", "b", "em", "i", "u", "s", "strike", "sub", "sup",
                "ul", "ol", "li",
                "blockquote", "cite", "q",
                "pre", "code", "kbd", "samp", "var",
                "a", "img", "figure", "figcaption",
                "table", "thead", "tbody", "tfoot", "tr", "th", "td", "caption", "colgroup", "col",
                "div", "span", "section", "article", "aside", "header", "footer", "main", "nav",
                "dl", "dt", "dd",
                "abbr", "acronym", "address", "dfn", "time", "mark", "ins", "del",
                "details", "summary",
                "ruby", "rt", "rp",
                "wbr"
            },
            AllowedAttributes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "href", "title", "alt", "src", "width", "height", "loading",
                "class", "id", "style", "dir", "lang", "xml:lang",
                "cite", "datetime", "target", "rel",
                "colspan", "rowspan", "scope", "headers", "align", "valign",
                "start", "type", "reversed",
                "open", "summary",
                "data-*", "aria-*", "role", "tabindex"
            },
            AllowedSchemes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "http", "https", "mailto", "tel", "data"
            },
            AllowedCssProperties = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "color", "background-color", "font-family", "font-size", "font-weight", "font-style",
                "text-align", "text-decoration", "text-transform", "line-height", "letter-spacing",
                "margin", "margin-top", "margin-right", "margin-bottom", "margin-left",
                "padding", "padding-top", "padding-right", "padding-bottom", "padding-left",
                "border", "border-top", "border-right", "border-bottom", "border-left",
                "border-color", "border-style", "border-width", "border-radius",
                "width", "height", "max-width", "max-height", "min-width", "min-height",
                "display", "float", "clear", "overflow", "visibility",
                "direction", "unicode-bidi", "writing-mode",
                "list-style-type", "list-style-position", "list-style-image",
                "table-layout", "border-collapse", "border-spacing",
                "vertical-align", "white-space", "word-wrap", "word-break",
                "opacity", "cursor", "pointer-events"
            },
            AllowedAtRules = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "media", "supports"
            },
            AllowedCssClasses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "text-left", "text-center", "text-right", "text-justify",
                "text-primary", "text-secondary", "text-success", "text-danger", "text-warning", "text-info",
                "bg-primary", "bg-secondary", "bg-success", "bg-danger", "bg-warning", "bg-info",
                "font-bold", "font-italic", "font-mono",
                "table-responsive", "table-striped", "table-bordered", "table-hover",
                "img-fluid", "img-thumbnail", "figure-caption",
                "code-inline", "code-block",
                "blockquote-footer", "blockquote-reverse",
                "rtl", "ltr",
                "math-formula", "chemical-formula",
                "reference-citation", "footnote-ref", "footnote"
            },
            AttributeValidators = new Dictionary<string, Func<string, bool>>(StringComparer.OrdinalIgnoreCase)
            {
                ["href"] = value =>
                {
                    if (string.IsNullOrWhiteSpace(value)) return false;
                    return value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                           value.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                           value.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) ||
                           value.StartsWith("tel:", StringComparison.OrdinalIgnoreCase) ||
                           value.StartsWith("#", StringComparison.Ordinal) ||
                           value.StartsWith("/api/v1/resources/", StringComparison.OrdinalIgnoreCase);
                },
                ["src"] = value =>
                {
                    if (string.IsNullOrWhiteSpace(value)) return false;
                    return value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                           value.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                           value.StartsWith("data:", StringComparison.OrdinalIgnoreCase) ||
                           value.StartsWith("/api/v1/resources/", StringComparison.OrdinalIgnoreCase) ||
                           value.StartsWith("/resources/", StringComparison.OrdinalIgnoreCase);
                },
                ["style"] = value =>
                {
                    if (string.IsNullOrWhiteSpace(value)) return true;
                    var dangerousPatterns = new[]
                    {
                        @"expression\s*\(",
                        @"behavior\s*:",
                        @"-moz-binding",
                        @"javascript\s*:",
                        @"vbscript\s*:",
                        @"@import",
                        @"@media\s*{[^}]*expression"
                    };
                    return !dangerousPatterns.Any(p => Regex.IsMatch(value, p, RegexOptions.IgnoreCase));
                },
                ["class"] = value =>
                {
                    if (string.IsNullOrWhiteSpace(value)) return true;
                    return !value.Contains("script", StringComparison.OrdinalIgnoreCase) &&
                           !value.Contains("onclick", StringComparison.OrdinalIgnoreCase) &&
                           !value.Contains("onload", StringComparison.OrdinalIgnoreCase);
                }
            }
        });
    }

    private IHtmlSanitizer CreatePreviewSanitizer()
    {
        return new CustomHtmlSanitizer(new CustomHtmlSanitizer.Options
        {
            AllowedTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "p", "br", "hr",
                "h1", "h2", "h3", "h4", "h5", "h6",
                "strong", "b", "em", "i", "u", "s", "sub", "sup",
                "ul", "ol", "li",
                "blockquote", "cite", "q",
                "pre", "code", "kbd", "samp",
                "a", "img", "figure", "figcaption",
                "table", "thead", "tbody", "tfoot", "tr", "th", "td", "caption",
                "div", "span", "section", "article", "aside", "header", "footer", "main", "nav",
                "dl", "dt", "dd",
                "abbr", "acronym", "address", "dfn", "time", "mark", "ins", "del"
            },
            AllowedAttributes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "href", "title", "alt", "src", "width", "height", "loading",
                "class", "id", "style", "dir", "lang", "xml:lang",
                "cite", "datetime", "target", "rel",
                "colspan", "rowspan", "scope", "headers", "align", "valign",
                "start", "type", "reversed"
            },
            AllowedSchemes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "http", "https", "mailto", "tel", "data"
            },
            AllowedCssProperties = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "color", "background-color", "font-family", "font-size", "font-weight", "font-style",
                "text-align", "text-decoration", "text-transform", "line-height", "letter-spacing",
                "margin", "margin-top", "margin-right", "margin-bottom", "margin-left",
                "padding", "padding-top", "padding-right", "padding-bottom", "padding-left",
                "border", "border-top", "border-right", "border-bottom", "border-left",
                "border-color", "border-style", "border-width", "border-radius",
                "width", "height", "max-width", "max-height", "min-width", "min-height",
                "display", "float", "clear", "overflow", "visibility",
                "direction", "unicode-bidi", "writing-mode",
                "list-style-type", "list-style-position", "list-style-image",
                "table-layout", "border-collapse", "border-spacing",
                "vertical-align", "white-space", "word-wrap", "word-break",
                "opacity", "cursor", "pointer-events"
            },
            AllowedCssClasses = new HashSet<string>(StringComparer.OrdinalIgnoreCase),
            AttributeValidators = new Dictionary<string, Func<string, bool>>(StringComparer.OrdinalIgnoreCase)
            {
                ["href"] = value =>
                {
                    if (string.IsNullOrWhiteSpace(value)) return false;
                    return value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                           value.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                           value.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) ||
                           value.StartsWith("tel:", StringComparison.OrdinalIgnoreCase) ||
                           value.StartsWith("#", StringComparison.Ordinal);
                },
                ["src"] = value =>
                {
                    if (string.IsNullOrWhiteSpace(value)) return false;
                    return value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                           value.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                           value.StartsWith("data:", StringComparison.OrdinalIgnoreCase) ||
                           value.StartsWith("/resources/", StringComparison.OrdinalIgnoreCase);
                }
            }
        });
    }

    private IHtmlSanitizer CreateDescriptionSanitizer()
    {
        return new CustomHtmlSanitizer(new CustomHtmlSanitizer.Options
        {
            AllowedTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "p", "br", "strong", "b", "em", "i", "u", "s", "sub", "sup",
                "ul", "ol", "li", "a", "span", "abbr", "acronym", "dfn", "time", "mark"
            },
            AllowedAttributes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "href", "title", "class", "id", "style", "dir", "lang", "xml:lang",
                "cite", "datetime", "target", "rel"
            },
            AllowedSchemes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "http", "https", "mailto", "tel"
            },
            AllowedCssProperties = new HashSet<string>(StringComparer.OrdinalIgnoreCase),
            AllowedCssClasses = new HashSet<string>(StringComparer.OrdinalIgnoreCase),
            AttributeValidators = new Dictionary<string, Func<string, bool>>(StringComparer.OrdinalIgnoreCase)
            {
                ["href"] = value =>
                {
                    if (string.IsNullOrWhiteSpace(value)) return false;
                    return value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                           value.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                           value.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) ||
                           value.StartsWith("tel:", StringComparison.OrdinalIgnoreCase);
                }
            }
        });
    }
}

internal interface IHtmlSanitizer
{
    string Sanitize(string html);
}

internal sealed class CustomHtmlSanitizer : IHtmlSanitizer
{
    public sealed class Options
    {
        public HashSet<string> AllowedTags { get; init; } = new(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> AllowedAttributes { get; init; } = new(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> AllowedSchemes { get; init; } = new(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> AllowedCssProperties { get; init; } = new(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> AllowedAtRules { get; init; } = new(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> AllowedCssClasses { get; init; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, Func<string, bool>> AttributeValidators { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    }

    private readonly Options _options;
    private readonly HtmlParser _parser;

    public CustomHtmlSanitizer(Options options)
    {
        _options = options;
        _parser = new HtmlParser();
    }

    public string Sanitize(string html)
    {
        if (string.IsNullOrWhiteSpace(html)) return string.Empty;

        var document = _parser.ParseDocument(html);
        SanitizeNode(document.DocumentElement);
        return document.DocumentElement.OuterHtml;
    }

    private void SanitizeNode(INode node)
    {
        if (node is IElement element)
        {
            SanitizeElement(element);
        }

        var childNodes = node.ChildNodes.ToList();
        foreach (var child in childNodes)
        {
            SanitizeNode(child);
        }
    }

    private void SanitizeElement(IElement element)
    {
        var tagName = element.TagName.ToLowerInvariant();

        // Remove disallowed tags
        if (!_options.AllowedTags.Contains(tagName))
        {
            // Keep the children but remove the element itself
            var parent = element.ParentElement;
            if (parent != null)
            {
                var children = element.ChildNodes.ToList();
                foreach (var child in children)
                {
                    element.RemoveChild(child);
                    parent.InsertBefore(child, element);
                }
                element.Remove();
            }
            return;
        }

        // Sanitize attributes
        var attributesToRemove = new List<string>();
        foreach (var attr in element.Attributes)
        {
            var attrName = attr.Name.ToLowerInvariant();
            var attrValue = attr.Value;

            // Check if attribute is allowed (including wildcard patterns like data-*, aria-*)
            var isAllowed = _options.AllowedAttributes.Contains(attrName) ||
                           (_options.AllowedAttributes.Contains("data-*") && attrName.StartsWith("data-", StringComparison.OrdinalIgnoreCase)) ||
                           (_options.AllowedAttributes.Contains("aria-*") && attrName.StartsWith("aria-", StringComparison.OrdinalIgnoreCase));

            if (!isAllowed)
            {
                attributesToRemove.Add(attr.Name);
                continue;
            }

            // Validate attribute value
            if (_options.AttributeValidators.TryGetValue(attrName, out var validator))
            {
                if (!validator(attrValue))
                {
                    attributesToRemove.Add(attr.Name);
                    continue;
                }
            }

            // Special handling for style attribute
            if (attrName == "style" && _options.AllowedCssProperties.Count > 0)
            {
                var sanitizedStyle = SanitizeStyle(attrValue);
                if (sanitizedStyle != attrValue)
                {
                    element.SetAttribute("style", sanitizedStyle);
                }
            }

            // Special handling for href and src - validate schemes
            if ((attrName == "href" || attrName == "src") && _options.AllowedSchemes.Count > 0)
            {
                if (!IsValidScheme(attrValue))
                {
                    attributesToRemove.Add(attr.Name);
                }
            }

            // Special handling for class attribute
            if (attrName == "class" && _options.AllowedCssClasses.Count > 0)
            {
                var sanitizedClass = SanitizeClass(attrValue);
                if (sanitizedClass != attrValue)
                {
                    if (string.IsNullOrWhiteSpace(sanitizedClass))
                    {
                        attributesToRemove.Add(attr.Name);
                    }
                    else
                    {
                        element.SetAttribute("class", sanitizedClass);
                    }
                }
            }
        }

        foreach (var attrName in attributesToRemove)
        {
            element.RemoveAttribute(attrName);
        }
    }

    private string SanitizeStyle(string style)
    {
        if (string.IsNullOrWhiteSpace(style)) return string.Empty;

        var properties = style.Split(';', StringSplitOptions.RemoveEmptyEntries);
        var allowedProperties = new List<string>();

        foreach (var prop in properties)
        {
            var parts = prop.Split(':', 2);
            if (parts.Length != 2) continue;

            var name = parts[0].Trim().ToLowerInvariant();
            var value = parts[1].Trim();

            if (_options.AllowedCssProperties.Contains(name))
            {
                // Check for dangerous patterns in value
                var dangerousPatterns = new[]
                {
                    @"expression\s*\(",
                    @"behavior\s*:",
                    @"-moz-binding",
                    @"javascript\s*:",
                    @"vbscript\s*:",
                    @"@import",
                    @"@media\s*{[^}]*expression"
                };
                if (!dangerousPatterns.Any(p => Regex.IsMatch(value, p, RegexOptions.IgnoreCase)))
                {
                    allowedProperties.Add($"{name}: {value}");
                }
            }
        }

        return string.Join("; ", allowedProperties);
    }

    private string SanitizeClass(string classValue)
    {
        if (string.IsNullOrWhiteSpace(classValue)) return string.Empty;

        var classes = classValue.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var allowedClasses = classes
            .Where(c => _options.AllowedCssClasses.Contains(c))
            .ToList();

        return string.Join(" ", allowedClasses);
    }

    private bool IsValidScheme(string url)
    {
        if (string.IsNullOrWhiteSpace(url)) return false;

        // Allow relative URLs
        if (url.StartsWith("/") || url.StartsWith("#") || url.StartsWith("./") || url.StartsWith("../"))
            return true;

        // Check for allowed schemes
        foreach (var scheme in _options.AllowedSchemes)
        {
            if (url.StartsWith($"{scheme}:", StringComparison.OrdinalIgnoreCase))
                return true;
        }

        // Allow data URIs for images
        if (url.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            return true;

        return false;
    }
}