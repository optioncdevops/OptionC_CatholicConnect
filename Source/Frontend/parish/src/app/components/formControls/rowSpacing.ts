/**
 * 20 px under every row of controls (form cards and dialogs): a field's message line is shortened so it takes exactly that space under the control (an error makes its
 * row a little taller), a cell without one (a switch, a checkbox, an editor) gets the same margin, and the grid adds no row gap.
 */
export const ROW_SPACING = '[&_.min-h-5]:min-h-3.5 [&_.grid:has(.min-h-5)]:gap-y-0 [&_.grid:has(.min-h-5)>*:not(:has(.min-h-5))]:mb-5 [&_form>*:has(.min-h-5)+*]:-mt-5'
