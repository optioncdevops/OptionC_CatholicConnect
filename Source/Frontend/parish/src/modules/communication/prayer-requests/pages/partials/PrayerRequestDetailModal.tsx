import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, Stack } from '@app/components/layout'
import { Alert, Badge, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { X, ShieldCheck } from '@app/components/icons/fontAwesome'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { usePrayerRequest } from '../../hooks/usePrayerRequests'

interface PrayerRequestDetailModalProps {
  id: number
  pageTitle: string
  onClose: () => void
}

/** The details of one request for the staff: the intention in full, the real requester and e-mail, the audience, the options, the status and the prayers offered. */
export function PrayerRequestDetailModal({ id, pageTitle, onClose }: PrayerRequestDetailModalProps) {
  //#region Hooks
  const { data, isLoading, error } = usePrayerRequest(id)
  //#endregion

  //#region Render
  return (
    <Modal id="dlgPrayerRequestDetails" open onClose={onClose} title="Prayer Request Details" icon={<Icon as={ShieldCheck} />} size="lg" footer={<Button id="btnClosePrayerRequestDetails" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Close</Button>}>
      {isLoading ? <PageSpinner /> : null}
      {error ? <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert> : null}
      {data ? (
        <Stack gap={4}>
          <Grid cols={2} gap={4}>
            <Fact id="txtDetailPrayFor" label="Pray For" value={data.prayFor} />
            <Fact id="txtDetailCategory" label="Category" value={data.categoryName} />
            <Fact id="txtDetailRequester" label="Requester" value={data.requesterName} />
            <Fact id="txtDetailEmail" label="Email" value={data.requesterEmail} />
            <Fact id="txtDetailAudience" label="Audience" value={data.audienceName} />
            <Fact id="txtDetailStatus" label="Status" value={<Badge tone="neutral">{data.statusName}</Badge>} />
            <Fact id="txtDetailAnonymous" label="Anonymous" value={data.isAnonymous ? 'Yes' : 'No'} />
            <Fact id="txtDetailFaithful" label="Prayers Of The Faithful" value={data.includeInPrayersOfFaithful ? 'Yes' : 'No'} />
            <Fact id="txtDetailMassIntention" label="Mass Intention" value={data.includedInMassIntentions ? 'Yes' : 'No'} />
            <Fact id="txtDetailPrayed" label="Prayed" value={intToText(data.prayedCount)} />
            <Fact id="txtDetailDate" label="Date" value={formatUtcDateTime(data.createdAt)} />
          </Grid>
          <Fact id="txtDetailIntention" label="Intention" value={data.intention} multiline />
        </Stack>
      ) : null}
    </Modal>
  )
  //#endregion
}
