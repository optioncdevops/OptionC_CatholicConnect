import { useSyncExternalStore } from 'react'
import { createPortal } from 'react-dom'
import { PAGE_HEADER_NOTE_SLOT_ID } from '@app/components/layout/pageHeaderSlot'
import { Text } from '@app/components/layout/primitives'
import { useModalLayout } from '@app/components/ui/Modal'
import { useFormReadOnly } from './FormReadOnly'

export interface FormRequiredNoteProps {
  /** Id of the note (`txtRequiredNote`). */
  id?: string
  /** `header` (the default) draws the note in the page's title band, at the right; `inline` keeps it in the form (a dialog, or a card inside a page). */
  placement?: 'header' | 'inline'
}

/** The slot is not watched: the note reads it again after every commit, which is when the title band of a new page has just been added. */
const subscribe = () => () => undefined
const readSlot = () => document.getElementById(PAGE_HEADER_NOTE_SLOT_ID)
const noSlot = () => null

/**
 * The one line a form shows to say what the asterisk on a label means. On a form page it is drawn into the title band of the page's main card
 * (the band has an empty slot for it); with no band on screen, or with `placement="inline"`, it is a line of the form.
 */
export function FormRequiredNote({ id, placement = 'header' }: FormRequiredNoteProps) {
  const slot = useSyncExternalStore(subscribe, readSlot, noSlot)
  const readOnly = useFormReadOnly()
  const inModal = useModalLayout()
  if (readOnly) return null
  if (placement === 'header' && slot) {
    return createPortal(<span id={id} className="text-sm whitespace-nowrap text-fg-muted"><span className="text-danger-700 dark:text-danger-400">*</span> Indicates a required field</span>, slot)
  }
  const note = <><span className="text-danger-700 dark:text-danger-400">*</span> Indicates a required field</>
  return inModal
    ? <div className="flex justify-end"><Text id={id} size="xs" tone="subtle">{note}</Text></div>
    : <Text id={id} size="xs" tone="subtle">{note}</Text>
}

FormRequiredNote.displayName = 'FormRequiredNote'
