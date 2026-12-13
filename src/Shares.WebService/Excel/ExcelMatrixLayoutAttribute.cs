using System;

namespace Shares.WebService.Excel;

/// <summary>How the tickers of a returned <see cref="Shares.Domain.Entities.Matrix"/> are laid out in the sheet.</summary>
public enum MatrixLayout
{
    /// <summary>One ticker per row (matrices built with Matrix.AddRow). The default.</summary>
    TickersAreRows,

    /// <summary>One ticker per column (matrices built with Matrix.AddColumn).</summary>
    TickersAreColumns
}

/// <summary>
/// Tells the Excel export how an endpoint's matrix is laid out. Endpoints without it get
/// <see cref="MatrixLayout.TickersAreRows"/>. Keeps this presentation detail out of the domain.
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public sealed class ExcelMatrixLayoutAttribute(MatrixLayout layout) : Attribute
{
    public MatrixLayout Layout { get; } = layout;
}
