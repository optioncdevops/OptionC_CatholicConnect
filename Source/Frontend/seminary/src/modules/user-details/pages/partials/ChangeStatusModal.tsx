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
import { PATH_OPTIONS, allowedChanges, changeOptions, emptyChangeStatus, fullName, reasonOptions, statusLabel, toChangeStatusInput } from '../../utils/seminariansUtils'
import { CHANGE_TYPE, SEMINARIANS_FIELD_LIMITS, changeStatusSchema } from '../../validators/Seminarians.validator'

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
  const changes = useMemo(() => allowedChanges(profile), [profile])
  const firstChange = changes[0]
  const { control, handleSubmit, reset } = useForm<ChangeStatusValues>({ resolver: zodResolver(changeStatusSchema), mode: 'onBlur', defaultValues: emptyChangeStatus(firstChange) })
  const changeType = useWatch({ control, name: 'changeType' })
  const notContinuing = useWatch({ control, name: 'notContinuing' })
  const reasons = useMemo(
    () => ([CHANGE_TYPE.leave, CHANGE_TYPE.withdrawal, CHANGE_TYPE.dismissal].map(String).includes(changeType) ? reasonOptions(lookups?.reasons ?? [], changeType) : []),
    [lookups, changeType],
  )
  const seminaries = useMemo(() => (lookups?.seminaries ?? []).map((item) => ({ value: String(item.id), label: item.name })), [lookups])
  //#endregion

  //#region Effects
  useEffect(() => {
    if (!open) return
    reset(emptyChangeStatus(firstChange))
    setError(undefined)
  }, [open, firstChange, reset])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    setError(undefined)
    change.mutate(toChangeStatusInput(profile.id, values), {
      onSuccess: (result) => { notify.result(TITLE, result); onClose() },
      onError: (e) => { setError(errorMessage(e)) },
    })
  }, (errors) => { notify.error(TITLE, collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Render
  const transition = changeType === String(CHANGE_TYPE.transition)
  return (
    <Modal
      id="dlgChangeStatus"
      open={open}
      onClose={onClose}
      title={`${TITLE} · ${fullName(profile)}`}
      description={`Now ${statusLabel(profile.status, profile.leaveSponsorApproval === 1)}. The sponsor is notified of the change.`}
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
            <FormSelect control={control} id="ddlStatusChange" name="changeType" label="Change" placeholder="Select change" options={changeOptions(changes)} searchable={false} clearable={false} required />
            <FormTextField control={control} id="dtpEffectiveDate" name="effectiveDate" label="Effective Date" type="date" placeholder="Select effective date" autoFocus required />
            <Show when={reasons.length > 0}>
              <FormSelect control={control} id="ddlReasonCategory" name="reasonId" label="Reason Category" placeholder="Select reason category" options={reasons} searchable={false} required />
            </Show>
            <Show when={changeType === String(CHANGE_TYPE.leave)}>
              <FormTextField control={control} id="dtpExpectedReturn" name="expectedReturn" label="Expected Return Date" type="date" placeholder="Select expected return date" required />
              <FormSpan>
                <Alert tone="info" title="Requires Sponsor Approval">The status shows "Leave - Awaiting Sponsor" until the sponsor approves it. Days of leave do not count as time in stage.</Alert>
              </FormSpan>
            </Show>
            <Show when={transition}>
              <FormCheckbox control={control} id="chkNotContinuing" name="notContinuing" label="Not Continuing" hint="He does not continue in a seminary; the record closes." />
              <Show when={!notContinuing}>
                <FormSelect control={control} id="ddlToSeminary" name="toSeminaryId" label="To Seminary" placeholder="Select to seminary" options={seminaries} required />
                <FormSelect control={control} id="ddlNewPath" name="newPath" label="New Path" placeholder="Select new path" options={PATH_OPTIONS} searchable={false} required />
                <FormCheckbox control={control} id="chkCompletedMinor" name="completed" label="Completed Minor Seminary" />
                <FormSpan>
                  <FormTextarea control={control} id="txtaRecommendation" name="recommendation" label="Recommendation" placeholder="Enter recommendation" rows={2} maxLength={SEMINARIANS_FIELD_LIMITS.recommendation} />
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
