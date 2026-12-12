using System.Text.RegularExpressions;
using Xunit.Sdk;

namespace FinanceManager.Tests.TestHelpers;

/// <summary>
/// Provides small assertion helpers for semantic cases that are not covered by xUnit assertions.
/// </summary>
public static class TestAssert
{
    /// <summary>
    /// Executes an assertion and prepends contextual information when the assertion fails.
    /// </summary>
    /// <param name="context">The contextual information to include in assertion failures.</param>
    /// <param name="assertion">The assertion to execute.</param>
    public static void WithContext(string? context, Action assertion)
    {
        try
        {
            assertion();
        }
        catch (XunitException exception) when (!string.IsNullOrWhiteSpace(context))
        {
            throw new XunitException($"{context}{Environment.NewLine}{exception.Message}", exception);
        }
    }

    /// <summary>
    /// Executes an asynchronous assertion and prepends contextual information when the assertion fails.
    /// </summary>
    /// <param name="context">The contextual information to include in assertion failures.</param>
    /// <param name="assertion">The asynchronous assertion to execute.</param>
    public static async Task WithContextAsync(string? context, Func<Task> assertion)
    {
        try
        {
            await assertion();
        }
        catch (XunitException exception) when (!string.IsNullOrWhiteSpace(context))
        {
            throw new XunitException($"{context}{Environment.NewLine}{exception.Message}", exception);
        }
    }

    /// <summary>
    /// Executes an assertion and prepends contextual information when the assertion fails.
    /// </summary>
    /// <typeparam name="T">The assertion result type.</typeparam>
    /// <param name="context">The contextual information to include in assertion failures.</param>
    /// <param name="assertion">The assertion to execute.</param>
    /// <returns>The result produced by the assertion.</returns>
    public static T WithContext<T>(string? context, Func<T> assertion)
    {
        try
        {
            return assertion();
        }
        catch (XunitException exception) when (!string.IsNullOrWhiteSpace(context))
        {
            throw new XunitException($"{context}{Environment.NewLine}{exception.Message}", exception);
        }
    }

    /// <summary>
    /// Verifies that a value is greater than another value.
    /// </summary>
    /// <typeparam name="T">The comparable value type.</typeparam>
    /// <param name="actual">The actual value.</param>
    /// <param name="expected">The value the actual value must exceed.</param>
    /// <param name="context">Optional contextual information for assertion failures.</param>
    public static void GreaterThan<T>(T actual, T expected, string? context = null)
    {
        WithContext(context, () => Assert.True(Comparer<T>.Default.Compare(actual, expected) > 0,
            $"Expected {Format(actual)} to be greater than {Format(expected)}."));
    }

    /// <summary>
    /// Verifies that a value is greater than or equal to another value.
    /// </summary>
    /// <typeparam name="T">The comparable value type.</typeparam>
    /// <param name="actual">The actual value.</param>
    /// <param name="expected">The lower boundary value.</param>
    /// <param name="context">Optional contextual information for assertion failures.</param>
    public static void GreaterThanOrEqualTo<T>(T actual, T expected, string? context = null)
    {
        WithContext(context, () => Assert.True(Comparer<T>.Default.Compare(actual, expected) >= 0,
            $"Expected {Format(actual)} to be greater than or equal to {Format(expected)}."));
    }

    /// <summary>
    /// Verifies that a value is less than another value.
    /// </summary>
    /// <typeparam name="T">The comparable value type.</typeparam>
    /// <param name="actual">The actual value.</param>
    /// <param name="expected">The value the actual value must be below.</param>
    /// <param name="context">Optional contextual information for assertion failures.</param>
    public static void LessThan<T>(T actual, T expected, string? context = null)
    {
        WithContext(context, () => Assert.True(Comparer<T>.Default.Compare(actual, expected) < 0,
            $"Expected {Format(actual)} to be less than {Format(expected)}."));
    }

    /// <summary>
    /// Verifies that a value is less than or equal to another value.
    /// </summary>
    /// <typeparam name="T">The comparable value type.</typeparam>
    /// <param name="actual">The actual value.</param>
    /// <param name="expected">The upper boundary value.</param>
    /// <param name="context">Optional contextual information for assertion failures.</param>
    public static void LessThanOrEqualTo<T>(T actual, T expected, string? context = null)
    {
        WithContext(context, () => Assert.True(Comparer<T>.Default.Compare(actual, expected) <= 0,
            $"Expected {Format(actual)} to be less than or equal to {Format(expected)}."));
    }

    /// <summary>
    /// Verifies that two decimal values differ by at most the specified tolerance.
    /// </summary>
    /// <param name="expected">The expected value.</param>
    /// <param name="actual">The actual value.</param>
    /// <param name="tolerance">The maximum allowed absolute difference.</param>
    /// <param name="context">Optional contextual information for assertion failures.</param>
    public static void EqualWithinTolerance(decimal expected, decimal actual, decimal tolerance, string? context = null)
    {
        WithContext(context, () => Assert.True(Math.Abs(actual - expected) <= tolerance,
            $"Expected {actual} to be within {tolerance} of {expected}."));
    }

    /// <summary>
    /// Verifies that a nullable decimal value is not null and differs from the expected value by at most the specified tolerance.
    /// </summary>
    /// <param name="expected">The expected value.</param>
    /// <param name="actual">The actual value.</param>
    /// <param name="tolerance">The maximum allowed absolute difference.</param>
    /// <param name="context">Optional contextual information for assertion failures.</param>
    public static void EqualWithinTolerance(decimal expected, decimal? actual, decimal tolerance, string? context = null)
    {
        WithContext(context, () =>
        {
            Assert.NotNull(actual);
            Assert.True(Math.Abs(actual.Value - expected) <= tolerance,
                $"Expected {actual.Value} to be within {tolerance} of {expected}.");
        });
    }

    /// <summary>
    /// Verifies that two double values differ by at most the specified tolerance.
    /// </summary>
    /// <param name="expected">The expected value.</param>
    /// <param name="actual">The actual value.</param>
    /// <param name="tolerance">The maximum allowed absolute difference.</param>
    /// <param name="context">Optional contextual information for assertion failures.</param>
    public static void EqualWithinTolerance(double expected, double actual, double tolerance, string? context = null)
    {
        WithContext(context, () => Assert.True(Math.Abs(actual - expected) <= tolerance,
            $"Expected {actual} to be within {tolerance} of {expected}."));
    }

    /// <summary>
    /// Verifies that an action does not throw an exception.
    /// </summary>
    /// <param name="action">The action to execute.</param>
    /// <param name="context">Optional contextual information for assertion failures.</param>
    public static void DoesNotThrow(Action action, string? context = null)
    {
        WithContext(context, () => Assert.Null(Record.Exception(action)));
    }

    /// <summary>
    /// Verifies that an asynchronous operation does not throw an exception.
    /// </summary>
    /// <param name="operation">The asynchronous operation to execute.</param>
    /// <param name="context">Optional contextual information for assertion failures.</param>
    /// <returns>A task representing the assertion.</returns>
    public static async Task DoesNotThrowAsync(Func<Task> operation, string? context = null)
    {
        var exception = await Record.ExceptionAsync(operation);
        WithContext(context, () => Assert.Null(exception));
    }

    /// <summary>
    /// Verifies that an asynchronous operation does not throw an exception and returns its result.
    /// </summary>
    /// <typeparam name="T">The operation result type.</typeparam>
    /// <param name="operation">The asynchronous operation to execute.</param>
    /// <param name="context">Optional contextual information for assertion failures.</param>
    /// <returns>The operation result when no exception occurred.</returns>
    public static async Task<T?> DoesNotThrowAsync<T>(Func<Task<T>> operation, string? context = null)
    {
        T? result = default;
        var exception = await Record.ExceptionAsync(async () => result = await operation());
        WithContext(context, () => Assert.Null(exception));
        return result;
    }

    /// <summary>
    /// Verifies that a string collection contains at least one value matching a wildcard pattern.
    /// The wildcard semantics use <c>*</c> for zero or more characters and <c>?</c> for exactly one character.
    /// </summary>
    /// <param name="collection">The collection to inspect.</param>
    /// <param name="wildcardPattern">The wildcard pattern that must match a complete string value.</param>
    /// <param name="context">Optional contextual information for assertion failures.</param>
    public static void ContainsWildcardMatch(IEnumerable<string?> collection, string wildcardPattern, string? context = null)
    {
        var regexPattern = "^" + Regex.Escape(wildcardPattern).Replace("\\*", ".*").Replace("\\?", ".") + "$";
        WithContext(context, () => Assert.Contains(collection, value =>
            value is not null && Regex.IsMatch(value, regexPattern, RegexOptions.Singleline, TimeSpan.FromSeconds(1))));
    }

    /// <summary>
    /// Verifies that two sequences have the same number of elements and are deeply equivalent at each position.
    /// </summary>
    /// <typeparam name="TExpected">The expected element type.</typeparam>
    /// <typeparam name="TActual">The actual element type.</typeparam>
    /// <param name="expected">The expected sequence.</param>
    /// <param name="actual">The actual sequence.</param>
    /// <param name="context">Optional contextual information for assertion failures.</param>
    public static void EquivalentInOrder<TExpected, TActual>(IEnumerable<TExpected> expected, IEnumerable<TActual> actual, string? context = null)
    {
        var expectedItems = expected.ToArray();
        var actualItems = actual.ToArray();
        WithContext(context, () =>
        {
            Assert.Equal(expectedItems.Length, actualItems.Length);
            for (var index = 0; index < expectedItems.Length; index++)
            {
                Assert.Equivalent(expectedItems[index], actualItems[index], strict: true);
            }
        });
    }

    /// <summary>
    /// Verifies that the expected sequence occurs in the same relative order within the actual sequence.
    /// The matching elements do not have to be contiguous.
    /// </summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="expectedSubsequence">The expected ordered subsequence.</param>
    /// <param name="actualSequence">The actual sequence.</param>
    /// <param name="context">Optional contextual information for assertion failures.</param>
    public static void ContainsInOrder<T>(IEnumerable<T> expectedSubsequence, IEnumerable<T> actualSequence, string? context = null)
    {
        var expectedItems = expectedSubsequence.ToArray();
        var actualItems = actualSequence.ToArray();
        var actualIndex = 0;
        foreach (var expectedItem in expectedItems)
        {
            var found = false;
            while (actualIndex < actualItems.Length)
            {
                if (EqualityComparer<T>.Default.Equals(actualItems[actualIndex], expectedItem))
                {
                    found = true;
                    actualIndex++;
                    break;
                }

                actualIndex++;
            }

            WithContext(context, () => Assert.True(found,
                $"Expected sequence to contain {Format(expectedItem)} in order."));
        }
    }

    /// <summary>
    /// Verifies that a string does not start with the specified prefix using ordinal comparison.
    /// </summary>
    /// <param name="actual">The actual string.</param>
    /// <param name="expectedStart">The prefix that must not occur at the start.</param>
    /// <param name="context">Optional contextual information for assertion failures.</param>
    public static void DoesNotStartWith(string? actual, string expectedStart, string? context = null)
    {
        WithContext(context, () =>
        {
            Assert.True(actual is not null, "Expected a non-null string.");
            Assert.False(actual.StartsWith(expectedStart, StringComparison.Ordinal),
                $"Expected {Format(actual)} not to start with {Format(expectedStart)}.");
        });
    }

    private static string Format(object? value)
    {
        return value switch
        {
            null => "<null>",
            string text => $"\"{text}\"",
            _ => Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty
        };
    }
}
