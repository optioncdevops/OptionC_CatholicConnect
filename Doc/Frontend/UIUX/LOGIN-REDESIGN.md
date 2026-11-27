# Parish Acutis Sign-In Redesign (2026-11-25)

UI only: authentication, validation, redirects, routes, roles and the API are untouched. App: `Source/Frontend/parish-acutis`.

## Round 1 (rejected)
A full-height 45:55 split with an arch line illustration and the church mark relabelled "Parish Acutis". Replaced because it read as a generic template, left too much empty space and dropped the Catholic Manager logo.

## Round 2 concepts
| | Idea | Verdict |
|---|---|---|
| A. Inset brand panel | 38 % panel with 20 px margin and tonal shapes, open form workspace | **Chosen** (strongest Catholic Manager presence, clear hierarchy, stacks cleanly) |
| B. Executive minimalism | No panel; serif statement, hairline, form | Fallback; least brand presence |
| C. Editorial SaaS | Form left, layered tilted cards panel right | Small logo, brand weight on the panel |

## Implementation
- `app/components/layout/InsetPanelAuthShell.tsx` (app specific) and the four auth pages.
- Original `BrandLogo` (church mark and live "Catholic Manager" text), unchanged. Parish Acutis is the portal name in the panel.
- Shared controls only: `Form`, `FormTextField` (48 px, no start icon, built-in password toggle, `action` for Forgot Password), `Button`, `Alert`, `AppFooter`.

## Checked
1920x1080, 1440x900, 1366x768, 1280x720 and 1024x768 (no scroll, no horizontal scroll), 768x1024, 320x640 (single column, no horizontal scroll), 200 % zoom, dark theme, tab order (email, Forgot Password, password, Sign In), empty-field errors, invalid credentials, session expired notice, password visibility, Forgot Password navigation. Not exercised: a successful sign-in and a locked account (no credentials; the code path is unchanged).

## Limits
Shared `InputField` password toggle: 28 px wide, not keyboard reachable, "Show password" label. Sign In is 44 px high (shared `Button` `lg`).
