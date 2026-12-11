using System.Text;

namespace PlaylistGenerator
{
    public class QueryParser
    {

        #region Private Properties

        private Token mCurrentToken
        {
            get
            {
                return mTokens[mPosition];
            }
        }

        private readonly List<Token> mTokens;
        private int mPosition;

        #endregion

        #region Constructor

        public QueryParser(string text)
        {
            mTokens = Tokenize(text);
        }

        #endregion

        #region Public Members

        public Node Parse()
        {
            Node result = ParseOr();
            Expect(TokenKind.End);
            return result;
        }

        #endregion

        #region Private Members

        private Node ParseOr()
        {
            Node node = ParseAnd();

            while (MatchWord("OR"))
            {
                node = new BinaryNode(node, ParseAnd(), false);
            }

            return node;
        }

        private Node ParseAnd()
        {
            Node node = ParseUnary();

            while (MatchWord("AND"))
            {
                node = new BinaryNode(node, ParseUnary(), true);
            }

            return node;
        }

        private Node ParseUnary()
        {
            if (MatchWord("NOT"))
            {
                return new NotNode(ParseUnary());
            }

            if (Match(TokenKind.LeftParen))
            {
                Node node = ParseOr();
                Expect(TokenKind.RightParen);
                return node;
            }

            return ParseComparison();
        }

        private Node ParseComparison()
        {
            string field = ExpectWord("field name");

            // FEATURES is a special unary-style comparison:
            // FEATURES Artist Name
            if (field.Equals("FEATURES", StringComparison.OrdinalIgnoreCase))
            {
                string featuredArtist = ReadComparisonValue();
                return new ComparisonNode("FEATURES", "FEATURES", featuredArtist);
            }

            string op = ExpectWord("operator").ToUpperInvariant();

            string[] valid =
            {
                "HAS",
                "IS",
                "GREATER",
                "LESS",
                "EQUAL",
                "PRESENT",
                "MISSING",
            };

            if (!valid.Contains(op))
            {
                throw Error("Unsupported operator '" + op + "'.");
            }

            if (op == "PRESENT" || op == "MISSING")
            {
                return new ComparisonNode(field, op, string.Empty);
            }

            string expected = ReadComparisonValue();

            return new ComparisonNode(field, op, expected);
        }

        private string ReadComparisonValue()
        {
            List<string> parts = new List<string>();

            while (mCurrentToken.Kind == TokenKind.Word && !IsWord("AND") && !IsWord("OR"))
            {
                parts.Add(Advance().Text);
            }

            if (parts.Count == 0)
            {
                throw Error("Expected comparison value.");
            }

            return string.Join(" ", parts);
        }

        private bool MatchWord(string word)
        {
            if (IsWord(word))
            {
                mPosition++;
                return true;
            }

            return false;
        }

        private bool IsWord(string word)
        {
            return mCurrentToken.Kind == TokenKind.Word && string.Equals(mCurrentToken.Text, word, StringComparison.OrdinalIgnoreCase);
        }

        private bool Match(TokenKind kind)
        {
            if (mCurrentToken.Kind == kind)
            {
                mPosition++;
                return true;
            }

            return false;
        }

        private Token Advance()
        {
            return mTokens[mPosition++];
        }

        private string ExpectWord(string description)
        {
            if (mCurrentToken.Kind != TokenKind.Word)
            {
                throw Error("Expected " + description + ".");
            }

            return Advance().Text;
        }

        private void Expect(TokenKind kind)
        {
            if (!Match(kind))
            {
                throw Error("Expected " + kind + ".");
            }
        }

        private FormatException Error(string message)
        {
            return new FormatException(message + " Near token " + (mPosition + 1) + ".");
        }

        private static List<Token> Tokenize(string text)
        {
            List<Token> result = new List<Token>();
            int i = 0;

            while (i < text.Length)
            {
                if (char.IsWhiteSpace(text[i]))
                {
                    i++;
                    continue;
                }

                if (text[i] == '(')
                {
                    result.Add(new Token(TokenKind.LeftParen, "("));
                    i++;
                    continue;
                }

                if (text[i] == ')')
                {
                    result.Add(new Token(TokenKind.RightParen, ")"));
                    i++;
                    continue;
                }

                if (text[i] == '"')
                {
                    i++;
                    StringBuilder quoted = new StringBuilder();

                    while (i < text.Length && text[i] != '"')
                    {
                        if (text[i] == '\\' && i + 1 < text.Length && (text[i + 1] == '\\' || text[i + 1] == '"'))
                        {
                            i++;
                        }

                        quoted.Append(text[i++]);
                    }

                    if (i >= text.Length)
                    {
                        throw new FormatException("Unterminated quoted value.");
                    }

                    i++;
                    result.Add(new Token(TokenKind.Word, quoted.ToString()));
                    continue;
                }

                int start = i;

                while (i < text.Length && !char.IsWhiteSpace(text[i]) && text[i] != '(' && text[i] != ')')
                {
                    i++;
                }

                string word = text.Substring(start, i - start).Trim('%');
                result.Add(new Token(TokenKind.Word, word));
            }

            result.Add(new Token(TokenKind.End, string.Empty));
            return result;
        }

        #endregion

    }
}
