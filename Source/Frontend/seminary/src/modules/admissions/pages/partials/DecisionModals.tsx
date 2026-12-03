import { useEffect, useMemo } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch } from 'react-hook-form'
import { Check, Undo2, X } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Form, FormGrid, FormRequiredNote, FormSelect, FormTextField, FormTextarea } from '@app/components/formControls'
import { Stack } from '@app/components/layout'
import { Alert, Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useAcceptApplication, useAdmissionLookups, useReturnApplication } from '../../hooks/useAdmissions'
import type { AcceptValues, Application, ReasonValues } from '../../types/Admissions.types'
import { asksOtherStage, stageOptions, toAcceptInput, toAcceptValues } from '../../utils/admissionsUtils'
import { ADMISSIONS_FIELD_LIMITS, acceptSchema, returnSchema } from '../../validators/Admissions.validator'

const TITLE = 'Review Application'

interface DecisionModalProps {
  application: Application
  applicant: string
  open: boolean
  onClose: () => void
}

/**
 * Accept: the start date, the starting stage (Propaedeutic; the Minor Seminary pathway for a minor seminarian; another stage only when the application
 * asked for it with a reason), the year level and, optionally, the Formator. The man becomes a seminarian of this seminary and the sponsor is notified.
 */
export function AcceptModal({ application, applicant, open, onClose }: DecisionModalProps) {
  //#region Hooks
  const { data: lookups } = useAdmissionLookups()
  const accept = useAcceptApplication()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, setValue } = useForm<AcceptValues>({ resolver: zodResolver(acceptSchema), mode: 'onBlur', defaultValues: toAcceptValues(application) })
  const stage = useWatch({ control, name: 'stage' })
  const yearLevels = useMemo(() => (lookups?.yearLevels ?? []).filter((level) => String(level.stageId) === stage).map((level) => ({ value: String(level.id), label: level.name })), [lookups, stage])
  const formators = useMemo(() => (lookups?.formators ?? []).map((item) => ({ value: String(item.id), label: item.name })), [lookups])
  //#endregion

  //#region Effects
  useEffect(() => { if (open) reset(toAcceptValues(application)) }, [open, application, reset])
  // A new stage offers only its own year levels; the first one is picked (also when the dialog opens, after the reset above).
  useEffect(() => { if (open) setValue('yearLevel', yearLevels[0]?.value ?? '') }, [open, yearLevels, setValue])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    accept.mutate(toAcceptInput(application.id, values), {
      onSuccess: (result) => { notify.result(TITLE, result); onClose() },
      onError: (e) => { notify.failure(TITLE, e) },
    })
  }, (errors) => { notify.error('Accept Application', collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgAcceptApplication"
      open={open}
      onClose={onClose}
      title="Accept Application"
      description={`${applicant} becomes a seminarian of this seminary; ${application.sponsorName ?? 'the sponsor'} is notified.`}
      footer={(
        <>
          <Button id="btnConfirmAccept" type="submit" form="formAccept" variant="success" startIcon={<Icon as={Check} />} loading={accept.isPending}>Accept</Button>
          <Button id="btnCancelAccept" variant="outline" startIcon={<Icon as={X} />} disabled={accept.isPending} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Form id="formAccept" onSubmit={(e) => { void submit(e) }}>
        <Stack gap={3}>
          <FormRequiredNote placement="inline" />
          {asksOtherStage(application) ? <Alert tone="info" title="Starting Stage Other Than Propaedeutic">{application.startStageReason}</Alert> : null}
          <FormGrid cols={2}>
            <FormTextField control={control} id="dtpAcceptStartDate" name="startDate" label="Start Date" type="date" placeholder="Select start date" autoFocus required />
            <FormSelect control={control} id="ddlStartingStage" name="stage" label="Starting Stage" placeholder="Select starting stage" options={stageOptions(application)} searchable={false} clearable={false} required />
            <FormSelect control={control} id="ddlAcceptYearLevel" name="yearLevel" label="Year Level" placeholder="Select year level" options={yearLevels} searchable={false} required />
            <FormSelect control={control} id="ddlAssignFormator" name="formatorId" label="Assign Formator Now" placeholder="Select formator" options={formators} hint="Can also be assigned later on Formation." />
          </FormGrid>
        </Stack>
      </Form>
    </Modal>
  )
  //#endregion
}

/** Return With Reason: the application goes back to the sponsor with the reason; it can no longer be accepted. */
export function ReturnModal({ application, applicant, open, onClose }: DecisionModalProps) {
  //#region Hooks
  const returnApplication = useReturnApplication()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset } = useForm<ReasonValues>({ resolver: zodResolver(returnSchema), mode: 'onBlur', defaultValues: { reason: '' } })
  //#endregion

  //#region Effects
  useEffect(() => { if (open) reset({ reason: '' }) }, [open, reset])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    returnApplication.mutate({ id: application.id, reason: values.reason.trim() }, {
      onSuccess: (result) => { notify.result(TITLE, result); onClose() },
      onError: (e) => { notify.failure(TITLE, e) },
    })
  }, (errors) => { notify.error('Return With Reason', collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgReturnApplication"
      open={open}
      onClose={onClose}
      title="Return With Reason"
      description={`The application of ${applicant} goes back to ${application.sponsorName ?? 'the sponsor'}.`}
      footer={(
        <>
          <Button id="btnConfirmReturn" type="submit" form="formReturn" variant="danger" startIcon={<Icon as={Undo2} />} loading={returnApplication.isPending}>Return</Button>
          <Button id="btnCancelReturn" variant="outline" startIcon={<Icon as={X} />} disabled={returnApplication.isPending} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Form id="formReturn" onSubmit={(e) => { void submit(e) }}>
        <FormTextarea control={control} id="txtaReturnReason" name="reason" label="Reason" placeholder="Enter reason" rows={4} maxLength={ADMISSIONS_FIELD_LIMITS.returnReason} showCount required />
      </Form>
    </Modal>
  )
  //#endregion
}
