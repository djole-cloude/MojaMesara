---
title: "UI Style Guide"
category: "standards/style-guide"
tags: [ui, design, css, ux, accessibility, copy, serbian]
summary: "MojaMesara's visual and UX rules: Serbian Latin UI copy, design tokens and components in app.css, page patterns, illustrations as hand-made SVG, and the accessibility and responsiveness checks every screen passes."
---

# UI Style Guide

## Purpose

How every screen of {{project.name}} looks, reads and behaves, so new features match the existing ones without inventing a style. The Blazor module ([[blazor-wasm]]) sets the component rules; this file sets the look, the copy and the UX bar.

## Core Concepts

### Language of the UI

- **All user-facing text is Serbian in Latin script**: page titles, headings, labels, buttons, hints, validation and error messages, empty states. Informal "ti" ("Pronađi mesaru", "Prijavi se").
- Code, identifiers, comments, commits and this knowledge base stay English (`agent.artifact_language`).
- Server messages a user can see (account errors, Identity password rules via `SerbianIdentityErrorDescriber`, DTO validation `ErrorMessage`) are Serbian too.

### Design tokens

All colors, fonts, radii, shadows and spacing are CSS custom properties on `:root` in `{{solution.projects.ui_host}}/wwwroot/css/app.css`. Never hard-code a color or size that a token covers.

| Token group | Values | Use |
|---|---|---|
| Brand | `--color-brand` #9b2335, `--color-brand-strong`, `--color-brand-soft` | primary actions, links, active nav, accents |
| Accent | `--color-accent` #c8963e (brass), `--color-accent-soft` | badges, highlights, ratings |
| Neutrals | `--color-bg` cream, `--color-surface`, `--color-surface-alt`, `--color-text`, `--color-text-muted`, `--color-border` | page, cards, text |
| State | `--color-success`, `--color-danger`, `--color-danger-soft`, `--color-focus` | feedback, focus rings |
| Type | `--font-display` (serif, headings), `--font-body` (system UI) | no web fonts: nothing loads from a third party |
| Space | `--space-1` … `--space-8` | margins, gaps, padding |
| Shape | `--radius-sm/md/lg`, `--shadow-sm/md/lg` | cards, inputs, buttons |

### Components (classes in app.css)

| Class | What it is |
|---|---|
| `container`, `section`, `section-alt`, `section-header`, `eyebrow`, `lead`, `muted` | page structure and typography |
| `grid grid-2/3/4` | responsive card grids (1 column on phones) |
| `btn` + `btn-primary` / `btn-secondary` / `btn-ghost`, `btn-lg`, `btn-block` | every button and button-like link |
| `card`, `card-body`, `card-interactive` | content cards; interactive ones lift on hover |
| `badge`, `badge-brand` | small labels (city, status, "Primer prikaza") |
| `form`, `form-field`, `form-label`, `form-hint`, `choice-group` + `choice` | forms; radio choices as selectable cards |
| `alert alert-error` | inline error with `role="alert"` |
| `spinner` | busy state inside a button |
| `auth-page`, `auth-card`, `auth-form`, `auth-aside` | sign-in and registration layout |
| `state-page` | not found, not authorized, empty states |

Feature-specific layout goes in the component's `.razor.css`; anything a second feature would reuse moves to `app.css`.

## How It Works

### Page patterns

- **Header**: logo, primary nav, account area; collapses into a menu button below 56rem, the menu closes on navigation.
- **Every page** has one `h1` (focused on navigation), a `PageTitle` of the form "<Stranica> - MojaMesara", and base-relative links only.
- **Forms**: label above input, hint under it, validation message under the hint; the submit button shows a spinner and is disabled while busy; errors appear in an `alert` above the button; failed saves stay on the page.
- **Demo content** (sample shops on the home page) carries a visible "Primer prikaza" badge until real data replaces it.

### Illustrations

All images are hand-made SVG in `{{solution.projects.ui}}/wwwroot/images/` (served as `_content/MojaMesara.UI/images/...`), drawn in the brand palette. No stock photos, no images copied from the web. Decorative images use `alt=""`; meaningful ones get a Serbian `alt`.

### UX checklist for every new screen

- Works at 360px width without horizontal scroll; tap targets at least 44px high.
- Keyboard: every action reachable by Tab, visible focus ring, skip link to content.
- Every async action has a busy state, a success path and a readable Serbian error.
- Empty states say what to do next, with a button.
- Color is never the only signal (icons or text next to it); text contrast at least 4.5:1.
- `prefers-reduced-motion` is respected (app.css disables animations).

## Trade-offs and Decisions

- **No component library** (`stack.ui_components: none`): a small own design system keeps the bundle light and the look specific to the product.
- **System fonts** over web fonts: no third-party request, fast first paint; the serif display stack gives the artisan feel.
- **Cream background, deep red brand**: reads as a butcher shop without looking like a supermarket chain.

## Related Files

- [[blazor-wasm]]
- [[what-is]]
- [[authentication]]
- [[build-and-run]]
