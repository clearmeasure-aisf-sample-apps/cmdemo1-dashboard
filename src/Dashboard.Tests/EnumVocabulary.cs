namespace Dashboard.Tests;

/// <summary>
/// The half of an enum's pin that belongs to the BCL rather than to the enum: what every closed, <see cref="int" />
/// backed vocabulary of the house says about itself whatever its words are. An enum's own edge-case file keeps its
/// names, its numbers, its words and its prose; what it hands here is only the claim the house makes of every such
/// enum - the whole vocabulary in its declared order, an <see cref="int" /> underneath and no set, nothing outside the
/// vocabulary defined, and a value outside it saying the number it stands on.
/// <para>
/// Every failure message names the enum it was asked about, so a broken pin points at the enum and not only at this
/// shared code.
/// </para>
/// <para>
/// It also holds the readings an enum's own file asserts its words against - its names, its numbers, its count, the
/// type underneath, the four values just outside it and the members it declares - so that the BCL calls and the
/// reflection behind them are written here once, and each file says only its enum's words and its claims.
/// </para>
/// <para>
/// The house's enums are closed, <see cref="int" /> backed vocabularies, so every method here is written over the
/// <typeparamref name="T" /> an enum's own file hands: the claim is the same for each, and the enum is named in the
/// failure.
/// </para>
/// </summary>
internal static class EnumVocabulary
{
    private static string TypeName<T>() where T : struct, Enum => typeof(T).Name;

    /// <summary>The enum's values, in the order it declares them, are exactly <paramref name="values" />, spelled
    /// exactly <paramref name="names" />, each on its position's number with no number skipped or repeated, and the
    /// value nobody chose is <paramref name="unset" />.</summary>
    /// <typeparam name="T">The enum being pinned.</typeparam>
    public static void AssertWholeVocabulary<T>(T[] values, string[] names, T unset) where T : struct, Enum
    {
        ArgumentNullException.ThrowIfNull(values);
        ArgumentNullException.ThrowIfNull(names);

        AssertDeclared<T>(values, [.. Enumerable.Range(0, values.Length)], names);
        Assert.True(EqualityComparer<T>.Default.Equals(default, unset), $"{TypeName<T>()}: the unset value is {default(T)}, not {unset}.");
    }

    /// <summary>The value nobody chose is the first declared value - <see langword="default" /> and the value standing
    /// on 0 - the first and the last are defined, and every value just outside a vocabulary of <paramref name="count" />
    /// values is undefined, nameless and says the number it stands on: <c>-1</c>, <paramref name="count" />,
    /// <c>-2147483648</c> and <c>2147483647</c>.</summary>
    /// <typeparam name="T">The enum being pinned.</typeparam>
    public static void AssertUnsetIsFirstAndNothingOutsideIsDefined<T>(T first, T last, int count) where T : struct, Enum
    {
        Assert.True(EqualityComparer<T>.Default.Equals(default, first), $"{TypeName<T>()}: the unset value is {default(T)}, not {first}.");
        Assert.True(EqualityComparer<T>.Default.Equals(Of<T>(0), first), $"{TypeName<T>()}: the value standing on 0 is {Of<T>(0)}, not {first}.");
        Assert.True(Enum.IsDefined(first), $"{TypeName<T>()}: {first} is the first declared value yet is not defined.");
        Assert.True(Enum.IsDefined(last), $"{TypeName<T>()}: {last} is the last declared value yet is not defined.");

        var outside = OutsideOf<T>(count);
        var expected = new[] { "-1", count.ToString(System.Globalization.CultureInfo.InvariantCulture), "-2147483648", "2147483647" };

        foreach (var (value, text) in new[] { (outside.Below, expected[0]), (outside.Above, expected[1]), (outside.Lowest, expected[2]), (outside.Highest, expected[3]) })
        {
            Assert.False(Enum.IsDefined(value), $"{TypeName<T>()}: {value} lies outside the vocabulary yet is defined.");
            Assert.True(Enum.GetName(value) is null, $"{TypeName<T>()}: {value} lies outside the vocabulary yet is named '{Enum.GetName(value)}'.");
            Assert.True(value.ToString() == text, $"{TypeName<T>()}: {value} says '{value}', not its number {text}.");
        }
    }

    /// <summary>The value nobody chose is <see langword="default" />, the last value stands on the highest number of the
    /// vocabulary's <paramref name="count" /> values, and every value just outside it is undefined, nameless and says the
    /// number it stands on: <c>-1</c>, <paramref name="count" />, <c>-2147483648</c> and <c>2147483647</c>.</summary>
    /// <typeparam name="T">The enum being pinned.</typeparam>
    public static void AssertUnsetValueAndNothingOutside<T>(T unset, int count) where T : struct, Enum
    {
        Assert.True(EqualityComparer<T>.Default.Equals(default, unset), $"{TypeName<T>()}: the unset value is {default(T)}, not {unset}.");
        Assert.True(Enum.IsDefined(unset), $"{TypeName<T>()}: {unset} is the unset value yet is not defined.");
        var last = Enum.GetValues<T>().Max(Comparer<T>.Create((a, b) => Number<T>(a).CompareTo(Number<T>(b))));
        Assert.True(Enum.IsDefined(last), $"{TypeName<T>()}: {last} is the last declared value yet is not defined.");

        var outside = OutsideOf<T>(count);
        Assert.False(Enum.IsDefined(outside.Below), $"{TypeName<T>()}: {outside.Below} lies outside the vocabulary yet is defined.");
        Assert.False(Enum.IsDefined(outside.Above), $"{TypeName<T>()}: {outside.Above} lies outside the vocabulary yet is defined.");
        Assert.False(Enum.IsDefined(outside.Lowest), $"{TypeName<T>()}: {outside.Lowest} lies outside the vocabulary yet is defined.");
        Assert.False(Enum.IsDefined(outside.Highest), $"{TypeName<T>()}: {outside.Highest} lies outside the vocabulary yet is defined.");
        Assert.True(Enum.GetName(outside.Below) is null, $"{TypeName<T>()}: {outside.Below} lies outside the vocabulary yet is named '{Enum.GetName(outside.Below)}'.");
        Assert.True(Enum.GetName(outside.Above) is null, $"{TypeName<T>()}: {outside.Above} lies outside the vocabulary yet is named '{Enum.GetName(outside.Above)}'.");
        Assert.True(Enum.GetName(outside.Lowest) is null, $"{TypeName<T>()}: {outside.Lowest} lies outside the vocabulary yet is named '{Enum.GetName(outside.Lowest)}'.");
        Assert.True(Enum.GetName(outside.Highest) is null, $"{TypeName<T>()}: {outside.Highest} lies outside the vocabulary yet is named '{Enum.GetName(outside.Highest)}'.");
        Assert.True(outside.Below.ToString() == "-1", $"{TypeName<T>()}: {outside.Below} says '{outside.Below}', not its number -1.");
        Assert.True(outside.Above.ToString() == count.ToString(System.Globalization.CultureInfo.InvariantCulture), $"{TypeName<T>()}: {outside.Above} says '{outside.Above}', not its number {count.ToString(System.Globalization.CultureInfo.InvariantCulture)}.");
        Assert.True(outside.Lowest.ToString() == "-2147483648", $"{TypeName<T>()}: {outside.Lowest} says '{outside.Lowest}', not its number -2147483648.");
        Assert.True(outside.Highest.ToString() == "2147483647", $"{TypeName<T>()}: {outside.Highest} says '{outside.Highest}', not its number 2147483647.");
    }

    /// <summary>An <see cref="int" /> underneath, and a choice rather than a set: the enum wears no
    /// <see cref="FlagsAttribute" />.</summary>
    /// <typeparam name="T">The enum being pinned.</typeparam>
    public static void AssertUnderlyingTypeAndNotFlags<T>() where T : struct, Enum
    {
        Assert.True(typeof(int) == Enum.GetUnderlyingType(typeof(T)), $"{TypeName<T>()} stands on {Enum.GetUnderlyingType(typeof(T)).Name}, not Int32.");
        Assert.False(typeof(T).IsDefined(typeof(FlagsAttribute), false), $"{TypeName<T>()} is marked [Flags].");
    }

    /// <summary>Every value from <paramref name="first" /> to <paramref name="last" /> is defined, and nothing outside
    /// them is: neither one below the first, nor one above the last, nor either end of <see cref="int" />.</summary>
    /// <typeparam name="T">The enum being pinned.</typeparam>
    public static void AssertNothingOutsideTheVocabularyIsDefined<T>(T first, T last) where T : struct, Enum
    {
        for (var number = Number<T>(first); number <= Number<T>(last); number++)
        {
            Assert.True(Enum.IsDefined(Of<T>(number)), $"{TypeName<T>()}: {number} lies inside the vocabulary yet is not defined.");
        }

        foreach (var outside in Outside<T>(first, last))
        {
            Assert.False(Enum.IsDefined(Of<T>(outside)), $"{TypeName<T>()}: {outside} lies outside the vocabulary yet is defined.");
            Assert.True(Enum.GetName(Of<T>(outside)) is null, $"{TypeName<T>()}: {outside} lies outside the vocabulary yet is named '{Enum.GetName(Of<T>(outside))}'.");
        }
    }

    /// <summary>A value the enum does not name says the number it stands on - the ends of <see cref="int" /> as
    /// <c>-2147483648</c> and <c>2147483647</c> - and that number, as text, is read back as the same value: no name, no
    /// definition, and nothing lost on the way round.</summary>
    /// <typeparam name="T">The enum being pinned.</typeparam>
    public static void AssertSaysItsOwnNumberOutsideTheVocabulary<T>(T first, T last) where T : struct, Enum
    {
        AssertIntEndsSayTheirNumber<T>();
        AssertOutsideValuesSayTheirNumber<T>(first, last);
    }

    private static void AssertOutsideValuesSayTheirNumber<T>(T first, T last) where T : struct, Enum
    {
        foreach (var outside in Outside<T>(first, last))
        {
            var text = outside.ToString(System.Globalization.CultureInfo.InvariantCulture);
            Assert.True(Of<T>(outside).ToString() == text, $"{TypeName<T>()}: {outside} says '{Of<T>(outside)}', not its number.");
            Assert.True(Enum.TryParse<T>(text, out var read), $"{TypeName<T>()}: '{text}' is not read back.");
            Assert.True(Number<T>(read) == outside, $"{TypeName<T>()}: '{text}' is read back as {Number<T>(read)}.");
            Assert.False(Enum.IsDefined(read), $"{TypeName<T>()}: '{text}' is read back as a defined value.");
        }
    }

    private static void AssertIntEndsSayTheirNumber<T>() where T : struct, Enum
    {
        Assert.True(Of<T>(int.MinValue).ToString() == "-2147483648", $"{TypeName<T>()}: int.MinValue says '{Of<T>(int.MinValue)}'.");
        Assert.True(Of<T>(int.MaxValue).ToString() == "2147483647", $"{TypeName<T>()}: int.MaxValue says '{Of<T>(int.MaxValue)}'.");
    }

    // ----- the declaration, said once -----

    /// <summary>The declaration, said once: the names, the values and the numbers a file hands are the ones the enum
    /// declares - the whole vocabulary in its declared order, each value on its number, an <see cref="int" /> underneath
    /// and no set.</summary>
    /// <typeparam name="T">The enum being pinned.</typeparam>
    public static void AssertDeclared<T>(T[] inOrder, int[] numbers, string[] names) where T : struct, Enum
    {
        ArgumentNullException.ThrowIfNull(inOrder);
        ArgumentNullException.ThrowIfNull(numbers);
        ArgumentNullException.ThrowIfNull(names);

        Assert.True(Enum.GetValues<T>().Length == inOrder.Length && inOrder.Length == numbers.Length && numbers.Length == names.Length,
            $"{TypeName<T>()}: {Enum.GetValues<T>().Length} values are declared against {inOrder.Length} values, {numbers.Length} numbers and {names.Length} names handed.");
        Assert.True(Enum.GetNames<T>().SequenceEqual(names, StringComparer.Ordinal), $"{TypeName<T>()}: the declared names are [{string.Join(", ", Enum.GetNames<T>())}], not [{string.Join(", ", names)}].");
        Assert.True(Enum.GetValues<T>().SequenceEqual(inOrder), $"{TypeName<T>()}: the declared values are [{string.Join(", ", Enum.GetValues<T>())}], not [{string.Join(", ", inOrder)}].");

        for (var position = 0; position < inOrder.Length; position++)
        {
            Assert.True(Number<T>(inOrder[position]) == numbers[position], $"{TypeName<T>()}.{inOrder[position]} stands on {Number<T>(inOrder[position])}, not on its number {numbers[position]}.");
            Assert.True(inOrder[position].ToString() == names[position], $"{TypeName<T>()}.{inOrder[position]} says '{inOrder[position]}', not '{names[position]}'.");
        }

        AssertUnderlyingTypeAndNotFlags<T>();
    }

    // ----- a name, read as the enum reads it -----

    /// <summary>Each of <paramref name="names" /> is read back by the enum as the defined value it stands for - its own
    /// <see cref="Enum.Parse{T}"/> reading agreeing with the read, and the spaces a name is padded with the enum's own - and
    /// none of <paramref name="refusals" />, <see langword="null" /> among them allowed, is read at all, case forgiven or
    /// not.</summary>
    /// <typeparam name="T">The enum being pinned.</typeparam>
    public static void AssertTextOf<T>(string[] names, string[] refusals) where T : struct, Enum
    {
        ArgumentNullException.ThrowIfNull(names);
        ArgumentNullException.ThrowIfNull(refusals);

        foreach (var name in names)
        {
            Assert.True(Enum.TryParse<T>(name, out var value), $"{TypeName<T>()}: '{name}' is not read.");
            Assert.True(Enum.IsDefined(value), $"{TypeName<T>()}: '{name}' is read as {value}, which is not defined.");
            Assert.True(EqualityComparer<T>.Default.Equals(Enum.Parse<T>(name), value), $"{TypeName<T>()}: '{name}' is parsed as {Enum.Parse<T>(name)}, not read as {value}.");
            Assert.True(Enum.TryParse<T>(" " + name + " ", out var padded) && EqualityComparer<T>.Default.Equals(padded, value),
                $"{TypeName<T>()}: '{name}' padded by spaces is not read back as {value}.");
        }

        foreach (var refusal in refusals)
        {
            Assert.False(Enum.TryParse<T>(refusal, out var refused), $"{TypeName<T>()}: '{refusal}' is read, though it is a refusal.");
            Assert.True(EqualityComparer<T>.Default.Equals(refused, default), $"{TypeName<T>()}: '{refusal}' is refused leaving {refused}, not {default(T)}.");
            Assert.False(Enum.TryParse<T>(refusal, ignoreCase: false, out var caseSensitive), $"{TypeName<T>()}: '{refusal}' is read with no case forgiven, though it is a refusal.");
        }
    }

    // ----- the readings an enum's own file asserts its words against -----

    /// <summary>The names the enum declares, in the order it declares them.</summary>
    /// <typeparam name="T">The enum being read.</typeparam>
    public static string[] Names<T>() where T : struct, Enum => Enum.GetNames<T>();

    /// <summary>The numbers the enum's values stand on, in the order it declares them.</summary>
    /// <typeparam name="T">The enum being read.</typeparam>
    public static int[] Numbers<T>() where T : struct, Enum => [.. Enum.GetValues<T>().Select(v => Number<T>(v))];

    /// <summary>How many values the enum declares.</summary>
    /// <typeparam name="T">The enum being read.</typeparam>
    public static int Count<T>() where T : struct, Enum => Enum.GetValues<T>().Length;

    /// <summary>The integral type the enum stands on.</summary>
    /// <typeparam name="T">The enum being read.</typeparam>
    public static Type UnderlyingType<T>() where T : struct, Enum => Enum.GetUnderlyingType(typeof(T));

    /// <summary>Whether the enum wears <see cref="FlagsAttribute" /> - whether it is a set rather than a choice.</summary>
    /// <typeparam name="T">The enum being read.</typeparam>
    public static bool IsFlags<T>() where T : struct, Enum => typeof(T).IsDefined(typeof(FlagsAttribute), false);

    /// <summary>The value standing on <paramref name="number" />, named by the enum or not.</summary>
    /// <typeparam name="T">The enum being read.</typeparam>
    public static T Of<T>(int number) where T : struct, Enum => (T)Enum.ToObject(typeof(T), number);

    /// <summary>The four values just outside a vocabulary of <paramref name="count" /> values standing from 0: one
    /// below the first (<c>-1</c>), one above the last (<paramref name="count" />), and the two ends of
    /// <see cref="int" />.</summary>
    /// <typeparam name="T">The enum being read.</typeparam>
    public static Edges<T> OutsideOf<T>(int count) where T : struct, Enum => new(Of<T>(-1), Of<T>(count), Of<T>(int.MinValue), Of<T>(int.MaxValue));

    /// <summary>The public instance members the enum declares of its own - for an enum, the storage field the
    /// compiler gives it and nothing else.</summary>
    /// <typeparam name="T">The enum being read.</typeparam>
    public static System.Reflection.MemberInfo[] InstanceMembers<T>() where T : struct, Enum =>
        typeof(T).GetMembers(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly);

    /// <summary>The public static fields the enum declares - its values, as the literals the declaration writes, in
    /// the order it writes them.</summary>
    /// <typeparam name="T">The enum being read.</typeparam>
    public static System.Reflection.FieldInfo[] Literals<T>() where T : struct, Enum =>
        typeof(T).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.DeclaredOnly);

    /// <summary>The raw constant each of <see cref="Literals{T}"/> holds, unboxed as the <see cref="int" /> it must be:
    /// a literal of any other type throws rather than being widened into agreement.</summary>
    /// <typeparam name="T">The enum being read.</typeparam>
    public static int[] LiteralNumbers<T>() where T : struct, Enum => [.. Literals<T>().Select(literal => (int)literal.GetRawConstantValue()!)];

    /// <summary>The four values just outside a vocabulary, as <see cref="OutsideOf{T}" /> reads them.</summary>
    /// <typeparam name="T">The enum the edges stand on.</typeparam>
    /// <param name="Below">One below the first value: <c>-1</c>.</param>
    /// <param name="Above">One above the last value: the vocabulary's count.</param>
    /// <param name="Lowest">The bottom of <see cref="int" />.</param>
    /// <param name="Highest">The top of <see cref="int" />.</param>
    public readonly record struct Edges<T>(T Below, T Above, T Lowest, T Highest) where T : struct, Enum;

    private static IEnumerable<int> Outside<T>(T first, T last) where T : struct, Enum
    {
        if (Number<T>(first) > int.MinValue)
        {
            yield return Number<T>(first) - 1;
        }

        if (Number<T>(last) < int.MaxValue)
        {
            yield return Number<T>(last) + 1;
        }

        yield return int.MinValue;
        yield return int.MaxValue;
    }

    private static int Number<T>(T value) where T : struct, Enum => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);
}
