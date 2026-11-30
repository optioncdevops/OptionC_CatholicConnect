import { useEffect, useMemo } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch } from 'react-hook-form'
import { notify } from '@app/components/feedback'
import { Form, FormCheckbox, FormGrid, FormRequiredNote, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { Stack } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useAssignFormator, useSetYearLevels, useSkipStage } from '../../hooks/useFormation'
import type { FormationAnswer, FormationRow, FormatorValues, SkipValues, YearLevelValues } from '../../types/Formation.types'
import { EMPTY_SKIP_VALUES, PPF_OPTIONS, asStage, yearLevelOptions } from '../../utils/formationUtils'
import { FORMATION_FIELD_LIMITS, formatorSchema, skipSchema, yearLevelSchema } from '../../validators/Formation.validator'
import { FormationDialog } from './FormationDialog'

const TITLE = 'Formation'

/** Set Year Level (Admin): one seminarian, a year level of his stage. */
export function YearLevelModal({ row, answer, onClose }: { row: FormationRow | null; answer: FormationAnswer | undefined; onClose: () => void }) {
  //#region Hooks
  const save = useSetYearLevels()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset } = useForm<YearLevelValues>({ resolver: zodResolver(yearLevelSchema), mode: 'onBlur', defaultValues: { yearLevel: '' } })
  //#endregion

  //#region Effects
  useEffect(() => { if (row) reset({ yearLevel: row.yearLevel }) }, [row, reset])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    if (!row) return
    save.mutate([{ seminarianId: row.id, yearLevel: values.yearLevel }], {
      onSuccess: (result) => { notify.result(TITLE, result); onClose() },
      onError: (e) => { notify.failure(TITLE, e) },
    })
  }, (errors) => { notify.error('Set Year Level', collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Render
  return (
    <FormationDialog id="dlgSetYearLevel" formId="formSetYearLevel" open={row !== null} title="Set Year Level" description={row ? `${row.name} · ${row.stage}` : undefined} saving={save.isPending} onClose={onClose}>
      <Form id="formSetYearLevel" onSubmit={(e) => { void submit(e) }}>
        <FormSelect control={control} id="ddlYearLevel" name="yearLevel" label="Year Level" placeholder="Select year level" options={yearLevelOptions(answer, row?.stage)} searchable={false} clearable={false} required />
      </Form>
    </FormationDialog>
  )
  //#endregion
}

/** Assign Formator (Admin with Formation Decisions): the selected seminarians get one Formator. */
export function BulkAssignModal({ rows, answer, onClose }: { rows: FormationRow[]; answer: FormationAnswer | undefined; onClose: () => void }) {
  //#region Hooks
  const assign = useAssignFormator()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset } = useForm<FormatorValues>({ resolver: zodResolver(formatorSchema), mode: 'onBlur', defaultValues: { formatorId: '' } })
  //#endregion

  //#region Effects
  useEffect(() => { if (rows.length > 0) reset({ formatorId: '' }) }, [rows, reset])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    assign.mutate({ ids: rows.map((row) => row.id), formatorId: toPositiveInt(values.formatorId) ?? 0 }, {
      onSuccess: (result) => { notify.result(TITLE, result); onClose() },
      onError: (e) => { notify.failure(TITLE, e) },
    })
  }, (errors) => { notify.error('Assign Formator', collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Render
  return (
    <FormationDialog id="dlgBulkAssign" formId="formBulkAssign" open={rows.length > 0} title="Assign Formator" description={rows.map((row) => row.name).join(', ')} saving={assign.isPending} saveLabel="Assign" onClose={onClose}>
      <Form id="formBulkAssign" onSubmit={(e) => { void submit(e) }}>
        <FormSelect control={control} id="ddlBulkFormator" name="formatorId" label="Formator" placeholder="Select formator" options={answer?.formators ?? []} required />
      </Form>
    </FormationDialog>
  )
  //#endregion
}

/** Skip A Stage / Start In Another Stage (Admin with Formation Decisions): the target stage, a written reason and the sponsor's approval are all required. */
export function SkipStageModal({ row, answer, onClose }: { row: FormationRow | null; answer: FormationAnswer | undefined; onClose: () => void }) {
  //#region Hooks
  const skip = useSkipStage()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, setValue } = useForm<SkipValues>({ resolver: zodResolver(skipSchema), mode: 'onBlur', defaultValues: EMPTY_SKIP_VALUES })
  const toStage = useWatch({ control, name: 'toStage' })
  const levels = useMemo(() => yearLevelOptions(answer, toStage), [answer, toStage])
  //#endregion

  //#region Effects
  useEffect(() => { if (row) reset(EMPTY_SKIP_VALUES) }, [row, reset])
  useEffect(() => { if (row) setValue('yearLevel', levels[0]?.value ?? '') }, [row, levels, setValue])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    if (!row) return
    skip.mutate({ seminarianId: row.id, toStage: asStage(values.toStage), yearLevel: values.yearLevel, effectiveDate: values.effectiveDate, reason: values.reason.trim(), sponsorApproval: values.sponsorApproval }, {
      onSuccess: (result) => { notify.result(TITLE, result); onClose() },
      onError: (e) => { notify.failure(TITLE, e) },
    })
  }, (errors) => { notify.error('Change Stage Out Of Order', collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Render
  return (
    <FormationDialog id="dlgSkipStage" formId="formSkipStage" open={row !== null} title="Skip A Stage Or Start In Another Stage" description={row ? `${row.name} · now ${row.stage}` : undefined} saving={skip.isPending} size="lg" onClose={onClose}>
      <Form id="formSkipStage" onSubmit={(e) => { void submit(e) }}>
        <Stack gap={3}>
          <Alert tone="warning" title="Out Of Order">Allowed only with a written reason and the sponsor's approval.</Alert>
          <FormRequiredNote placement="inline" />
          <FormGrid cols={3}>
            <FormSelect control={control} id="ddlSkipStage" name="toStage" label="Stage" placeholder="Select stage" options={PPF_OPTIONS.filter((option) => option.value !== row?.stage)} searchable={false} required />
            <FormSelect control={control} id="ddlSkipYearLevel" name="yearLevel" label="Year Level" placeholder="Select year level" options={levels} searchable={false} required />
            <FormTextField control={control} id="dtpSkipEffectiveDate" name="effectiveDate" label="Effective Date" type="date" placeholder="Select effective date" required />
            <FormSpan>
              <FormTextarea control={control} id="txtaSkipReason" name="reason" label="Reason" placeholder="Enter reason" rows={3} maxLength={FORMATION_FIELD_LIMITS.reason} required />
            </FormSpan>
            <FormSpan>
              <FormCheckbox control={control} id="chkSponsorApproval" name="sponsorApproval" label="Sponsor Approval Received" required />
            </FormSpan>
          </FormGrid>
        </Stack>
      </Form>
    </FormationDialog>
  )
  //#endregion
}
