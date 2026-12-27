namespace Meitou.Ios.Bench;

/// <summary>
/// How hot iOS says the phone is, with the numbers of its own NSProcessInfoThermalState. An app gets no temperature in degrees.
/// </summary>
internal enum HeatLevel
{
    /// <summary>
    /// Within normal limits.
    /// </summary>
    Nominal,

    /// <summary>
    /// Slightly raised.
    /// </summary>
    Fair,

    /// <summary>
    /// High.
    /// </summary>
    Serious,

    /// <summary>
    /// So high that iOS slows the phone down much.
    /// </summary>
    Critical,
}
