using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BindableGenerators
{
    [Generator]
    public class BindablePropertyGenerator : IIncrementalGenerator
    {
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            var properties = context.SyntaxProvider
                .CreateSyntaxProvider(
                    predicate: static (node, _) => node is PropertyDeclarationSyntax p && p.AttributeLists.Count > 0,
                    transform: static (ctx, _) => GetPropertyModel(ctx))
                .Where(static p => p is not null);

            context.RegisterSourceOutput(properties, Generate);
        }

        private static PropertyModel? GetPropertyModel(GeneratorSyntaxContext context)
        {
            var prop = (PropertyDeclarationSyntax)context.Node;
            var symbol = context.SemanticModel.GetDeclaredSymbol(prop) as IPropertySymbol;

            if (symbol == null)
                return null;

            string? initializer = null;
            string? onChanged = null;

            if (prop.Initializer?.Value != null)
            {
                initializer = prop.Initializer.Value.ToString();
            }
           
            foreach (var attr in symbol.GetAttributes())
            {
                if (attr.AttributeClass?.Name == "BindablePropertyAttribute")
                {
                    onChanged = attr.NamedArguments
                        .FirstOrDefault(a => a.Key == "OnChanged")
                        .Value.Value as string;
                }
            }

            return new PropertyModel(
                symbol,
                onChanged,
                initializer
            );

            return null;
        }

        private static string ResolveOnChanged(PropertyModel model)
        {
            if (!string.IsNullOrWhiteSpace(model.OnChangedOverride))
                return model.OnChangedOverride;

            return $"On{model.Symbol.Name}Changed";
        }

        private static bool MethodExists(IPropertySymbol property, string methodName)
        {
            var containingType = property.ContainingType;

            return containingType
                .GetMembers()
                .OfType<IMethodSymbol>()
                .Any(m =>
                    m.Name == methodName &&
                    m.Parameters.Length == 2);
        }

        private static bool ShouldGenerateCallback(PropertyModel model, string methodName)
        {
            return MethodExists(model.Symbol, methodName);
        }

        private static void Generate(SourceProductionContext context, PropertyModel model)
        {
            var name = model.Symbol.Name;
            var type = model.Symbol.Type.ToDisplayString();
            var className = model.Symbol.ContainingType.Name;

            var onChangedMethod = ResolveOnChanged(model);
            var methodExists = MethodExists(model.Symbol,onChangedMethod);
            if (!methodExists) onChangedMethod = null;

            var source = $@"
                using Microsoft.Maui.Controls;

                namespace {model.Symbol.ContainingNamespace}
                {{
                    partial class {className}
                    {{
                        public static readonly BindableProperty {name}Property =
                            BindableProperty.Create(
                                nameof({name}),
                                typeof({type}),
                                typeof({className}),
                                {(model.InitializerExpression ?? "default")}
                                {", onPropertyChanged: "+ onChangedMethod});

                        public {type} {name}
                        {{
                            get => ({type})GetValue({name}Property);
                            set => SetValue({name}Property, value);
                        }}

                        private static void {name}PropertyChanged(BindableObject bindable, object oldValue, object newValue)
                        {{
                            if (bindable is {className} control)
                            {{
                                control.{onChangedMethod}(
                                    ({type})oldValue,
                                    ({type})newValue);
                            }}
                        }}
                    }}
                }}
                ";

            context.AddSource($"{className}.{name}.g.cs", source);
        }
    }
}
