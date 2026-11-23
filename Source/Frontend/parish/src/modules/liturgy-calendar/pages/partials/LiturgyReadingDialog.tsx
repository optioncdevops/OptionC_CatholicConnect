import { X } from '@app/components/icons/fontAwesome'
import { FormActions } from '@app/components/formControls'
import { Stack, Text } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import type { LiturgyReading } from '../../types/LiturgyCalendar.types'
import { liturgyReadingLines } from '../../utils/liturgyCalendarUtils'

export interface LiturgyReadingDialogProps {
  reading: LiturgyReading
  onClose: () => void
}

/** The readings of one day, read only (legacy reading popup of the calendar). */
export function LiturgyReadingDialog({ reading, onClose }: LiturgyReadingDialogProps) {
  //#region Render
  return (
    <Modal id="dlgLiturgyReading" open onClose={onClose} title={reading.title}>
      <Stack gap={4}>
        <Text id="txtLiturgyDate" tone="muted">{formatDate(reading.liturgyDate)}</Text>
        {liturgyReadingLines(reading).map((line) => (
          <Stack key={line.id} gap={1}>
            <Text weight="semibold">{line.label}</Text>
            <Text id={line.id}>{line.value}</Text>
          </Stack>
        ))}
        <FormActions variant="inline">
          <Button startIcon={<Icon as={X} />} id="btnCloseLiturgyReading" variant="outline" onClick={onClose}>Cancel</Button>
        </FormActions>
      </Stack>
    </Modal>
  )
  //#endregion
}