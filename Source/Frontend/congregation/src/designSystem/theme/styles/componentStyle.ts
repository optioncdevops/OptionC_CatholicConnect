/**
 * The class strings of the form controls (`@app/components/formControls`), written once on the app's design tokens (`fg`, `line`, `field`, `surface`, `primary`),
 * so every control looks alike and a change of look is made here. Light and dark come from the tokens.
 */

const RING = 'focus:border-primary-500 focus:ring-2 focus:ring-primary-500/35 focus:outline-none dark:focus:ring-primary-400/50'

//#region Field
export const themeFieldWrapperClass = 'flex min-w-0 flex-col gap-1.5'
export const themeFieldBaseClass = `h-10 w-full rounded-lg border border-field-border bg-field px-3 text-base text-fg shadow-card placeholder:text-fg-subtle transition-[border-color,box-shadow,background-color] hover:border-line-strong ${RING}`
export const themeFieldShellClass = 'h-10 w-full rounded-lg border border-field-border bg-surface-muted/60 px-3 text-base text-fg placeholder:text-fg-subtle focus:outline-none'
export const themeFieldBorderNormalClass = ''
export const themeFieldBorderErrorClass = 'border-danger-500 hover:border-danger-500 focus:border-danger-600 focus:ring-2 focus:ring-danger-500/25'
export const themeFieldDisabledClass = 'cursor-not-allowed bg-surface-muted text-fg-subtle opacity-70 shadow-none'
export const themeFieldDisabledSurfaceClass = 'bg-surface-muted text-fg-subtle'
export const themeFieldDisabledIconClass = 'opacity-60'
export const themeFieldDisabledActionButtonClass = 'cursor-not-allowed opacity-50'
export const themeFieldReadonlyClass = 'cursor-default bg-surface-muted/60 shadow-none hover:border-field-border focus:border-field-border focus:ring-0'
export const themeFieldTextareaBaseClass = `block min-h-16 w-full rounded-lg border border-field-border bg-field px-3 py-2 text-base text-fg shadow-card placeholder:text-fg-subtle transition-[border-color,box-shadow,background-color] hover:border-line-strong ${RING}`
export const themeFieldTextareaShellClass = 'block min-h-16 w-full rounded-lg border border-field-border bg-surface-muted/60 px-3 py-2 text-base text-fg placeholder:text-fg-subtle focus:outline-none'
export const themeFormControlPlaceholderClass = 'text-fg-subtle'
export const themeFormControlTextClass = 'text-base text-fg'
//#endregion

//#region Label and feedback
export const themeLabelClass = 'text-sm font-semibold text-fg'
export const themeOptionalLabelSuffixClass = 'font-normal text-fg-subtle'
export const themeHelperClass = 'text-sm text-fg-muted'
export const themeFieldFeedbackSlotClass = 'min-w-0'
export const themeFieldFeedbackErrorClass = 'flex items-start gap-1.5 text-sm text-danger-700 dark:text-danger-400'
export const themeFieldFeedbackHelperClass = 'text-sm text-fg-muted'
export const themeHeadingClass = 'font-heading text-fg'
//#endregion

//#region Icons and actions inside a control
export const themeControlIconClass = 'size-4 shrink-0 text-fg-subtle'
export const themeControlFieldIconClass = 'pointer-events-none text-fg-subtle'
export const themeControlChevronClass = 'size-4 shrink-0 text-primary-600 transition-transform dark:text-primary-300'
export const themeControlClearIconClass = 'size-4 text-fg-subtle hover:text-fg'
export const themeControlClearButtonClass = 'flex size-6 items-center justify-center rounded-md text-fg-subtle transition hover:bg-surface-muted hover:text-fg focus-visible:ring-2 focus-visible:ring-primary-500 focus-visible:outline-none'
export const themeControlIconHoverClass = 'hover:text-fg'
//#endregion

//#region Select and dropdown
export const themeSelectTriggerShellClass = 'relative flex items-center gap-2 text-left'
export const themeSelectTriggerValueClass = 'min-w-0 flex-1 truncate'
export const themeSelectTriggerActionsClass = 'ml-auto flex shrink-0 items-center gap-1'
export const themeFormControlMenuClass = 'z-50 rounded-xl border border-line bg-surface-raised p-1 text-base shadow-pop'
export const themeFormControlMenuSearchShellClass = 'relative mb-1 flex items-center border-b border-line px-2 pb-1'
export const themeFormControlMenuSearchInputClass = 'flex h-9 w-full items-center gap-2 bg-transparent px-2 text-base text-fg placeholder:text-fg-subtle focus:outline-none'
/** An option row of a dropdown list (the look of the Event app, 2026-12-04): 14 px text, a light brand tint on hover, a firmer tint and dark brand text when chosen. */
export const themeFormDropdownOptionClass = 'flex w-full cursor-pointer items-center gap-2 rounded-md px-3 py-2 text-left text-sm text-fg'
export const themeFormDropdownOptionHoverClass = 'hover:bg-primary-50 focus-visible:bg-primary-50 dark:hover:bg-primary-950/60 dark:focus-visible:bg-primary-950/60'
export const themeFormDropdownOptionSelectedClass = 'bg-primary-100/70 font-medium text-primary-800 hover:bg-primary-100/70 dark:bg-primary-900/40 dark:text-primary-200 dark:hover:bg-primary-900/40'
export const themeFormDropdownOptionDisabledClass = 'cursor-not-allowed opacity-50'
export const themeFormDropdownGroupOptionsClass = 'flex flex-col'
export const themeFormDropdownGroupDividerClass = 'my-1 border-t border-line'
export const themeFormDropdownGroupHeadingClass = 'px-3 pt-2 pb-1 text-xs font-semibold tracking-wide text-fg-subtle uppercase'
export const themeMultiSelectFieldBaseClass = 'min-h-10 h-auto'
export const themeMultiSelectTriggerShellClass = `relative flex min-h-10 w-full items-center gap-2 rounded-lg border border-field-border bg-field px-2 py-1 text-left text-base text-fg shadow-card hover:border-line-strong ${RING}`
export const themeMultiSelectTriggerValueClass = 'flex min-w-0 flex-1 flex-wrap items-center gap-1'
/** Caps the selected chips of a MultiSelect at about five rows: they scroll inside the field instead of stretching the page. */
export const themeMultiSelectTriggerValueScrollClass = 'max-h-32 overflow-y-auto'
/** Keeps the selected chips of a MultiSelect on one line so the field keeps the height of a single select. */
export const themeMultiSelectTriggerValueSingleLineClass = 'flex-nowrap overflow-hidden'
export const themeMultiSelectTriggerActionsClass = 'ml-auto flex shrink-0 items-center gap-1'
export const themeMultiSelectChipClass = 'inline-flex max-w-full items-center gap-1 rounded-md bg-primary-50 px-2 py-0.5 text-sm font-medium text-primary-700 dark:bg-primary-950 dark:text-primary-300'
/** The layer of a menu opened in the body: above a modal. */
export const resolveFormControlPortalLayerClass = (): string => 'z-[60]'
//#endregion

//#region Checkbox, radio and switch
export const themeChoiceInputCheckboxClass = 'size-4 shrink-0 cursor-pointer rounded border border-line-strong bg-field accent-primary-700 focus-visible:ring-2 focus-visible:ring-primary-500 focus-visible:outline-none'
export const themeChoiceInputRadioClass = 'size-4 shrink-0 cursor-pointer rounded-full border border-line-strong bg-field accent-primary-700 focus-visible:ring-2 focus-visible:ring-primary-500 focus-visible:outline-none'
export const themeChoiceInputDisabledClass = 'cursor-not-allowed opacity-50'
export const themeChoiceInputErrorClass = 'border-danger-500'
export const themeChoiceLabelDisabledClass = 'cursor-not-allowed text-fg-subtle'
export const themeSwitchDisabledTrackClass = 'cursor-not-allowed opacity-50'
export const themeSwitchDisabledThumbClass = 'opacity-80'
//#endregion

//#region Surfaces and pickers
export const themeCardSurfaceClass = 'rounded-xl border border-line bg-surface shadow-card'
export const themeCardMutedSurfaceClass = 'rounded-xl border border-line bg-surface-muted/60'
export const themePickerDayDisabledClass = 'cursor-not-allowed text-fg-subtle opacity-40'
export const themeRichTextDisabledShellClass = 'bg-surface-muted/60 opacity-80'
export const FORM_CONTROL_CLASSES = {
  field: themeFieldBaseClass,
  label: themeLabelClass,
  helper: themeHelperClass,
  menu: themeFormControlMenuClass,
  defaultSurface: 'bg-field',
  focusWithin: 'border-field-border focus-within:border-primary-500 focus-within:ring-2 focus-within:ring-primary-500/35',
} as const
//#endregion
