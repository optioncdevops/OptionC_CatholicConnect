import { createContext, useContext } from 'react'
import { CircleCheck, Eye, PencilLine } from '@app/components/icons/fontAwesome'
import { Row, Text } from '@app/components/layout/primitives'
import { Icon } from '@app/components/ui/Icon'

/** What the surrounding `Form` knows about the person's edit: whether it tracks changes at all (`dirty` given), whether there are any, whether the last save worked and whether the form is view-only. */
export interface FormStateValue {
  tracked: boolean
  dirty: boolean
  saved: boolean
  readOnly: boolean
}

export const FormStateContext = createContext<FormStateValue>({ tracked: false, dirty: false, saved: false, readOnly: false })

/**
 * Where the person stands in a form, in 14 px text with an icon at the start of the page's action bar: "View Only", "Unsaved Changes" (purple), "All Changes Saved" (green) or "No Changes Yet".
 * `FormActions` shows it by itself for a form that passes `dirty` to `Form`; it is also the one place that wording lives.
 */
export function FormStatus({ id = 'badgeEditStatus' }: { id?: string }) {
  const { dirty, saved, readOnly } = useContext(FormStateContext)
  const status = readOnly
    ? { tone: 'muted' as const, icon: Eye, text: 'View Only' }
    : dirty
      ? { tone: 'primary' as const, icon: PencilLine, text: 'Unsaved Changes' }
      : saved
        ? { tone: 'success' as const, icon: CircleCheck, text: 'All Changes Saved' }
        : { tone: 'muted' as const, icon: PencilLine, text: 'No Changes Yet' }
  return (
    <Row id={id} role="status" aria-live="polite">
      <Text as="span" size="sm" weight="semibold" tone={status.tone}><Row gap={2}><Icon as={status.icon} size="sm" />{status.text}</Row></Text>
    </Row>
  )
}
