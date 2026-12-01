using System.Collections.Generic;
using System.Text;

namespace Metanui.Ui.Generators.Razor;

/// <summary>
/// Parses the Razor subset Metanui reads: <c>@using</c>, <c>@namespace</c>, <c>@code { }</c>,
/// <c>@* *@</c>, elements and components with attributes, text with <c>@expr</c> and <c>@(expr)</c>,
/// <c>@{ statements }</c>, <c>@if</c>/<c>else</c> and <c>@foreach</c>; inside code blocks, C# statements,
/// markup, <c>if</c> and <c>foreach</c>. Anything else is recorded as unsupported.
/// </summary>
/// <remarks>Spike: a hand-written scanner, not Razor's parser.</remarks>
internal sealed class RazorParser
{
    private static readonly HashSet<string> VoidElements =
    [
        "input",
        "br",
        "hr",
        "img",
        "meta",
        "link",
    ];

    private readonly string _text;

    private readonly List<string> _usings = [];

    private readonly List<string> _unsupported = [];

    private readonly StringBuilder _code = new();

    private string? _namespace;

    private int _position;

    private RazorParser(string text) => _text = text;

    public static RazorDocument Parse(string text)
    {
        var parser = new RazorParser(text);
        var body = parser.ParseMarkup(closingTag: null);

        return new RazorDocument(
            parser._usings,
            parser._namespace,
            body,
            parser._code.ToString(),
            parser._unsupported
        );
    }

    private bool AtEnd => _position >= _text.Length;

    private char Current => AtEnd ? '\0' : _text[_position];

    private int Line => CountLines(_position);

    /// <summary>Markup until <paramref name="closingTag" /> (<c>&lt;/tag&gt;</c>), or the end of the file.</summary>
    private List<RazorNode> ParseMarkup(string? closingTag)
    {
        var nodes = new List<RazorNode>();
        var segments = new List<RazorSegment>();
        var literal = new StringBuilder();

        void FlushText()
        {
            if (literal.Length > 0)
            {
                segments.Add(new RazorSegment(literal.ToString(), isExpression: false));
                literal.Clear();
            }

            if (HasContent(segments))
            {
                nodes.Add(new RazorText(Trim(segments)));
            }

            segments.Clear();
        }

        while (!AtEnd)
        {
            if (closingTag is not null && Peek($"</{closingTag}"))
            {
                FlushText();
                SkipPast('>');

                return nodes;
            }

            if (Current == '<' && _position + 1 < _text.Length && IsTagStart(_text[_position + 1]))
            {
                FlushText();
                nodes.Add(ParseElement());

                continue;
            }

            if (Current == '@')
            {
                var expression = ReadInlineExpression();

                if (expression is not null)
                {
                    if (literal.Length > 0)
                    {
                        segments.Add(new RazorSegment(literal.ToString(), isExpression: false));
                        literal.Clear();
                    }

                    segments.Add(new RazorSegment(expression, isExpression: true));

                    continue;
                }

                FlushText();

                if (ParseTransition() is { } node)
                {
                    nodes.Add(node);
                }

                continue;
            }

            literal.Append(Current);
            _position++;
        }

        FlushText();

        return nodes;
    }

    /// <summary>An inline <c>@expr</c>, <c>@(expr)</c> or <c>@@</c>; null when the <c>@</c> starts a directive or block.</summary>
    private string? ReadInlineExpression()
    {
        var next = _position + 1 < _text.Length ? _text[_position + 1] : '\0';

        if (next == '@')
        {
            _position += 2;

            return "\"@\"";
        }

        if (next == '(')
        {
            _position++;

            return ReadBalanced('(', ')');
        }

        if (!char.IsLetter(next) && next != '_')
        {
            return null;
        }

        var word = WordAt(_position + 1);

        if (IsKeyword(word))
        {
            return null;
        }

        _position++;

        return ReadImplicitExpression();
    }

    /// <summary><c>a.b(c).d[e]</c>: identifiers, member access, calls and indexers, as Razor reads them.</summary>
    private string ReadImplicitExpression()
    {
        var start = _position;

        while (!AtEnd)
        {
            ReadIdentifier();

            while (Current is '(' or '[')
            {
                ReadBalanced(Current, Current == '(' ? ')' : ']');
            }

            var continues =
                Current == '.'
                && _position + 1 < _text.Length
                && (char.IsLetter(_text[_position + 1]) || _text[_position + 1] == '_');

            if (!continues)
            {
                break;
            }

            _position++;
        }

        return _text.Substring(start, _position - start);
    }

    /// <summary>A directive or block after <c>@</c>: <c>@using</c>, <c>@namespace</c>, <c>@code</c>, <c>@{</c>, <c>@if</c>, <c>@foreach</c>, <c>@*</c>.</summary>
    private RazorNode? ParseTransition()
    {
        _position++;

        if (Current == '*')
        {
            SkipPast("*@");

            return null;
        }

        if (Current == '{')
        {
            return new RazorStatement(Unwrap(ReadBalanced('{', '}')));
        }

        var word = WordAt(_position);

        switch (word)
        {
            case "using":
                _usings.Add(ReadLine().Trim().TrimEnd(';'));
                return null;
            case "namespace":
                _position += word.Length;
                _namespace = ReadLine().Trim();
                return null;
            case "code":
                _position += word.Length;
                SkipWhitespace();
                _code.Append(Unwrap(ReadBalanced('{', '}'))).Append('\n');
                return null;
            case "inherits":
                // The design-time base for the editor (RazorComponent<T>); the build sets Component<T>.
                ReadLine();
                return null;
            case "if":
                return ParseIf();
            case "foreach":
                return ParseForEach();
            default:
                _unsupported.Add($"@{word} (line {Line + 1})");
                ReadLine();
                return null;
        }
    }

    private RazorIf ParseIf()
    {
        _position += 2;
        SkipWhitespace();

        var condition = Unwrap(ReadBalanced('(', ')'));
        var then = ParseCodeBlock();

        SkipWhitespace();

        if (!PeekWord("else"))
        {
            return new RazorIf(condition, then, null);
        }

        _position += 4;
        SkipWhitespace();

        var otherwise = PeekWord("if") ? [ParseIf()] : ParseCodeBlock();

        return new RazorIf(condition, then, otherwise);
    }

    private RazorForEach ParseForEach()
    {
        _position += "foreach".Length;
        SkipWhitespace();

        var header = Unwrap(ReadBalanced('(', ')'));

        return new RazorForEach(header, ParseCodeBlock());
    }

    /// <summary>A <c>{ ... }</c> block in code context: markup elements, C# statements, <c>if</c>, <c>foreach</c>.</summary>
    private List<RazorNode> ParseCodeBlock()
    {
        SkipWhitespace();
        Expect('{');

        var nodes = new List<RazorNode>();

        while (true)
        {
            SkipWhitespace();

            if (AtEnd || Current == '}')
            {
                _position++;

                return nodes;
            }

            if (Current == '<')
            {
                nodes.Add(ParseElement());
            }
            else if (Current == '@')
            {
                if (ReadInlineExpression() is { } expression)
                {
                    nodes.Add(new RazorText([new RazorSegment(expression, isExpression: true)]));
                }
                else if (ParseTransition() is { } node)
                {
                    nodes.Add(node);
                }
            }
            else if (PeekWord("if"))
            {
                nodes.Add(ParseIf());
            }
            else if (PeekWord("foreach"))
            {
                nodes.Add(ParseForEach());
            }
            else
            {
                nodes.Add(new RazorStatement(ReadStatement()));
            }
        }
    }

    private RazorElement ParseElement()
    {
        var line = Line;

        _position++;

        var tag = ReadName();
        var attributes = new List<RazorAttribute>();

        while (true)
        {
            SkipWhitespace();

            if (Peek("/>"))
            {
                _position += 2;

                return new RazorElement(tag, attributes, [], line);
            }

            if (Current == '>')
            {
                _position++;

                break;
            }

            attributes.Add(ParseAttribute());
        }

        var children = VoidElements.Contains(tag) ? [] : ParseMarkup(closingTag: tag);

        return new RazorElement(tag, attributes, children, line);
    }

    private RazorAttribute ParseAttribute()
    {
        var name = ReadName();

        SkipWhitespace();

        if (Current != '=')
        {
            return new RazorAttribute(name, "", []);
        }

        _position++;
        SkipWhitespace();

        var quote = Current;

        _position++;

        var start = _position;

        while (!AtEnd && Current != quote)
        {
            if (Current == '@' && _position + 1 < _text.Length && _text[_position + 1] == '(')
            {
                _position++;
                ReadBalanced('(', ')');

                continue;
            }

            _position++;
        }

        var raw = _text.Substring(start, _position - start);

        _position++;

        return new RazorAttribute(name, raw, Segments(raw));
    }

    /// <summary>An attribute value as text and <c>@expressions</c>.</summary>
    private static List<RazorSegment> Segments(string raw)
    {
        var inner = new RazorParser(raw);
        var segments = new List<RazorSegment>();
        var literal = new StringBuilder();

        while (!inner.AtEnd)
        {
            if (inner.Current == '@' && inner.ReadInlineExpression() is { } expression)
            {
                if (literal.Length > 0)
                {
                    segments.Add(new RazorSegment(literal.ToString(), isExpression: false));
                    literal.Clear();
                }

                segments.Add(new RazorSegment(expression, isExpression: true));

                continue;
            }

            literal.Append(inner.Current);
            inner._position++;
        }

        if (literal.Length > 0)
        {
            segments.Add(new RazorSegment(literal.ToString(), isExpression: false));
        }

        return segments;
    }

    /// <summary>A C# statement up to its <c>;</c> (or its block), skipping strings and nested delimiters.</summary>
    private string ReadStatement()
    {
        var start = _position;
        var depth = 0;

        while (!AtEnd)
        {
            var character = Current;

            if (character == '"' || character == '\'')
            {
                SkipString();

                continue;
            }

            if (character is '(' or '[' or '{')
            {
                depth++;
            }
            else if (character is ')' or ']' or '}')
            {
                if (depth == 0)
                {
                    break;
                }

                depth--;
            }
            else if (character == ';' && depth == 0)
            {
                _position++;

                break;
            }

            _position++;
        }

        return _text.Substring(start, _position - start).Trim();
    }

    /// <summary>From an opening delimiter at the current position to its match; returns the text with both.</summary>
    private string ReadBalanced(char open, char close)
    {
        var start = _position;
        var depth = 0;

        while (!AtEnd)
        {
            var character = Current;

            if (character == '"' || character == '\'')
            {
                SkipString();

                continue;
            }

            if (character == open)
            {
                depth++;
            }
            else if (character == close)
            {
                depth--;

                if (depth == 0)
                {
                    _position++;

                    break;
                }
            }

            _position++;
        }

        return _text.Substring(start, _position - start);
    }

    /// <summary>Skips a string or char literal, including <c>$"..{..}.."</c> with nested braces and quotes.</summary>
    private void SkipString()
    {
        var quote = Current;
        var interpolated = _position > 0 && _text[_position - 1] == '$';
        var verbatim = _position > 0 && _text[_position - 1] == '@';

        _position++;

        while (!AtEnd && Current != quote)
        {
            if (Current == '\\' && !verbatim)
            {
                _position += 2;

                continue;
            }

            if (interpolated && Current == '{')
            {
                ReadBalanced('{', '}');

                continue;
            }

            _position++;
        }

        _position++;
    }

    private void ReadIdentifier()
    {
        while (!AtEnd && (char.IsLetterOrDigit(Current) || Current == '_'))
        {
            _position++;
        }
    }

    private string ReadName()
    {
        var start = _position;

        while (
            !AtEnd && (char.IsLetterOrDigit(Current) || Current is '-' or '@' or ':' or '_' or '.')
        )
        {
            _position++;
        }

        return _text.Substring(start, _position - start);
    }

    private string ReadLine()
    {
        var start = _position;

        while (!AtEnd && Current != '\n')
        {
            _position++;
        }

        return _text.Substring(start, _position - start).Replace("using ", "");
    }

    private string WordAt(int position)
    {
        var end = position;

        while (end < _text.Length && (char.IsLetterOrDigit(_text[end]) || _text[end] == '_'))
        {
            end++;
        }

        return _text.Substring(position, end - position);
    }

    private bool PeekWord(string word) => WordAt(_position) == word;

    private bool Peek(string value) =>
        string.CompareOrdinal(_text, _position, value, 0, value.Length) == 0;

    private void SkipPast(char character)
    {
        while (!AtEnd && Current != character)
        {
            _position++;
        }

        _position++;
    }

    private void SkipPast(string value)
    {
        while (!AtEnd && !Peek(value))
        {
            _position++;
        }

        _position += value.Length;
    }

    private void SkipWhitespace()
    {
        while (!AtEnd && char.IsWhiteSpace(Current))
        {
            _position++;
        }
    }

    private void Expect(char character)
    {
        if (Current == character)
        {
            _position++;
        }
        else
        {
            _unsupported.Add($"expected '{character}' (line {Line + 1})");
        }
    }

    private int CountLines(int position)
    {
        var lines = 0;

        for (var index = 0; index < position && index < _text.Length; index++)
        {
            if (_text[index] == '\n')
            {
                lines++;
            }
        }

        return lines;
    }

    private static bool IsTagStart(char character) => char.IsLetter(character);

    private static bool IsKeyword(string word) =>
        word
            is "using"
                or "namespace"
                or "code"
                or "if"
                or "foreach"
                or "for"
                or "while"
                or "switch"
                or "inherits"
                or "inject"
                or "page"
                or "layout"
                or "implements"
                or "attribute"
                or "typeparam"
                or "bind"
                or "rendermode"
                or "preservewhitespace";

    /// <summary>The text inside a balanced block, without its outer delimiters.</summary>
    private static string Unwrap(string block) =>
        block.Length >= 2 ? block.Substring(1, block.Length - 2) : "";

    private static bool HasContent(List<RazorSegment> segments)
    {
        foreach (var segment in segments)
        {
            if (segment.IsExpression || segment.Text.Trim().Length > 0)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Collapses whitespace runs and trims the ends, as the spike's text rule.</summary>
    private static List<RazorSegment> Trim(List<RazorSegment> segments)
    {
        var trimmed = new List<RazorSegment>();

        for (var index = 0; index < segments.Count; index++)
        {
            var segment = segments[index];

            if (segment.IsExpression)
            {
                trimmed.Add(segment);

                continue;
            }

            var text = System.Text.RegularExpressions.Regex.Replace(segment.Text, @"\s+", " ");

            if (index == 0)
            {
                text = text.TrimStart();
            }

            if (index == segments.Count - 1)
            {
                text = text.TrimEnd();
            }

            if (text.Length > 0)
            {
                trimmed.Add(new RazorSegment(text, isExpression: false));
            }
        }

        return trimmed;
    }
}
