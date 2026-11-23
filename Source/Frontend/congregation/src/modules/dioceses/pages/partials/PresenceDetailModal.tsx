import { X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, Modal, Skeleton } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { usePresence } from '../../hooks/useDioceses'
import { PRESENCE_STATUS_OPTIONS, statusText } from '../../utils/dioceseUtils'

export interface PresenceDetailModalProps {
  id: number
  /** The diocese name: the dialog title. */
  title: string
  onClose: () => void
}

/** The View dialog of a presence (read only): the agreement, the diocese's contact for the congregation and the counts. */
export function PresenceDetailModal({ id, title, onClose }: PresenceDetailModalProps) {
  //#region Hooks
  const { data, isLoading, error } = usePresence(id)
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgViewDiocese"
      open
      onClose={onClose}
      title={title}
      size="lg"
      footer={<Button id="btnCancelViewDiocese" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>}
    >
      <Stack gap={3}>
        <Show when={error}>
          <Alert tone="danger" title="Dioceses">{errorMessage(error)}</Alert>
        </Show>
        <Show when={isLoading}>
          <Skeleton height="lg" />
        </Show>
        <Show when={data}>
          <Grid cols={3}>
            <Fact id="txtDioceseProvince" label="Province" value={data?.provinceName} />
            <Fact id="txtDioceseStatus" label="Status" value={data ? statusText(PRESENCE_STATUS_OPTIONS, data.status) : ''} />
            <Fact id="txtDioceseArrivedOn" label="Arrived On" value={formatDate(data?.arrivedOn)} />
            <Fact id="txtDioceseWithdrawnOn" label="Withdrawn On" value={formatDate(data?.withdrawnOn)} />
            <Fact id="txtDioceseAgreementSignedOn" label="Agreement Signed On" value={formatDate(data?.agreementSignedOn)} />
            <Fact id="txtDioceseAgreementValidTo" label="Agreement Valid To" value={formatDate(data?.agreementValidTo)} />
            <Fact id="txtDioceseContactName" label="Contact Name" value={data?.contactName} />
            <Fact id="txtDioceseContactEmail" label="Contact Email" value={data?.contactEmail} />
            <Fact id="txtDioceseContactPhone" label="Contact Phone" value={data?.contactPhone} />
            <Fact id="txtDioceseHouses" label="Houses" value={intToText(data?.houseCount)} />
            <Fact id="txtDioceseMembers" label="Members" value={intToText(data?.memberCount)} />
            <Fact id="txtDioceseParishes" label="Parishes" value={intToText(data?.parishCount)} />
          </Grid>
          <Fact id="txtDioceseNotes" label="Notes" value={data?.notes} multiline />
        </Show>
      </Stack>
    </Modal>
  )
  //#endregion
}
