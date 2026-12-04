---
name: ERP-demo
description: A precise workshop operations desk with calm dense tables and persistent themes.
colors:
  light-canvas: "#f3f5f8"
  light-surface: "#ffffff"
  light-rail: "#edf1f6"
  light-ink: "#202d40"
  light-muted: "#56657a"
  light-line: "#d5dde7"
  light-hover: "#e9eef5"
  light-accent: "#2458b8"
  light-accent-hover: "#19458f"
  light-accent-soft: "#e2ebfc"
  light-success-ink: "#19623e"
  light-success-soft: "#e6f3eb"
  light-warning-ink: "#795009"
  light-warning-soft: "#fff2d6"
  light-danger-ink: "#a12635"
  light-danger-soft: "#fce9eb"
  light-neutral-ink: "#4b5b70"
  light-neutral-soft: "#e9eef4"
  light-focus: "#2458b8"
  dark-canvas: "#121923"
  dark-surface: "#1a2432"
  dark-rail: "#161f2b"
  dark-ink: "#e5ebf4"
  dark-muted: "#a4b2c6"
  dark-line: "#354357"
  dark-hover: "#253347"
  dark-accent: "#9abaff"
  dark-accent-hover: "#c3d5ff"
  dark-accent-soft: "#243b60"
  dark-success-ink: "#91dcaf"
  dark-success-soft: "#203d30"
  dark-warning-ink: "#f4cf83"
  dark-warning-soft: "#43351e"
  dark-danger-ink: "#ffadb7"
  dark-danger-soft: "#472a33"
  dark-neutral-ink: "#bdc9dc"
  dark-neutral-soft: "#2c394d"
  dark-focus: "#9abaff"
  light-primary-active: "#153c7e"
  dark-primary-active: "#b0c9ff"
  dark-primary-text: "#12213a"
  success-hover: "#124e30"
  danger-hover: "#851b29"
typography:
  display: {fontFamily: '"Segoe UI", -apple-system, BlinkMacSystemFont, "Helvetica Neue", Arial, sans-serif', fontSize: "2.25rem", fontWeight: 650, lineHeight: 1.1, letterSpacing: "-.03em"}
  headline: {fontFamily: '"Segoe UI", -apple-system, BlinkMacSystemFont, "Helvetica Neue", Arial, sans-serif', fontSize: "1.75rem", fontWeight: 650, lineHeight: 1.25, letterSpacing: "-.025em"}
  title: {fontFamily: '"Segoe UI", -apple-system, BlinkMacSystemFont, "Helvetica Neue", Arial, sans-serif', fontSize: "1.1875rem", fontWeight: 650, lineHeight: 1.35, letterSpacing: "-.015em"}
  body: {fontFamily: '"Segoe UI", -apple-system, BlinkMacSystemFont, "Helvetica Neue", Arial, sans-serif', fontSize: ".9375rem", fontWeight: 400, lineHeight: 1.5}
  label: {fontFamily: '"Segoe UI", -apple-system, BlinkMacSystemFont, "Helvetica Neue", Arial, sans-serif', fontSize: ".8125rem", fontWeight: 600, lineHeight: 1.5}
rounded: {control: "6px", navigation: "7px", alert: "8px", panel: "12px", pill: "50rem"}
spacing: {xs: "4px", sm: "8px", compact: "12px", md: "16px", comfortable: "20px", lg: "24px", heading: "28px", xl: "32px"}
components:
  button-primary: {backgroundColor: "{colors.light-accent}", textColor: "{colors.light-surface}", rounded: "{rounded.control}", padding: ".5rem .875rem"}
  button-primary-dark: {backgroundColor: "{colors.dark-accent}", textColor: "{colors.dark-primary-text}", rounded: "{rounded.control}", padding: ".5rem .875rem"}
  card: {backgroundColor: "{colors.light-surface}", textColor: "{colors.light-ink}", rounded: "{rounded.panel}", padding: "24px"}
---

# Design System: ERP-demo

## Overview

**Creative North Star: "A precise workshop operations desk"**
A compact Turkish furniture workshop ERP: grouped navigation, visible stock risk, tabular quantities and familiar controls. Cool slate surfaces and one blue action accent keep dense information calm. This records the shipped code-led Operate direction.
**Key Characteristics:**

- Dense, calm operational tables.
- Flat bordered panels and original line icons.
- Complete light and dark themes with visible keyboard focus.

## Colors

### Primary

Blue accent identifies actions, links, current navigation and informational status; its soft partner supplies selected fills. Frontmatter names carry theme prefixes and match `site.css`; focus uses the theme accent.
### Neutral

Canvas, surface and rail establish three quiet layers; ink, muted, line and hover support reading and interaction. Success green, warning amber, danger red and neutral status each pair explicit ink with a soft background. Primary button text is white in light mode and dark navy in dark mode; filled success/danger actions retain their dark fills in both modes.
**The Status Language Rule.** Pair semantic color with explicit Turkish state or risk text.

## Typography

Use the frontmatter system Segoe UI workhorse stack throughout; no downloaded fonts or separate display face. Root size is 16px. Display is reserved for KPI quantities; headline is the page title, title is the section heading, body is ordinary copy, and label is form text. Buttons/navigation use .875rem; tables use .8125rem; table heads, small buttons and badges use .75rem. Small-screen headlines reduce to 1.5rem. Quantities use tabular numerals; explanatory main paragraphs stop at 75ch.

## Layout

Desktop uses a fixed 248px left rail from 992px and a centered main area capped at 1600px; workspace padding is 36px 32px 56px. Below 992px, use a sticky mobile bar and offcanvas rail, workspace 24px 20px 40px; below 576px use 16px horizontal padding. Header title and actions wrap together above filters and tables. KPI columns progress 3/2/1 with 16px gaps. Forms cap at 720px where applicable. Panels use 24px padding, reducing to 20px on small screens; table cells use 12px 14px. Wide mobile tables retain a 640px minimum within keyboard-focusable horizontal scroll regions.

## Elevation & Depth

Panels and cards have no shadow. Tonal layers and one-pixel borders establish hierarchy; warning/danger KPI borders and table rows expose risk. Navigation and switch state transitions use 150ms ease-out. Reduced motion reduces transition and animation duration to .01ms.

## Shapes

Use the frontmatter panel, control, navigation, alert and pill radii. Borders are restrained; empty states use a dashed border. Keep pill silhouettes for statuses and conventional rounded rectangles for actions and fields.

## Components

- **Buttons:** compact semibold primary, outline primary/secondary/danger and filled success/danger variants. Normal padding .5rem .875rem; small .3rem .5rem. Hover/active use palette partners; disabled opacity .5. Mobile minimum heights are 40px normal and 32px small.
- **Inputs:** labeled, minimum 40px high, surface fill and line border; focus shifts the border to accent. Validation uses danger ink/border and soft fill; disabled fields use rail/muted.
- **Focus:** shared 2px theme focus outline with 3px offset and no focus shadow; preserve the skip link and scroll-region focusability.
- **Navigation:** grouped muted links, 42px minimum height, 9px 12px padding; hover uses hover/ink, current page uses accent-soft/accent and weight 650 with aria-current. The persistent theme switch starts from the system preference, stores explicit choice in localStorage `erp-theme`, and synchronizes system/storage changes.
- **Tables:** sticky muted headers on rail, subtle row rules, hover fill, right-aligned numbers, captions and explicit empty rows. Warning/danger row tones keep their semantic colors on hover.
- **Status pills:** .4em .7em padding, weight 600 and line-height 1.3. Work orders map in-progress to warning, completed to success, cancelled to neutral and planned to info; sales map production to warning, shipped to success and other states to info.
- **Cards/details:** bordered surface panels; KPI values link to relevant workflows, with warning/danger emphasis for critical stock and overdue orders. Detail labels are muted and values preserve numeric alignment. Alerts use matching semantic ink, fill and border.
- **Icons:** original SVG sprite `wwwroot/img/icons.svg`; 24x24 grid, 1.75 stroke, round caps/joins, no fill, currentColor. Render at 20px normally, 17px in buttons, 30px for the brand; decorative icons are aria-hidden. Complete symbol list: logo, dashboard, materials, bom, customers, sales-orders, work-orders, stock, reports, integration, api, sun, moon, menu, add, edit, delete, details, download, upload, check, ship, cancel, warning, filter.
- **Runtime:** bundled Bootstrap 5.3.8 and jQuery support Razor components; no runtime CDN dependency.

## Do's and Don'ts

- **Do** reuse semantic theme tokens, explicit Turkish status text and tabular quantities.
- **Do** preserve keyboard focus, control names, responsive scrolling and workflow restrictions.
- **Don't** replace original SVG icons with emoji or an unrelated icon family.
- **Don't** add downloaded display fonts, decorative shadows or runtime CDN dependencies to this operational world.
