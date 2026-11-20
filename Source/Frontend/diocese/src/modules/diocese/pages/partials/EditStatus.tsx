import { CircleCheck, Eye, PencilLine } from '@app/components/icons/fontAwesome'
import { Row } from '@app/components/layout'
import { Badge, Icon } from '@app/components/ui'

export interface EditStatusProps {
  id: string
  /** The role may change the diocese; otherwise the page is view-only. */
  canWrite: boolean
  /** The form holds changes that are not saved yet. */
  dirty: boolean
  /** The last save of this visit succeeded. */
  saved: boolean
}

/** Where the person stands in the form: view only, unsaved changes, just saved, or nothing changed yet. Announced politely to a screen reader. */
export function EditStatus({ id, canWrite, dirty, saved }: EditStatusProps) {
  //#region Render
  const status = !canWrite
    ? { tone: 'neutral' as const, icon: Eye, text: 'View Only' }
    : dirty
      ? { tone: 'warning' as const, icon: PencilLine, text: 'Unsaved Changes' }
      : saved
        ? { tone: 'success' as const, icon: CircleCheck, text: 'All Changes Saved' }
        : { tone: 'neutral' as const, icon: PencilLine, text: 'No Changes Yet' }
  return (
    <Row id={id} role="status" aria-live="polite">
      <Badge tone={status.tone}><Icon as={status.icon} size="xs" />{status.text}</Badge>
    </Row>
  )
  //#endregion
}
