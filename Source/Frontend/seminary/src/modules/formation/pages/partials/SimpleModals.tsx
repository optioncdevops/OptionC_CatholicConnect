import { useEffect, useMemo } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch } from 'react-hook-form'
import { notify } from '@app/components/feedback'
import { Form, FormGrid, FormRequiredNote, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { Stack } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useAssignFormator, useSaveYearLevels, useSkipStage } from '../../hooks/useFormation'
import type { FormationLookups, FormationRow, FormatorValues, SkipValues, YearLevelValues } from '../../types/Formation.types'
import { emptySkipValues, formatorOptions, ppfOptions, yearLevelOptions } from '../../utils/formationUtils'
import { FORMATION_FIELD_LIMITS, formatorSchema, skipSchema, yearLevelSchema } from '../../validators/Formation.validator'
import { FormationDialog } from './FormationDialog'

const TITLE = 'Formation'

/** Set Year Level (Admin): one seminarian, a year level of his stage. */
export function YearLevelModal({ row, lookups, onClose }: { row: FormationRow | null; lookups: FormationLookups | undefined; onClose: () => void }) {
  //#region Hooks
  const save = useSaveYearLevels()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset } = useForm<YearLevelValues>({ resolver: zodResolver(yearLevelSchema), mode: 'onBlur', defaultValues: { yearLevelId: '' } })
  //#endregion

  //#region Effects
  useEffect(() => { if (row) reset({ yearLevelId: row.yearLevelId ? String(row.yearLevelId) : '' }) }, [row, reset])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    if (!row) return
    save.mutate([{ seminarianId: row.id, yearLevelId: toPositiveInt(values.yearLevelId) ?? 0 }], {
      onSuccess: (result) => { notify.result(TITLE, result); onClose() },
      onError: (e) => { notify.failure(TITLE, e) },
    })
  }, (errors) => { notify.error('Set Year Level', collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Render
  return (
    <FormationDialog id="dlgSetYearLevel" formId="formSetYearLevel" open={row !== null} title="Set Year Level" description={row ? `${row.name} · ${row.stageName ?? '-'}` : undefined} saving={save.isPending} onClose={onClose}>
      <Form id="formSetYearLevel" onSubmit={(e) => { void submit(e) }}>
        <FormSelect control={control} id="ddlYearLevel" name="yearLevelId" label="Year Level" placeholder="Select year level" options={yearLevelOptions(lookups, row?.stageId ?? -1)} searchable={false} clearable={false} required />
      </Form>
    </FormationDialog>
  )
  //#endregion
}

/** Assign Formator (Admin with Formation Decisions): the selected seminarians get one Formator from a day. */
export function BulkAssignModal({ rows, lookups, onClose }: { rows: FormationRow[]; lookups: FormationLookups | undefined; onClose: () => void }) {
  //#region Hooks
  const assign = useAssignFormator()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset } = useForm<FormatorValues>({ resolver: zodResolver(formatorSchema), mode: 'onBlur', defaultValues: { formatorId: '', fromDate: todayIsoDate() } })
  //#endregion

  //#region Effects
  useEffect(() => { if (rows.length > 0) reset({ formatorId: '', fromDate: todayIsoDate() }) }, [rows, reset])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    assign.mutate({ seminarianIds: rows.map((row) => row.id), staffId: toPositiveInt(values.formatorId) ?? 0, fromDate: values.fromDate }, {
      onSuccess: (result) => { notify.result(TITLE, result); onClose() },
      onError: (e) => { notify.failure(TITLE, e) },
    })
  }, (errors) => { notify.error('Assign Formator', collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Render
  return (
    <FormationDialog id="dlgBulkAssign" formId="formBulkAssign" open={rows.length > 0} title="Assign Formator" description={rows.map((row) => row.name).join(', ')} saving={assign.isPending} saveLabel="Assign" onClose={onClose}>
      <Form id="formBulkAssign" onSubmit={(e) => { void submit(e) }}>
        <FormGrid cols={2}>
          <FormSelect control={control} id="ddlBulkFormator" name="formatorId" label="Formator" placeholder="Select formator" options={formatorOptions(lookups)} required />
          <FormTextField control={control} id="dtpFormatorFrom" name="fromDate" label="From Date" type="date" placeholder="Select from date" required />
        </FormGrid>
      </Form>
    </FormationDialog>
  )
  //#endregion
}

/** Skip A Stage / Start In Another Stage (Admin with Formation Decisions): the target stage, a written reason and who approved it for the sponsor, and when. */
export function SkipStageModal({ row, lookups, onClose }: { row: FormationRow | null; lookups: FormationLookups | undefined; onClose: () => void }) {
  //#region Hooks
  const skip = useSkipStage()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, setValue } = useForm<SkipValues>({ resolver: zodResolver(skipSchema), mode: 'onBlur', defaultValues: emptySkipValues() })
  const stageId = useWatch({ control, name: 'stageId' })
  const levels = useMemo(() => yearLevelOptions(lookups, toPositiveInt(stageId) ?? -1), [lookups, stageId])
  //#endregion

  //#region Effects
  useEffect(() => { if (row) reset(emptySkipValues()) }, [row, reset])
  useEffect(() => { if (row) setValue('yearLevelId', levels[0]?.value ?? '') }, [row, levels, setValue])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    if (!row) return
    skip.mutate({
      seminarianId: row.id, stageId: toPositiveInt(values.stageId) ?? 0, yearLevelId: toPositiveInt(values.yearLevelId) ?? null, effectiveDate: values.effectiveDate,
      reason: values.reason.trim(), sponsorApprovedBy: values.sponsorApprovedBy.trim(), sponsorApprovedOn: values.sponsorApprovedOn,
    }, {
      onSuccess: (result) => { notify.result(TITLE, result); onClose() },
      onError: (e) => { notify.failure(TITLE, e) },
    })
  }, (errors) => { notify.error('Change Stage Out Of Order', collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Render
  return (
    <FormationDialog id="dlgSkipStage" formId="formSkipStage" open={row !== null} title="Skip A Stage Or Start In Another Stage" description={row ? `${row.name} · now ${row.stageName ?? '-'}` : undefined} saving={skip.isPending} size="lg" onClose={onClose}>
      <Form id="formSkipStage" onSubmit={(e) => { void submit(e) }}>
        <Stack gap={3}>
          <Alert tone="warning" title="Out Of Order">Allowed only with a written reason and the sponsor's approval.</Alert>
          <FormRequiredNote placement="inline" />
          <FormGrid cols={3}>
            <FormSelect control={control} id="ddlSkipStage" name="stageId" label="Stage" placeholder="Select stage" options={ppfOptions(lookups, row?.stageId)} searchable={false} required />
            <FormSelect control={control} id="ddlSkipYearLevel" name="yearLevelId" label="Year Level" placeholder="Select year level" options={levels} searchable={false} />
            <FormTextField control={control} id="dtpSkipEffectiveDate" name="effectiveDate" label="Effective Date" type="date" placeholder="Select effective date" required />
            <FormSpan>
              <FormTextarea control={control} id="txtaSkipReason" name="reason" label="Reason" placeholder="Enter reason" rows={3} maxLength={FORMATION_FIELD_LIMITS.reason} required />
            </FormSpan>
            <FormTextField control={control} id="txtSponsorApprovedBy" name="sponsorApprovedBy" label="Sponsor Approved By" placeholder="Enter sponsor approved by" maxLength={FORMATION_FIELD_LIMITS.name} required />
            <FormTextField control={control} id="dtpSponsorApprovedOn" name="sponsorApprovedOn" label="Sponsor Approved On" type="date" placeholder="Select sponsor approved on" required />
          </FormGrid>
        </Stack>
      </Form>
    </FormationDialog>
  )
  //#endregion
}
