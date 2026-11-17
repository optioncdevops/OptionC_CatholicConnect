import { ArrowRight, Download, X } from 'lucide-react'
import { notify } from '@app/components/feedback'
import { FormActions } from '@app/components/form'
import { Stack, Text } from '@app/components/layout'
import { Button, PrimaryCard, Icon } from '@app/components/ui'
import { downloadBlob } from '@app/utilities/downloadFile'
import { useDownloadImportTemplate } from '../../hooks/useAttendees'
import { ATTENDEE_TEMPLATE_FILE_NAME } from '../../utils/attendeeUtils'
import { ATTENDEE_FILE_LIMITS } from '../../validators/Attendee.validator'

export interface ImportTemplateStepProps {
  eventId: number
  /** The title of the page: the title of every toast (rule F-11). */
  pageTitle: string
  onNext: () => void
  onCancel: () => void
}

/** Step 1 of the import: download the Excel template of the event (its columns follow the event's registration questions) and fill it in. */
export function ImportTemplateStep({ eventId, pageTitle, onNext, onCancel }: ImportTemplateStepProps) {
  //#region Hooks
  const download = useDownloadImportTemplate()
  //#endregion

  //#region Handlers
  const downloadTemplate = () => {
    download.mutate(eventId, {
      onSuccess: (file) => { downloadBlob(file, ATTENDEE_TEMPLATE_FILE_NAME) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }
  //#endregion

  //#region Render
  return (
    <PrimaryCard title="Download Template" description="The template has one column for each registration question of this event.">
      <Stack gap={4}>
        <Text>{`Fill in one row for each attendee, then upload the file in the next step. The file can have at most ${String(ATTENDEE_FILE_LIMITS.maxRows)} rows. The Instructions sheet lists the tickets and the allowed answers.`}</Text>
        <Button id="btnDownloadAttendeeTemplate" variant="outline" startIcon={<Icon as={Download} />} loading={download.isPending} onClick={downloadTemplate}>Download Template</Button>
        <FormActions variant="inline">
          <Button id="btnNextImportUpload" variant="primary" startIcon={<Icon as={ArrowRight} />} onClick={onNext}>Next</Button>
          <Button id="btnCancelImportAttendees" variant="outline" startIcon={<Icon as={X} />} onClick={onCancel}>Cancel</Button>
        </FormActions>
      </Stack>
    </PrimaryCard>
  )
  //#endregion
}
