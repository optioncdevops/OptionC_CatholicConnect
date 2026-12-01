import { useEffect, useMemo, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch } from 'react-hook-form'
import { Save, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormCheckbox, FormGrid, FormRequiredNote, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useChangeStatus, useSeminarianLookups } from '../../hooks/useSeminarians'
import type { ChangeStatusValues, SeminarianProfile } from '../../types/Seminarians.types'
import { PATH_OPTIONS, actionOptions, emptyChangeStatus, reasonOptions, toChangeStatusInput } from '../../utils/seminariansUtils'
import { SEMINARIANS_FIELD_LIMITS, changeStatusSchema } from '../../validators/Seminarians.validator'

const TITLE = 'Change Status'

export interface ChangeStatusModalProps {
  profile: SeminarianProfile
  open: boolean
  onClose: () => void
}

/**
 * Change Status (Admin with Formation Decisions): Leave Of Absence (the sponsor approves it), Return From Leave, Withdrawal, Dismissal, Readmission and,
 * for a minor seminarian, Minor Seminary Transition. The short summary never holds internal-forum content; the sponsor is notified.
 */
export function ChangeStatusModal({ profile, open, onClose }: ChangeStatusModalProps) {
  //#region Hooks
  const { data: lookups } = useSeminarianLookups()
  const change = useChangeStatus()
  //#endregion

  //#region States
  const [error, setError] = useState<string>()
  //#endregion

  //#region Form
  const firstAction = profile.actions[0] ?? ''
  const { control, handleSubmit, reset } = useForm<ChangeStatusValues>({ resolver: zodResolver(changeStatusSchema), mode: 'onBlur', defaultValues: emptyChangeStatus(firstAction, '') })
  const action = useWatch({ control, name: 'action' })
  const notContinuing = useWatch({ control, name: 'notContinuing' })
  const reasons = useMemo(() => reasonOptions(lookups?.reasons ?? [], action), [lookups, action])
  const seminaries = useMemo(() => (lookups?.seminaries ?? []).filter((item) => item.value !== lookups?.seminaryName), [lookups])
  //#endregion

  //#region Effects
  useEffect(() => {
    if (!open) return
    reset(emptyChangeStatus(firstAction, lookups?.seminaryName ?? ''))
    setError(undefined)
  }, [open, firstAction, lookups, reset])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    setError(undefined)
    change.mutate({ id: profile.id, input: toChangeStatusInput(values) }, {
      onSuccess: (result) => { notify.result(TITLE, result); onClose() },
      onError: (e) => { setError(errorMessage(e)) },
    })
  }, (errors) => { notify.error(TITLE, collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Render
  const transition = action === 'Minor Seminary Transition'
  return (
    <Modal
      id="dlgChangeStatus"
      open={open}
      onClose={onClose}
      title={`${TITLE} · ${profile.name}`}
      description={`Now ${profile.statusLabel}. The sponsor is notified of the change.`}
      placement="right"
      size="lg"
      footer={(
        <>
          <Button id="btnSaveStatus" type="submit" form="formChangeStatus" startIcon={<Icon as={Save} />} loading={change.isPending}>Save</Button>
          <Button id="btnCancelStatus" variant="outline" startIcon={<Icon as={X} />} disabled={change.isPending} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Form id="formChangeStatus" onSubmit={(e) => { void submit(e) }} error={error} errorTitle={TITLE}>
        <Stack gap={3}>
          <FormRequiredNote placement="inline" />
          <FormGrid cols={2}>
            <FormSelect control={control} id="ddlStatusChange" name="action" label="Change" placeholder="Select change" options={actionOptions(profile.actions)} searchable={false} clearable={false} required />
            <FormTextField control={control} id="dtpEffectiveDate" name="effectiveDate" label="Effective Date" type="date" placeholder="Select effective date" autoFocus required />
            <Show when={reasons.length > 0}>
              <FormSelect control={control} id="ddlReasonCategory" name="reasonCategory" label="Reason Category" placeholder="Select reason category" options={reasons} searchable={false} required />
            </Show>
            <Show when={action === 'Leave Of Absence'}>
              <FormTextField control={control} id="dtpExpectedReturn" name="expectedReturn" label="Expected Return Date" type="date" placeholder="Select expected return date" required />
              <FormSpan>
                <Alert tone="info" title="Requires Sponsor Approval">The status shows "Leave - Awaiting Sponsor" until the sponsor approves it. Days of leave do not count as time in stage.</Alert>
              </FormSpan>
            </Show>
            <Show when={transition}>
              <FormTextField control={control} id="txtFromSeminary" name="fromSeminary" label="From Seminary" disabled />
              <FormCheckbox control={control} id="chkNotContinuing" name="notContinuing" label="Not Continuing" hint="He does not continue in a seminary; the record closes." />
              <Show when={!notContinuing}>
                <FormSelect control={control} id="ddlToSeminary" name="toSeminary" label="To Seminary" placeholder="Select to seminary" options={seminaries} required />
                <FormSelect control={control} id="ddlNewPath" name="newPath" label="New Path" placeholder="Select new path" options={PATH_OPTIONS} searchable={false} required />
                <FormCheckbox control={control} id="chkCompletedMinor" name="completed" label="Completed Minor Seminary" />
                <FormSpan>
                  <FormTextarea control={control} id="txtaRecommendation" name="recommendation" label="Recommendation" placeholder="Enter recommendation" rows={2} maxLength={SEMINARIANS_FIELD_LIMITS.recommendation} required />
                </FormSpan>
              </Show>
              <Show when={notContinuing}>
                <FormSpan>
                  <FormTextarea control={control} id="txtaNotContinuingReason" name="notContinuingReason" label="Reason" placeholder="Enter reason" rows={2} maxLength={SEMINARIANS_FIELD_LIMITS.reason} required />
                </FormSpan>
              </Show>
            </Show>
            <FormSpan>
              <Alert tone="warning" title="Never Include Internal-Forum Content" />
            </FormSpan>
            <FormSpan>
              <FormTextarea control={control} id="txtaStatusSummary" name="summary" label="Short Summary" placeholder="Enter short summary" rows={4} maxLength={SEMINARIANS_FIELD_LIMITS.summary} showCount required />
            </FormSpan>
          </FormGrid>
        </Stack>
      </Form>
    </Modal>
  )
  //#endregion
}
