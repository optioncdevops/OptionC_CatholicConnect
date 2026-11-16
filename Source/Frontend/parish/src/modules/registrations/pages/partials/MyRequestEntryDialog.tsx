import { Fact, Grid, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Modal } from '@app/components/ui'
import { formatDate, formatDateTime } from '@app/utilities/dateFormat'
import type { MySacramentRequestRow } from '../../types/Registration.types'
import { registerLabel, requestForLabel, requestStatus } from '../../utils/registrationUtils'

export interface MyRequestEntryDialogProps {
  /** The request to show, or null when the dialog is closed. */
  request: MySacramentRequestRow | null
  onClose: () => void
}

/**
 * The decision of one of the signed-in user's requests and, for an approved request, the entry as it stands now (decision P60: the requester sees the corrected
 * entry). The entry values come from the API only for an approved request whose entry still exists.
 */
export function MyRequestEntryDialog({ request, onClose }: MyRequestEntryDialogProps) {
  //#region Render
  const approved = request?.status === 2
  const hasEntry = approved && request.entryUpdatedAt !== null

  return (
    <Modal id="dlgMyRequest" open={request !== null} onClose={onClose} title="Request Details" size="lg">
      {request && (
        <Stack gap={5}>
          <Grid cols={2}>
            <Fact id="txtMyRequestRegister" label="Register" value={registerLabel(request.kind)} />
            <Fact id="txtMyRequestEntryCode" label="Entry Id" value={request.entryCode ?? '-'} />
            <Fact id="txtMyRequestName" label="Name" value={request.personName ?? '-'} />
            <Fact id="txtMyRequestFor" label="Request For" value={requestForLabel(request.requestFor)} />
            <Fact id="txtMyRequestReason" label="Reason" value={request.reason} />
            <Fact id="txtMyRequestedAt" label="Requested At" value={formatDateTime(request.requestedAt)} />
            <Fact id="txtMyRequestStatus" label="Status" value={<Badge tone={requestStatus(request.status).tone}>{requestStatus(request.status).label}</Badge>} />
            <Show when={request.status !== 1}>
              <Fact id="txtMyRequestDecidedBy" label="Decided By" value={request.decidedByName ?? '-'} />
              <Fact id="txtMyRequestDecidedAt" label="Decided At" value={request.decidedAt ? formatDateTime(request.decidedAt) : '-'} />
              <Fact id="txtMyRequestNote" label="Decision Note" value={request.decisionNote ?? '-'} />
            </Show>
          </Grid>
          <Show when={hasEntry}>
            <Stack gap={3}>
              <Show when={request.entryChanged}>
                <Alert tone="success" title="Entry Corrected">The entry was changed after your request. The values below are the current ones.</Alert>
              </Show>
              <Grid cols={2}>
                <Fact id="txtMyRequestEntryDate" label="Date" value={formatDate(request.entryDate)} />
                <Fact id="txtMyRequestEntryPlace" label="Place" value={request.entryPlace ?? '-'} />
                <Fact id="txtMyRequestEntryMinister" label="Minister" value={request.entryMinister ?? '-'} />
                <Fact id="txtMyRequestBookNumber" label="Book Number" value={request.bookNumber ?? '-'} />
                <Fact id="txtMyRequestBookPage" label="Page Number" value={request.bookPage ?? '-'} />
                <Fact id="txtMyRequestEntryNumber" label="Entry Number" value={request.entryNumber ?? '-'} />
                <Fact id="txtMyRequestNotations" label="Notations" value={request.notations ?? '-'} />
                <Fact id="txtMyRequestEntryUpdatedAt" label="Last Changed" value={formatDateTime(request.entryUpdatedAt)} />
              </Grid>
            </Stack>
          </Show>
          <Show when={approved && !hasEntry}>
            <Alert tone="info" title="Request Details">The entry of this request no longer exists.</Alert>
          </Show>
        </Stack>
      )}
    </Modal>
  )
  //#endregion
}
