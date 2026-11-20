import { Pencil, Trash2, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, Modal, Skeleton } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useLiturgyReading } from '../../hooks/useLiturgyReadings'

const PAGE_TITLE = 'Liturgy Calendar'
const DETAILS_TITLE = 'Liturgy Reading Details'

interface LiturgyReadingModalProps {
  /** The reading to show; the popup is closed while it is `undefined`. */
  id: number | undefined
  /** True for the Read/Write right: the popup then has Edit and Delete. */
  canWrite: boolean
  onClose: () => void
  onEdit: (id: number) => void
  onDelete: (id: number) => void
}

/**
 * The popup of one reading (a click on a calendar entry or the View action of the grid): the date and the texts, with the line breaks kept.
 * A text that was never set has no block. The reading is fetched in full by id when the popup opens.
 */
export function LiturgyReadingModal({ id, canWrite, onClose, onEdit, onDelete }: LiturgyReadingModalProps) {
  //#region Hooks
  const { data, isLoading, error } = useLiturgyReading(id)
  //#endregion

  //#region Handlers
  const handleEdit = () => { if (data) onEdit(data.liturgyId) }
  const handleDelete = () => { if (data) onDelete(data.liturgyId) }
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgLiturgyReading"
      open={id !== undefined}
      onClose={onClose}
      title={data?.liturgyTitle ?? DETAILS_TITLE}
      size="lg"
      footer={
        <>
          <Show when={canWrite && data}>
            <Button id="btnEditReading" variant="primary" startIcon={<Icon as={Pencil} />} onClick={handleEdit}>Edit</Button>
            <Button id="btnDeleteReading" variant="danger" startIcon={<Icon as={Trash2} />} onClick={handleDelete}>Delete</Button>
          </Show>
          <Button id="btnCloseReading" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Close</Button>
        </>
      }
    >
      <Show when={isLoading}>
        <Stack gap={3}>
          <Skeleton height="md" />
          <Skeleton height="lg" />
          <Skeleton height="lg" />
        </Stack>
      </Show>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={data}>
        <Stack gap={4}>
          <Fact id="txtReadingDate" label="Date" value={formatDate(data?.liturgyDate)} />
          <Fact id="txtReadingFirstReading" label="First Reading" value={data?.firstReading} multiline />
          <Show when={data?.psalms}><Fact id="txtReadingPsalms" label="Psalms" value={data?.psalms} multiline /></Show>
          <Show when={data?.secondReading}><Fact id="txtReadingSecondReading" label="Second Reading" value={data?.secondReading} multiline /></Show>
          <Fact id="txtReadingAlleluia" label="Alleluia" value={data?.alleluia} multiline />
          <Fact id="txtReadingGospel" label="Today Gospel" value={data?.gospel} multiline />
          <Show when={data?.dayOfSpecial}><Fact id="txtReadingDayOfSpecial" label="Day Of Special" value={data?.dayOfSpecial} multiline /></Show>
          <Show when={data?.notes}><Fact id="txtReadingNotes" label="Notes" value={data?.notes} multiline /></Show>
        </Stack>
      </Show>
    </Modal>
  )
  //#endregion
}
