---
title: "Source Generators & Roslyn"
category: "code-review"
tags: [code-review, source-generators, roslyn, analyzers, aot]
summary: "How compile-time source generators and Roslyn analyzers work, which built-in generators to prefer, how to write an incremental generator, and how to vet community generators against the project stack."
---

# Source Generators & Roslyn

> **Project context.** Rules here are generic. Active stack modules (`project.yaml → stack`), project invariants and `overrides:` take precedence.

## Purpose

Background reading for reviewing generated code, analyzers and AOT-related changes. Built-in generators (System.Text.Json, `[GeneratedRegex]`, `[LoggerMessage]`) are safe defaults in any project. Community generators that replace a stack choice (a mapping generator, a mediator generator) are allowed only when `project.yaml` selects them: mapping follows the `{{stack.mapping}}` module (e.g. [[hand-written]]), CQRS follows `{{stack.cqrs}}` (e.g. [[foreach-conduit]]), and nothing in `{{stack.forbidden_packages}}` may be introduced. Adding a generator package is an architect decision.

## How It Works

### What Source Generators Are
Compile-time code generation. Runs as part of `dotnet build`. No runtime reflection.
The compiler feeds your generator the syntax tree, you emit C# code back.

### Built-In Source Generators (Use These First)

#### System.Text.Json
```csharp
[JsonSerializable(typeof(OrderDto))]
[JsonSerializable(typeof(List<OrderDto>))]
[JsonSerializable(typeof(PagedResponse<OrderDto>))]
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
public partial class AppJsonContext : JsonSerializerContext { }

// Usage
var json = JsonSerializer.Serialize(order, AppJsonContext.Default.OrderDto);
var order = JsonSerializer.Deserialize(json, AppJsonContext.Default.OrderDto);

// Benefits: No reflection, AOT-compatible, faster startup, smaller binary
```

#### Logging
```csharp
public static partial class LogMessages
{
    [LoggerMessage(Level = LogLevel.Information,
        Message = "Processing order {OrderId} for customer {CustomerId}")]
    public static partial void OrderProcessing(
        this ILogger logger, Guid orderId, Guid customerId);

    [LoggerMessage(Level = LogLevel.Error,
        Message = "Order {OrderId} failed: {Reason}")]
    public static partial void OrderFailed(
        this ILogger logger, Guid orderId, string reason, Exception ex);
}

// Usage: logger.OrderProcessing(order.Id, order.CustomerId);
// Benefits: Zero-allocation when log level disabled, structured params
```

#### Regex
```csharp
[GeneratedRegex(@"^[\w\.-]+@[\w\.-]+\.\w{2,}$", RegexOptions.IgnoreCase)]
private static partial Regex EmailRegex();

// Usage
bool isValid = EmailRegex().IsMatch(email);
// Benefits: Compiled at build time, faster than RegexOptions.Compiled
```

#### DI Registration (keyed, .NET 8)
```csharp
// AutoRegister-style with [RegisterScoped], etc. (community generators)
// Or Microsoft.Extensions.DependencyInjection.AutoRegistration
```

### Writing Custom Source Generators

#### Incremental Generator (Preferred - .NET 6+)
```csharp
[Generator]
public class AutoDtoGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        // 1. Filter: Find types with [AutoDto] attribute
        var classDeclarations = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                "MyLib.AutoDtoAttribute",
                predicate: static (node, _) => node is ClassDeclarationSyntax,
                transform: static (ctx, _) => GetDtoInfo(ctx))
            .Where(static info => info is not null);

        // 2. Generate: Emit source for each match
        context.RegisterSourceOutput(classDeclarations, static (spc, info) =>
        {
            var source = GenerateDtoSource(info!);
            spc.AddSource($"{info!.ClassName}Dto.g.cs", SourceText.From(source, Encoding.UTF8));
        });
    }
}
```

#### Project Setup for Source Generators
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>netstandard2.0</TargetFramework>
    <EnforceExtendedAnalyzerRules>true</EnforceExtendedAnalyzerRules>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.CodeAnalysis.Analyzers" Version="3.3.4" PrivateAssets="all" />
    <PackageReference Include="Microsoft.CodeAnalysis.CSharp" Version="4.8.0" PrivateAssets="all" />
  </ItemGroup>
</Project>

<!-- Consumer project reference -->
<ItemGroup>
  <ProjectReference Include="..\MyGenerator\MyGenerator.csproj"
    OutputItemType="Analyzer" ReferenceOutputAssembly="false" />
</ItemGroup>
```

### Roslyn Analyzers (Custom Code Rules)

#### Basic Analyzer
```csharp
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class NoPublicSetterAnalyzer : DiagnosticAnalyzer
{
    public static readonly DiagnosticDescriptor Rule = new(
        id: "DOMAIN001",
        title: "Domain entity should not have public setters",
        messageFormat: "Property '{0}' on entity '{1}' should not have a public setter",
        category: "Design",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Rule];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(AnalyzeProperty, SymbolKind.Property);
    }

    private static void AnalyzeProperty(SymbolAnalysisContext context)
    {
        var property = (IPropertySymbol)context.Symbol;
        if (property.SetMethod?.DeclaredAccessibility == Accessibility.Public
            && InheritsFromEntity(property.ContainingType))
        {
            context.ReportDiagnostic(Diagnostic.Create(Rule,
                property.Locations[0], property.Name, property.ContainingType.Name));
        }
    }
}
```

#### Code Fix Provider
```csharp
[ExportCodeFixProvider(LanguageNames.CSharp)]
public class NoPublicSetterCodeFix : CodeFixProvider
{
    public override ImmutableArray<string> FixableDiagnosticIds => ["DOMAIN001"];

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var diagnostic = context.Diagnostics[0];
        context.RegisterCodeFix(
            CodeAction.Create("Make setter private",
                c => MakeSetterPrivateAsync(context.Document, diagnostic, c),
                equivalenceKey: "MakeSetterPrivate"),
            diagnostic);
    }
}
```

### Popular Community Source Generators
| Generator | Purpose | NuGet |
|-----------|---------|-------|
| **Mapperly** | Object mapping (replaces AutoMapper) | Riok.Mapperly |
| **Refit** | HTTP client from interface | Refit |
| **StronglyTypedId** | Strongly-typed ID generation | StronglyTypedId |
| **Dunet** | Discriminated unions | Dunet |
| **Generator.Equals** | Equality generation | Generator.Equals |
| **Immediate.Handlers** | MediatR alternative (source-gen) | Immediate.Handlers |

Check each row against `stack:` before suggesting it: a generator that duplicates an active module's job (mapping, HTTP clients, CQRS dispatch) is a stack change, not a refactoring.

#### Mapperly Example (Replaces AutoMapper Without Reflection)

Applies only when `stack.mapping` selects a generator-based mapper; with hand-written mapping this is reference material.
```csharp
[Mapper]
public partial class OrderMapper
{
    public partial OrderDto ToDto(Order order);
    public partial IQueryable<OrderDto> ProjectToDto(IQueryable<Order> query);
}
// Generates mapping code at compile time. Zero runtime overhead.
// ProjectToDto generates Expression<Func<>> for EF Core projections!
```

### Interceptors (C# 12 Preview)
```csharp
// Source generators can intercept existing method calls!
// Replace a method call at a specific file+line+column with generated code
[InterceptsLocation(@"Program.cs", line: 10, column: 5)]
public static void InterceptedMethod(this IServiceCollection services)
{
    // Replace DI registration with compile-time generated version
}
// Currently experimental. Watch for .NET 10 stabilization.
```

## Related Files

- [[serialization]] — System.Text.Json source-generation contexts in practice.
- [[mapping]] — the core mapping rules; [[hand-written]] when that module is active.
- [[dotnet-ecosystem]] — the chosen library per concern and its alternatives.
- [[nuget-central-packages]] — how a new package is added and pinned.
- [[csharp-patterns]] — idioms generators commonly emit.
