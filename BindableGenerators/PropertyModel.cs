using Microsoft.CodeAnalysis;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BindableGenerators
{
    public record PropertyModel(
        IPropertySymbol Symbol,
        string? OnChangedOverride,
        string? InitializerExpression
    );
}
