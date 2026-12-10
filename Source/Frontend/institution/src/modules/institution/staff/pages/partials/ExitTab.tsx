import { useState } from 'react'
import { LogOut, Pencil } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, SecondaryCard, Skeleton } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useStaffExit } from '../../hooks/useStaffTracking'
import { StaffExitModal } from './StaffExitModal'

export interface ExitTabProps {
  staffId: number
  pageTitle: string
  /** The Staff right allows changes. */
  canWrite: boolean
  /** The signed-in account is the Institution Admin (only the Admin records the exit of an Admin or of a person with a login). */
  isAdmin: boolean
}

/**
 * The Exit tab of Staff Details (feature 3, IN5-5): the person's newest exit (date, reason, eligible to rehire, note), or Record Exit while the person has a current role
 * here. A row kept by a congregation assignment is ended by the congregation, not here; only the Admin records (and edits) the exit of an Admin or of a person with a login.
 */
export function ExitTab({ staffId, pageTitle, canWrite, isAdmin }: ExitTabProps) {
  //#region Hooks
  const exit = useStaffExit(staffId)
  //#endregion

  //#region States
  const [open, setOpen] = useState(false)
  //#endregion

  //#region Functions
  const data = exit.data
  const canRecord = canWrite && data?.isCurrent === true && !data.isCongregationAssigned && (isAdmin || !data.adminOnly)
  const showRecorded = Boolean(data?.id) && data?.isCurrent === false
  const canEdit = canWrite && (isAdmin || data?.adminOnly !== true)
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={exit.isLoading}>
        <Skeleton height="lg" />
      </Show>
      <Show when={exit.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(exit.error)}</Alert>
      </Show>
      <Show when={data?.isCurrent && data.isCongregationAssigned}>
        <Alert tone="info" title="Assigned By Congregation">This person is assigned here by the congregation; the congregation ends the assignment.</Alert>
      </Show>
      <Show when={data?.isCurrent && data.adminOnly && !isAdmin}>
        <Alert tone="info" title="Institution Admin Only">Only the Institution Admin records the exit of an Admin or of a person who can sign in.</Alert>
      </Show>
      <Show when={showRecorded}>
        <SecondaryCard>
          <Stack gap={4}>
            <Show when={canEdit}>
              <Row gap={2} justify="end">
                <Button id="btnEditStaffExit" variant="outline" startIcon={<Icon as={Pencil} />} onClick={() => { setOpen(true) }}>Edit</Button>
              </Row>
            </Show>
            <Grid cols={3}>
              <Fact id="txtExitOn" label="Exit On" value={formatDate(data?.exitOn)} />
              <Fact id="txtExitReason" label="Exit Reason" value={data?.exitReasonName} />
              <Fact id="txtEligibleToRehire" label="Eligible To Rehire" value={data?.eligibleToRehire ? 'Yes' : 'No'} />
              <Fact id="txtExitNote" label="Note" value={data?.note} multiline />
            </Grid>
          </Stack>
        </SecondaryCard>
      </Show>
      <Show when={data?.isCurrent}>
        <SecondaryCard>
          <Row gap={3} justify="between">
            <Fact id="txtExitStatus" label="Status" value="Current" />
            <Show when={canRecord}>
              <Button id="btnRecordStaffExit" startIcon={<Icon as={LogOut} />} onClick={() => { setOpen(true) }}>Record Exit</Button>
            </Show>
          </Row>
        </SecondaryCard>
      </Show>
      <Show when={data && !data.isCurrent && !data.id}>
        <Alert tone="info" title="No Exit Recorded">This person has no current role here and no exit was recorded.</Alert>
      </Show>
      <StaffExitModal open={open} staffId={staffId} record={data?.isCurrent ? undefined : data} pageTitle={pageTitle} onClose={() => { setOpen(false) }} />
    </Stack>
  )
  //#endregion
}
