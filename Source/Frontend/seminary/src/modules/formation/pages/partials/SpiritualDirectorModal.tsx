import { useEffect } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch } from 'react-hook-form'
import { notify } from '@app/components/feedback'
import { Form, FormGrid, FormRequiredNote, FormSelect, FormSpan, FormTextField } from '@app/components/formControls'
import { Show, Stack } from '@app/components/layout'
import { Alert, Badge } from '@app/components/ui'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useSaveSpiritualDirector } from '../../hooks/useFormation'
import type { FormationLookups, FormationRow, SpiritualDirectorValues } from '../../types/Formation.types'
import { staffOptions } from '../../utils/formationUtils'
import { FORMATION_FIELD_LIMITS, spiritualDirectorSchema } from '../../validators/Formation.validator'
import { FormationDialog } from './FormationDialog'

/** Record Spiritual Director (Admin): the name, or a staff member, and the dates. Nothing else is stored; a staff member is excluded from his evaluations and votes. */
export function SpiritualDirectorModal({ row, lookups, onClose }: { row: FormationRow | null; lookups: FormationLookups | undefined; onClose: () => void }) {
  //#region Hooks
  const record = useSaveSpiritualDirector()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset } = useForm<SpiritualDirectorValues>({ resolver: zodResolver(spiritualDirectorSchema), mode: 'onBlur', defaultValues: { staffId: '', name: '', start: todayIsoDate(), end: '' } })
  const staffId = useWatch({ control, name: 'staffId' })
  //#endregion

  //#region Effects
  useEffect(() => { if (row) reset({ staffId: '', name: row.spiritualDirector ?? '', start: todayIsoDate(), end: '' }) }, [row, reset])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    if (!row) return
    const staff = toPositiveInt(values.staffId) ?? null
    record.mutate({ seminarianId: row.id, staffId: staff, directorName: staff ? null : values.name.trim(), fromDate: values.start, toDate: values.end === '' ? null : values.end }, {
      onSuccess: (result) => { notify.result('Formation', result); onClose() },
      onError: (e) => { notify.failure('Formation', e) },
    })
  }, (errors) => { notify.error('Record Spiritual Director', collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Render
  return (
    <FormationDialog id="dlgSpiritualDirector" formId="formSpiritualDirector" open={row !== null} title="Record Spiritual Director" description={row?.name} saving={record.isPending} size="lg" onClose={onClose}>
      <Form id="formSpiritualDirector" onSubmit={(e) => { void submit(e) }}>
        <Stack gap={3}>
          <Alert tone="info" title="Name And Dates Only">Only the name and dates are stored. A staff member recorded here is automatically excluded from this seminarian's evaluations and votes.</Alert>
          <FormRequiredNote placement="inline" />
          <FormGrid cols={2}>
            <FormSelect control={control} id="ddlDirectorStaff" name="staffId" label="Staff Member" placeholder="Select staff member" options={staffOptions(lookups)} hint="Pick a staff member, or type the name of someone outside the staff." />
            <Show when={staffId === ''}>
              <FormTextField control={control} id="txtDirectorName" name="name" label="Name" placeholder="Enter name" maxLength={FORMATION_FIELD_LIMITS.name} autoFocus required />
            </Show>
            <Show when={staffId !== ''}>
              <FormSpan><Badge tone="warning" dot>Will Be Excluded From Evaluation</Badge></FormSpan>
            </Show>
            <FormTextField control={control} id="dtpDirectorStart" name="start" label="Start Date" type="date" placeholder="Select start date" required />
            <FormTextField control={control} id="dtpDirectorEnd" name="end" label="End Date" type="date" placeholder="Select end date" />
          </FormGrid>
        </Stack>
      </Form>
    </FormationDialog>
  )
  //#endregion
}
