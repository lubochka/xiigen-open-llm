// The independent arithmetic reference of experiment one hundred and nine.
//
// WHY THIS FILE, IN SIMPLE WORDS. The passport requires that the right answer
// (the "reference", gold) belong to the evaluator and be computed BEFORE the model
// says anything. Therefore there is not a single pair
// "expression → number" written down in advance here: the parsing follows the ordinary rules of the integer
// arithmetic of the language with the normal priority of operations. The numbers 14, 13 and 25
// come out of the expressions themselves and not from a list.
//
// The reference is NOT passed either to the training step or to the answer generator. It lives
// only on the side of the check.

using System.Globalization;

namespace P10901;

// The parser of an integer expression: addition/subtraction, multiplication/division,
// parentheses and the unary minus. The priority is the ordinary one: multiplication and division before
// addition and subtraction.
internal static class ArithmeticOracle
{
    // The name of the reference's contract. It is written into the receipts next to the fingerprint, so that
    // a replacement of the reference between the calibration and the result is visible.
    internal const string ContractId = "P109-ARITHMETIC-GOLD-ORACLE-v1";

    // The text of the reference's contract: its fingerprint is exactly the "fingerprint of the reference".
    internal const string ContractText =
        "целочисленная арифметика с обычным приоритетом: скобки, затем унарный минус, " +
        "затем умножение и деление слева направо, затем сложение и вычитание слева направо; " +
        "эталон вычисляется из текста выражения и никогда не читается из ответа модели";

    // Computes the value of the expression. Throws an exception on any unintelligible
    // character: a silent "zero" instead of a parsing is forbidden.
    internal static int Evaluate(string expression)
    {
        // An empty expression is a defect of the harness and not the answer zero.
        if (string.IsNullOrWhiteSpace(expression))
            throw new InvalidOperationException("P109_ORACLE_EMPTY_EXPRESSION");

        // The parsing position goes over the string from left to right.
        var position = 0;

        // The value of the whole expression.
        var value = ParseAddSub(expression, ref position);

        // We skip the trailing spaces, if there are any.
        SkipSpaces(expression, ref position);

        // An unread tail means that the expression is not parsed as a whole.
        if (position != expression.Length)
            throw new InvalidOperationException($"P109_ORACLE_TRAILING_INPUT:{expression[position..]}");

        // The ready number.
        return value;
    }

    // An expression of terms: products joined by plus and minus.
    private static int ParseAddSub(string text, ref int position)
    {
        // The first term.
        var left = ParseMulDiv(text, ref position);

        // While a plus or a minus is ahead, we attach the next term.
        while (true)
        {
            // Spaces between the sign and the number are allowed.
            SkipSpaces(text, ref position);

            // The end of the string means the end of the expression.
            if (position >= text.Length)
                return left;

            // The operation sign at the current position.
            var sign = text[position];

            // Only plus and minus are handled at this priority level.
            if (sign != '+' && sign != '-')
                return left;

            // The sign is read, we go to the next factor.
            position++;

            // The right term of the same level.
            var right = ParseMulDiv(text, ref position);

            // Addition or subtraction by the sign read.
            left = sign == '+' ? left + right : left - right;
        }
    }

    // A term of factors joined by multiplication and division.
    private static int ParseMulDiv(string text, ref int position)
    {
        // The first factor.
        var left = ParseUnary(text, ref position);

        // While a multiplication or division sign is ahead, we attach a factor.
        while (true)
        {
            // Spaces before the sign are allowed.
            SkipSpaces(text, ref position);

            // The end of the string means the end of the term.
            if (position >= text.Length)
                return left;

            // The operation sign at the current position.
            var sign = text[position];

            // Only multiplication and division are handled at this level.
            if (sign != '*' && sign != '/')
                return left;

            // The sign is read, we go to the next factor.
            position++;

            // The right factor.
            var right = ParseUnary(text, ref position);

            // A division by zero is a defect of the task setup and not an answer.
            if (sign == '/' && right == 0)
                throw new InvalidOperationException("P109_ORACLE_DIVISION_BY_ZERO");

            // Multiplication or integer division by the sign read.
            left = sign == '*' ? left * right : left / right;
        }
    }

    // A factor with a possible unary plus or minus in front.
    private static int ParseUnary(string text, ref int position)
    {
        // Spaces before the factor are allowed.
        SkipSpaces(text, ref position);

        // A break of the string at the place of a factor is a defect of the expression.
        if (position >= text.Length)
            throw new InvalidOperationException("P109_ORACLE_UNEXPECTED_END");

        // The unary minus changes the sign of the next factor.
        if (text[position] == '-')
        {
            // The minus is read.
            position++;

            // The sign is applied to the parsed factor.
            return -ParseUnary(text, ref position);
        }

        // The unary plus changes nothing but is allowed.
        if (text[position] == '+')
        {
            // The plus is read.
            position++;

            // The factor is parsed as usual.
            return ParseUnary(text, ref position);
        }

        // The remaining cases are a parenthesis or a number.
        return ParseAtom(text, ref position);
    }

    // The simplest factor: an expression in parentheses or an integer.
    private static int ParseAtom(string text, ref int position)
    {
        // Spaces before the factor are allowed.
        SkipSpaces(text, ref position);

        // A break of the string at the place of a factor is a defect of the expression.
        if (position >= text.Length)
            throw new InvalidOperationException("P109_ORACLE_UNEXPECTED_END");

        // An opening parenthesis begins a nested expression.
        if (text[position] == '(')
        {
            // The parenthesis is read.
            position++;

            // The nested expression is parsed from the very top level.
            var inner = ParseAddSub(text, ref position);

            // Spaces before the closing parenthesis are allowed.
            SkipSpaces(text, ref position);

            // The closing parenthesis is obligatory.
            if (position >= text.Length || text[position] != ')')
                throw new InvalidOperationException("P109_ORACLE_UNBALANCED_PARENTHESIS");

            // The closing parenthesis is read.
            position++;

            // The value of the nested expression.
            return inner;
        }

        // The beginning of the number is remembered, to cut it out as a whole.
        var start = position;

        // We read all the consecutive decimal digits.
        while (position < text.Length && text[position] >= '0' && text[position] <= '9')
            position++;

        // Not a single digit, so at this place there is neither a number nor a parenthesis.
        if (position == start)
            throw new InvalidOperationException($"P109_ORACLE_UNEXPECTED_SYMBOL:{text[position]}");

        // The digits read are converted into a number by culture-independent rules.
        return int.Parse(text[start..position], CultureInfo.InvariantCulture);
    }

    // Skipping spaces: they do not change the value of the expression.
    private static void SkipSpaces(string text, ref int position)
    {
        // We move the position while whitespace characters are met.
        while (position < text.Length && char.IsWhiteSpace(text[position]))
            position++;
    }

    // Extracts the expression from a prompt of the form "C# value: 2+3*4 =".
    // The prompt comes from the passport; the reference is computed by the extracted expression.
    internal static string ExtractExpression(string prompt, string prefix)
    {
        // The prompt must begin with the assigned prefix.
        if (!prompt.StartsWith(prefix, StringComparison.Ordinal))
            throw new InvalidOperationException($"P109_ORACLE_PROMPT_PREFIX:{prompt}");

        // The prompt must end with an equals sign.
        if (!prompt.EndsWith("=", StringComparison.Ordinal))
            throw new InvalidOperationException($"P109_ORACLE_PROMPT_SUFFIX:{prompt}");

        // Between the prefix and the equals sign lies the expression itself.
        var body = prompt[prefix.Length..^1];

        // The leading and trailing spaces of the prompt are not part of the expression.
        return body.Trim();
    }
}
