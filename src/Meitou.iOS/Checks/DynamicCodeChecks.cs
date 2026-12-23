using System.Linq.Expressions;
using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Meitou.Ios.Checks;

/// <summary>
/// Checks for code made at run time, which replication needs (WireCodecBuilder, CommandWire) and iOS allows no JIT for.
/// </summary>
internal static class DynamicCodeChecks
{
    /// <summary>
    /// Calls averaged for a time per call.
    /// </summary>
    private const int Calls = 100_000;

    /// <summary>
    /// A record like those the replication codecs read and make.
    /// </summary>
    private readonly record struct Sample(int Number, float Ratio, Vector3 Place);

    /// <summary>
    /// A struct used as a type argument nowhere else, so that no precompiled code for it can hide a failure.
    /// </summary>
    private readonly record struct OnlyHere(long First, double Second, byte Third);

    /// <summary>
    /// Compiles and runs an expression tree that reads a struct's members and makes a new one.
    /// </summary>
    public static void ExpressionTree(CheckLog log)
    {
        Sample input = new(41, 1.5f, new Vector3(1, 2, 3));
        Sample output = default;
        Expression<Func<Sample, Sample>> tree = ChangeTree();
        Func<Sample, Sample> compiled = Change;
        Func<Sample, Sample> plain = Change;

        log.Write("  first compile " + Timing.Once(() => compiled = tree.Compile()));
        log.Write("  compiled to " + (compiled.Target is Closure ? "IL" : "the expression library's interpreter (" + compiled.Target?.GetType() + ")"));
        log.Write("  first call " + Timing.Once(() => output = compiled(input)));
        EngineChecks.Require(output == Change(input), "The compiled tree gave " + output + ".");

        log.Write("  second compile " + Timing.Once(() => ChangeTree().Compile()));
        log.Write("  per call, tree " + Timing.Average(Calls, () => output = compiled(input)));
        log.Write("  per call, plain C# " + Timing.Average(Calls, () => output = plain(input)));
    }

    /// <summary>
    /// Calls a generic method through reflection with a type argument known only at run time.
    /// </summary>
    public static void GenericMethod(CheckLog log)
    {
        MethodInfo open = typeof(DynamicCodeChecks).GetMethod(nameof(Describe), BindingFlags.NonPublic | BindingFlags.Static)!;
        object value = new OnlyHere(1, 2.5, 3);
        object? result = null;
        MethodInfo? closed = null;

        log.Write("  make " + Timing.Once(() => closed = open.MakeGenericMethod(value.GetType())));
        log.Write("  first call " + Timing.Once(() => result = closed!.Invoke(null, [value])));
        EngineChecks.Require(result is "OnlyHere 2 True", "The generic method gave " + result + ".");

        log.Write("  per call " + Timing.Average(Calls / 10, () => closed!.Invoke(null, [value])));
    }

    /// <summary>
    /// <see cref="Change"/> as an expression tree.
    /// </summary>
    private static Expression<Func<Sample, Sample>> ChangeTree()
    {
        Type type = typeof(Sample);
        ParameterExpression sample = Expression.Parameter(type, "sample");
        MemberExpression number = Expression.Property(sample, type.GetProperty(nameof(Sample.Number))!);
        MemberExpression ratio = Expression.Property(sample, type.GetProperty(nameof(Sample.Ratio))!);
        MemberExpression place = Expression.Property(sample, type.GetProperty(nameof(Sample.Place))!);
        ConstructorInfo constructor = type.GetConstructor([typeof(int), typeof(float), typeof(Vector3)])!;

        NewExpression made = Expression.New(
            constructor, Expression.Add(number, Expression.Constant(1)), Expression.Multiply(ratio, Expression.Constant(2f)), place);
        return Expression.Lambda<Func<Sample, Sample>>(made, sample);
    }

    /// <summary>
    /// What the tree does, in plain C#: the result it must give and the time to compare it with.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Sample Change(Sample sample) => new(sample.Number + 1, sample.Ratio * 2f, sample.Place);

    /// <summary>
    /// Uses <typeparamref name="T"/> as a value, in an array and in a comparison.
    /// </summary>
    private static string Describe<T>(T value) where T : struct
    {
        T[] pair = [value, value];
        return typeof(T).Name + " " + pair.Length + " " + EqualityComparer<T>.Default.Equals(pair[0], pair[1]);
    }
}
