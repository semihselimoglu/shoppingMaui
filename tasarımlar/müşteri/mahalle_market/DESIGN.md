dotnet run --project ShoppingMaui.Api --launch-profile http
---
dotnet run --framework net9.0-windows10.0.19041.0
name: Mahalle Market
colors:
  surface: '#faf9f8'
  surface-dim: '#dadad9'
  surface-bright: '#faf9f8'
  surface-container-lowest: '#ffffff'
  surface-container-low: '#f4f3f2'
  surface-container: '#eeeeed'
  surface-container-high: '#e9e8e7'
  surface-container-highest: '#e3e2e1'
  on-surface: '#1a1c1c'
  on-surface-variant: '#41493e'
  inverse-surface: '#2f3130'
  inverse-on-surface: '#f1f0f0'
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
  tertiary: '#4d352b'
  on-tertiary: '#ffffff'
  tertiary-container: '#674b41'
  on-tertiary-container: '#e2bdb0'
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
  on-secondary-fixed-variant: '#852300'
  tertiary-fixed: '#ffdbce'
  tertiary-fixed-dim: '#e4beb2'
  on-tertiary-fixed: '#2b160f'
  on-tertiary-fixed-variant: '#5b4137'
  background: '#faf9f8'
  on-background: '#1a1c1c'
  surface-variant: '#e3e2e1'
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
    fontSize: 20px
    fontWeight: '600'
    lineHeight: 28px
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
  label-bold:
    fontFamily: Inter
    fontSize: 12px
    fontWeight: '700'
    lineHeight: 16px
  price-display:
    fontFamily: Montserrat
    fontSize: 18px
    fontWeight: '700'
    lineHeight: 24px
rounded:
  sm: 0.25rem
  DEFAULT: 0.5rem
  md: 0.75rem
  lg: 1rem
  xl: 1.5rem
  full: 9999px
spacing:
  base: 8px
  margin-page: 20px
  gutter-grid: 16px
  stack-sm: 4px
  stack-md: 12px
  stack-lg: 24px
---

## Brand & Style
The design system for this neighborhood grocery app is centered on the concept of "Fresh Reliability." It combines the warmth of a local Turkish marketplace with the efficiency of modern SaaS design. The personality is approachable, wholesome, and orderly.

The aesthetic leans into **Minimalism** with a **Tactile** touch. It avoids complex gradients or futuristic effects in favor of high-legibility, clear physical boundaries, and a sense of cleanliness. The target audience ranges from tech-savvy youth to traditional household heads, requiring an interface that feels familiar yet premium. The emotional goal is to make the user feel like they are walking into a well-organized, high-end local green-grocer.

## Colors
This design system utilizes a palette inspired by fresh produce and natural materials.

- **Primary (Deep Green):** Represents freshness, trust, and the "market" identity. Used for primary actions, navigation states, and branding.
- **Secondary (Soft Coral):** Used exclusively for urgency and delight—promotions, discount badges, and "Add to Cart" accents.
- **Tertiary (Warm Brown):** A secondary functional color for category tags (e.g., Bakery, Spices) to ground the green and coral.
- **Neutral (Warm White):** The background is a soft, non-clinical off-white (#FDFCFB) to reduce eye strain and provide a "paper-like" organic feel.
- **Surface:** Pure white (#FFFFFF) is used for cards to pop against the off-white background.

## Typography
The typography uses a dual-font strategy to balance character with functionality. **Montserrat** provides a bold, geometric authority for headings and price displays, echoing traditional signage. **Inter** handles all body copy and UI labels, ensuring maximum legibility on mobile screens at small sizes.

For Turkish language support, specific attention is paid to the heights of "İ, ı, Ğ, ğ" to ensure line heights do not clip characters. Large price displays use a bold weight of Montserrat to ensure clarity in the "Sepet" (Cart) and product listings.

## Layout & Spacing
The layout follows a **Fluid Grid** model optimized for .NET MAUI implementation. 

- **Mobile:** A 2-column grid is standard for product listings (Grid View), while category lists use a single-column (List View) format.
- **Margins:** A generous 20px side margin is maintained across all screens to prevent the UI from feeling cramped.
- **Rhythm:** An 8px base unit drives all spacing. Elements within a card use 4px or 8px increments, while sections are separated by 24px or 32px to provide high visual "breathing room."
- **Bottom Tabs:** Fixed height of 64px, containing: Anasayfa, Favoriler, Sepet, Siparişler, Hesap.

## Elevation & Depth
This design system uses **Tonal Layers** and **Ambient Shadows** to create a sense of organized stacking.

- **Level 0 (Background):** The #FDFCFB warm off-white surface.
- **Level 1 (Cards):** Pure white surfaces with a very soft, diffused shadow (Blur: 12px, Y: 4px, Opacity: 4%, Color: #1B5E20). This "Green-tinted" shadow keeps the depth feeling natural to the brand.
- **Level 2 (Sticky Elements):** Bottom navigation and top search bars use a slightly higher elevation with a 1px soft border (#EEEEEE) to ensure separation during scroll.
- **Interactive:** Buttons do not use shadows; they use solid color fills to maintain a clean, modern look.

## Shapes
The shape language is "Friendly & Organic." 

- **Primary Radius:** 16px (rounded-lg) is the standard for product cards and containers to evoke a soft, approachable feeling.
- **Input Fields:** 12px radius to provide a distinct but complementary shape to the outer cards.
- **Buttons:** 12px or fully pill-shaped (rounded-xl) for "Add to Cart" actions to make them feel highly "tappable" and ergonomic for thumb-driven mobile use.

## Components
- **Buttons:** Primary buttons use a solid Deep Green fill with white text. Secondary "Add" buttons use the Soft Coral for visibility. Use high-contrast text (White) on all colored buttons.
- **Product Cards:** Vertical orientation. Image at top (rounded top-only), Title (Inter SemiBold), Price (Montserrat Bold), and a Coral "+" icon button in the bottom right corner.
- **Search Bar:** A wide, white pill-shaped field with a "Soft Grey" placeholder and a search icon on the left.
- **Chips/Badges:** Used for "İndirim" (Discount) or "Taze" (Fresh). Small 12px text inside 4px rounded rectangles with 10% opacity fills of the primary or secondary color.
- **Lists:** Clean rows with 1px dividers that do not reach the edges of the screen (inset dividers).
- **Bottom Tabs:** Simple iconography with labels beneath. The active state uses the Deep Green for both icon and text, while inactive uses a mid-grey (#757575).