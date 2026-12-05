---
title: "Style Guide — UI"
category: "standards/style-guide"
tags: [standards, ui, css, design-system, overlay]
summary: "TEMPLATE: the project's visual design system — colour and spacing tokens, typography, layout grid, component usage rules and responsive breakpoints — for every UI change."
---

# Style Guide — UI

> Delete this banner. The generic UI rules (component structure, responsive patterns, accessibility basics) live in the active UI and UI-components modules (`stack.ui` = `{{stack.ui}}`, `stack.ui_components` = `{{stack.ui_components}}`). This file is the **project's design system**: what this product looks like. If `stack.ui` is `none`, delete this file and its row in `00_INDEX.md`.

## Purpose

<!-- FILL: One paragraph: who designs the UI, where the source of truth lives (design file, CSS variables, theme file), and the rule for agents ("never introduce a colour or spacing value that is not a token"). -->

## Core Concepts

### Tokens

<!-- FILL: The design tokens as they are named in code (CSS custom properties, theme variables). Only tokens; no raw values elsewhere. -->

| Token | Value | Use |
|---|---|---|
| `--color-primary` | | primary actions |
| `--space-2` | | default gap |

### Typography

<!-- FILL: Font families, the type scale, heading levels and where each is used. -->

| Level | Size / weight | Use |
|---|---|---|
| | | |

### Where styles live

<!-- FILL: Global stylesheet, theme file, scoped CSS conventions (`*.razor.css`), the order in which they load, and what may never be overridden. -->

## How It Works

### Layout

<!-- FILL: Page shell, navigation, grid, standard page anatomy (header, filters, grid, detail panel), and the components every page reuses. -->

### Component usage rules

<!-- FILL: For each component-library control the project uses heavily (grid, form, dialog, notification): the standard configuration, what is forbidden, and the wrapper component if one exists. -->

| Control | Standard usage | Do not |
|---|---|---|
| | | |

### Responsive breakpoints

<!-- FILL: Breakpoints and the device classes they map to; which screens must work on phone or tablet (link the users in what-is.md). -->

| Breakpoint | Width | Target |
|---|---|---|
| | | |

### States and feedback

<!-- FILL: Loading, empty, error, success and conflict states: what each looks like and which component shows it. -->

### Accessibility

<!-- FILL: Contrast target, focus handling, keyboard support, labels. -->

## Examples

<!-- FILL: Two or three real pages that follow the guide well, as paths. -->

## Trade-offs and Decisions

<!-- FILL: Design decisions with reasons (e.g. "dense grids over cards because planners compare many rows"). -->

## Related Files

- [[what-is]]
- [[gotchas]]
