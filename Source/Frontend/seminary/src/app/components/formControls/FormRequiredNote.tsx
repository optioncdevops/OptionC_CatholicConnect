import { useSyncExternalStore } from 'react'
import { createPortal } from 'react-dom'
import { PAGE_HEADER_NOTE_SLOT_ID } from '@app/components/layout/pageHeaderSlot'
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

/** The red asterisk of the note, the same red as the asterisk of a required label. */
const ASTERISK = <span className="text-danger-700 dark:text-danger-400">*</span>

/**
 * The one line a form shows to say what the asterisk on a label means. On a form page it is drawn into the title band of the page's main card
 * (the band has an empty slot for it); with no band on screen, or with `placement="inline"`, it is a line of the form, at the right. The asterisk is red in both places.
 */
export function FormRequiredNote({ id, placement = 'header' }: FormRequiredNoteProps) {
  const slot = useSyncExternalStore(subscribe, readSlot, noSlot)
  const readOnly = useFormReadOnly()
  if (readOnly) return null
  if (placement === 'header' && slot) {
    return createPortal(<span id={id} className="text-sm whitespace-nowrap text-fg-muted">{ASTERISK} Indicates A Required Field</span>, slot)
  }
  return <p id={id} className="text-right text-xs text-fg-subtle">{ASTERISK} Indicates A Required Field</p>
}