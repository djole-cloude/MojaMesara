---
title: "NuGet — Central Package Management"
category: "tools/nuget"
tags: [tools, nuget, packages, dependencies, cpm, supply-chain]
summary: "How package versions are managed with Central Package Management (one Directory.Packages.props), the two-step add workflow, the stable-only rule, how deliberate pins and forbidden packages are recorded, and the checklist for adding a dependency."
---

# NuGet — Central Package Management

## Purpose

Every package in the solution is versioned in one file and added through one workflow, so upgrades are a single-line change and nobody re-introduces a package that was deliberately excluded. The project's vetted list (packages in use, deliberate pins with reasons, approved-when-needed packages) lives in the overlay `{{kb.project_dir}}/09_TOOLS/nuget-packages.md`. Packages excluded by the stack choice are listed in `{{stack.forbidden_packages}}`.

## Core Concepts

### Central Package Management (CPM)

`{{solution.paths.central_packages}}` sets:

```xml
<PropertyGroup>
  <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
  <CentralPackageTransitivePinningEnabled>true</CentralPackageTransitivePinningEnabled>
</PropertyGroup>
```

- **Versions live only in `{{solution.paths.central_packages}}`**, as `<PackageVersion Include="Name" Version="x.y.z" />`.
- **`.csproj` files carry version-less references:** `<PackageReference Include="Name" />`. Never a `Version` attribute.
- **Transitive pinning** means a `PackageVersion` entry also pins that package when it arrives transitively. Raising a transitive floor above a pinned version gives `NU1109`; move related packages together.
- **Do not run plain `dotnet add package`.** It writes a `Version` attribute into the csproj, which conflicts with CPM (`NU1008`).

### Stable only

Only stable (non-prerelease) packages are permitted. Never add `-alpha`, `-beta`, `-preview` or `-rc` versions. If a package exists only as a prerelease, find a stable alternative or avoid the dependency. A sanctioned exception is recorded in the overlay with its reason and its exit condition ("replace with stable x.y when it ships").

### Deliberate pins

A version held below latest on purpose carries an **XML comment in `{{solution.paths.central_packages}}`** with the reason, and a row in the overlay's pins table. Typical reasons:

| Reason | Example of what the comment says |
|---|---|
| Runtime or OS compatibility | "Held at 2.x: 3.x needs a graphics API the production host does not have." |
| Security floor | "First patched release for a CVE; do not move to the next major: it breaks a source generator." |
| Ecosystem alignment | "Newer version raises Microsoft.Extensions.* floors above the line this solution pins." |
| Data or schema compatibility | "Matches the migration schema; upgrade only after a full migration regression on a copy of production data." |

Never "helpfully" upgrade a pinned package in an unrelated change.

## How It Works

### Adding a package — two steps

1. If the package is new to the repo, add `<PackageVersion Include="Name" Version="x.y.z" />` to `{{solution.paths.central_packages}}` (latest stable, unless a pin applies).
2. Add a version-less `<PackageReference Include="Name" />` to the consuming `.csproj`.

If the package is already in the central file, only step 2 is needed.

### Checklist before adding a dependency

1. Check `{{stack.forbidden_packages}}` and the overlay's do-not-use list.
2. Check it is not already present transitively: `dotnet list package --include-transitive`.
3. Add it to the right project only. Not to `{{solution.projects.domain}}`; not to `{{solution.projects.application}}` unless it has no infrastructure concerns ([[layer-boundaries]]).
4. Follow the two-step CPM workflow above.
5. Confirm a stable release exists on nuget.org.
6. On a shared project, confirm it brings no forbidden transitive dependency (for example an ORM into Application).
7. Check the license fits the project, and whether a private feed or license key is needed (record that in the overlay and in `NuGet.Config`, never a real credential in the repo).
8. Record it in the overlay list with its project(s) and purpose.

### Upgrading

- Upgrade related families together (all `Microsoft.Extensions.*` of one release line, a library and its analyzers).
- After a UI package bump, clean `bin`/`obj` of the WASM projects (see [[gotchas]]).
- Run the full PR gate; for persistence or migration packages, also the database suites.

## Examples

```xml
<!-- {{solution.paths.central_packages}} -->
<ItemGroup>
  <PackageVersion Include="Microsoft.Extensions.Http.Resilience" Version="10.0.0" />
  <!-- Pinned: first patched release for the advisory; 3.x breaks the OpenAPI XML-comment generator. -->
  <PackageVersion Include="Example.OpenApi.Library" Version="2.7.5" />
</ItemGroup>
```

```xml
<!-- Acme.Infrastructure.HttpClients.csproj (Acme stands for {{solution.root_namespace}}) -->
<ItemGroup>
  <PackageReference Include="Microsoft.Extensions.Http.Resilience" />
</ItemGroup>
```

Typical do-not-use rows a project records in its overlay, each with the replacement:

| Package | Reason | Use instead |
|---|---|---|
| A second CQRS or mediator library | One dispatch model | The library of the `{{stack.cqrs}}` module |
| A reflection mapping library | Mapping is hand-written | [[mapping]] |
| An in-memory ORM provider for tests | Masks real database behaviour | [[testcontainers]] |
| A second mocking or assertion library | One test stack | The `{{stack.tests}}` module |

## Trade-offs and Decisions

- **One version file.** Upgrades and security patches are one-line, reviewable changes; drift between projects is impossible.
- **Transitive pinning on.** It catches vulnerable or mismatched transitive versions at restore time, at the cost of occasionally having to move a family together.
- **The do-not-use list matters as much as the approved list.** It stops a well-meaning agent from re-adding a package that was removed on purpose.

## Related Files

- [[layer-boundaries]]
- [[testcontainers]]
- [[gotchas]]
- [[conventions]]
