import { createContext, useContext } from 'react'

/** True while a component is rendered in the body of a `Modal`, so a form's inline Save and Cancel row can take the dialog's footer band (the EventGive / Donor look, 2026-12-04). */
export const ModalLayoutContext = createContext(false)

/** Whether the current component is rendered in the body of a modal dialog. */
export const useModalLayout = () => useContext(ModalLayoutContext)

/** The classes that make a form's inline Save and Cancel row, the last thing in a dialog's body, look like the dialog's footer band (the body's padding is 24 px across and 20 px at the bottom). */
export const MODAL_ACTION_BAND = 'justify-center -mx-6 -mb-5 mt-2 border-t border-line-strong bg-surface-muted/60 px-6 py-2 dark:bg-surface'
