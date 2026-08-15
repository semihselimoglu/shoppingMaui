---
name: Mahalle Admin
colors:
  surface: '#f7fbf1'
  surface-dim: '#d8dbd2'
  surface-bright: '#f7fbf1'
  surface-container-lowest: '#ffffff'
  surface-container-low: '#f2f5ec'
  surface-container: '#ecefe6'
  surface-container-high: '#e6e9e0'
  surface-container-highest: '#e0e4db'
  on-surface: '#191d17'
  on-surface-variant: '#41493e'
  inverse-surface: '#2d322c'
  inverse-on-surface: '#eff2e9'
  outline: '#717a6d'
  outline-variant: '#c0c9bb'
  surface-tint: '#2a6b2c'
  primary: '#00450d'
  on-primary: '#ffffff'
  primary-container: '#1b5e20'
  on-primary-container: '#90d689'
  inverse-primary: '#91d78a'
  secondary: '#ac3509'
  on-secondary: '#ffffff'
  secondary-container: '#fe6f42'
  on-secondary-container: '#631800'
  tertiary: '#6b1d3d'
  on-tertiary: '#ffffff'
  tertiary-container: '#883454'
  on-tertiary-container: '#ffaec6'
  error: '#ba1a1a'
  on-error: '#ffffff'
  error-container: '#ffdad6'
  on-error-container: '#93000a'
  primary-fixed: '#acf4a4'
  primary-fixed-dim: '#91d78a'
  on-primary-fixed: '#002203'
  on-primary-fixed-variant: '#0c5216'
  secondary-fixed: '#ffdbd0'
  secondary-fixed-dim: '#ffb59f'
  on-secondary-fixed: '#3a0a00'
  on-secondary-fixed-variant: '#852400'
  tertiary-fixed: '#ffd9e2'
  tertiary-fixed-dim: '#ffb1c8'
  on-tertiary-fixed: '#3e001d'
  on-tertiary-fixed-variant: '#7a2949'
  background: '#f7fbf1'
  on-background: '#191d17'
  surface-variant: '#e0e4db'
  coral-alert: '#fe6f42'
  surface-subtle: '#faf9f8'
  border-subtle: '#e9e8e7'
  success-green: '#2a6b2c'
  status-warning: '#e2bdb0'
typography:
  display-lg:
    fontFamily: Montserrat
    fontSize: 32px
    fontWeight: '700'
    lineHeight: 40px
    letterSpacing: -0.02em
  headline-md:
    fontFamily: Montserrat
    fontSize: 24px
    fontWeight: '600'
    lineHeight: 32px
  headline-sm:
    fontFamily: Montserrat
    fontSize: 18px
    fontWeight: '600'
    lineHeight: 24px
  body-lg:
    fontFamily: Inter
    fontSize: 16px
    fontWeight: '400'
    lineHeight: 24px
  body-md:
    fontFamily: Inter
    fontSize: 14px
    fontWeight: '400'
    lineHeight: 20px
  body-sm:
    fontFamily: Inter
    fontSize: 13px
    fontWeight: '400'
    lineHeight: 18px
  label-bold:
    fontFamily: Inter
    fontSize: 12px
    fontWeight: '700'
    lineHeight: 16px
    letterSpacing: 0.05em
  table-header:
    fontFamily: Inter
    fontSize: 12px
    fontWeight: '600'
    lineHeight: 16px
    letterSpacing: 0.02em
  kpi-value:
    fontFamily: Montserrat
    fontSize: 28px
    fontWeight: '700'
    lineHeight: 34px
rounded:
  sm: 0.125rem
  DEFAULT: 0.25rem
  md: 0.375rem
  lg: 0.5rem
  xl: 0.75rem
  full: 9999px
spacing:
  sidebar-width: 260px
  sidebar-collapsed: 72px
  gutter: 24px
  margin-page: 32px
  stack-xs: 4px
  stack-sm: 8px
  stack-md: 16px
  stack-lg: 24px
  stack-xl: 40px
---

## Brand & Style
The design system for this desktop admin panel is a professional, high-density extension of the mobile identity, centered on the narrative of **"Market Intelligence."** It shifts from the consumer-facing "Fresh Reliability" to a "Clean, Efficient, and Data-Driven" workspace for store managers and administrators.

The design style is **Corporate / Modern** with a focus on high information density and functional clarity. It maintains the organic warmth of the consumer brand through its color palette but adopts a more structured, grid-based discipline. The environment is designed to reduce cognitive load during long periods of use, emphasizing utility over decoration. The goal is to empower users with a sense of control and precision over their inventory and operations.

## Colors
The palette is optimized for a desktop environment where users spend extended time. 

- **Primary (Deep Green):** Derived from the mobile identity (#1B5E20), it is used for high-level navigation, primary action buttons, and active states in the sidebar.
- **Secondary (Coral):** Reserved strictly for critical alerts, low-stock warnings, and destructive actions. This provides an immediate visual signal against the green/neutral backdrop.
- **Surface & Background:** The application uses a "Layered White" approach. The main background is the off-white **Surface-Subtle** (#FAF9F8) to reduce glare, while the **Surface-Container-Lowest** (Pure White) is used for data tables, KPI cards, and modals to make information pop.
- **Status Indicators:** Use muted versions of the brand colors (e.g., 10% opacity fills) for non-disruptive status badges in tables.

## Typography
The system uses **Montserrat** for structural hierarchy and **Inter** for data consumption.

- **Headlines:** Use Montserrat for page titles and section headers to maintain brand continuity. 
- **Data Tables:** Use Inter for all row data. Table headers should be uppercase with slightly increased letter spacing for clarity.
- **KPI Cards:** The primary metric value uses Montserrat Bold to ensure immediate scannability.
- **Form Labels:** Labels use Inter 12px Bold to distinguish clearly from the user input.
- **Numeric Data:** Ensure "tabular numbers" (monospaced numbers) are used in tables to allow for easy vertical comparison of prices and quantities.

## Layout & Spacing
The layout uses a **Fixed-Fluid Hybrid** model designed for widescreen productivity.

- **Navigation:** A persistent left sidebar (260px) houses the primary navigation. It can be collapsed to an icon-only view (72px) to maximize the data workspace.
- **Grid:** The main content area uses a 12-column grid with a 24px gutter. 
- **Breakpoints:**
  - **Desktop (1440px+):** Full margins (32px), side-by-side KPI cards (4 per row).
  - **Laptop (1024px - 1439px):** Reduced margins (24px), KPI cards reflow to 2 per row.
  - **Tablet/Small Screen:** Sidebar converts to a drawer (hamburger menu) to prioritize the data table.
- **Rhythm:** An 8px base unit is used for all internal component spacing (e.g., 16px padding inside table cells, 24px between cards).

## Elevation & Depth
In an admin context, depth is used to indicate focus and separation of concerns rather than physical "tappability."

- **Tonal Separation:** The sidebar uses a deep surface (Primary Container #1B5E20 or Surface-Container-High #E9E8E7) to distinct itself from the work area.
- **Low-Contrast Outlines:** Instead of heavy shadows, cards and table containers use a 1px solid border (#E9E8E7). This keeps the interface clean and "flat" for better readability of dense data.
- **Floating Modals:** Modals for editing products use a high-elevation shadow (Blur: 24px, Y: 8px, Opacity: 8%) with a backdrop blur (12px) to dim the background data and force focus on the form.
- **Hover States:** Table rows use a subtle background tint (#F4F3F2) on hover to help the eye track data across wide screens.

## Shapes
The shape language shifts from the "Friendly" 16px of the mobile app to a more **Precise/Professional** 4px (Soft) standard.

- **Standard Radius:** 4px (rounded-sm) for input fields, buttons, and badges. This reflects a technical, efficient aesthetic.
- **Containers:** 8px (rounded-default) for large KPI cards and the main data table container to provide a hint of the brand's approachable nature without wasting space.
- **Interactive Elements:** Buttons are rectangular with slight rounding; pill-shapes are avoided in the admin panel to maximize label space and maintain a serious tone.

## Components
- **Sidebar:** Top section for branding, middle for nav links (Home, Inventory, Categories, Orders, Users), bottom for settings/logout. Active state uses a white left-border indicator.
- **Data Tables:** Zebra-striping is avoided; use 1px horizontal dividers. Columns: Checkbox, Image (small thumb), Product Name, Category (Badge), Price, Stock, Actions (Icon buttons: Edit, Delete, View).
- **KPI Summary Cards:** Large white cards at the top of dashboards. Features: Icon (Top left), Title (Inter Label), Value (Montserrat Bold), and a small "Trend" indicator (e.g., +12% in Green).
- **Status Chips:** High-contrast text on 10% opacity backgrounds. Green for "In Stock," Orange for "Low Stock," Red for "Out of Stock."
- **Forms:** Use a vertical stack for product management. Group related fields (e.g., "Pricing & Tax") within sub-sections divided by a light 1px line.
- **Modals:** Centered, max-width 600px. Header with title and close 'X', footer with "Cancel" (Ghost button) and "Save Changes" (Primary Green button).
- **Search & Filters:** A horizontal toolbar above the data table containing a search input and dropdown filters for Category and Status.