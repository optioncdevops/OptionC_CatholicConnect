import { useEffect } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Archive, GraduationCap, Save, X } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormSection, FormTextField } from '@app/components/formControls'
import { Button, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSettingsChange } from '../../hooks/useSettings'
import { settingsService } from '../../services/settingsService'
import type { PrerequisiteValues, Prerequisites, RetentionValues } from '../../types/Settings.types'
import { SETTINGS_FIELD_LIMITS, prerequisiteSchema, retentionSchema } from '../../validators/Settings.validator'

/** Theology Prerequisites: the philosophy and undergraduate theology credit hours needed before Configuration (the Phase 5 stage check reads them). */
export function PrerequisitesTab({ value }: { value: Prerequisites }) {
  //#region Hooks
  const save = useSettingsChange((input: Prerequisites) => settingsService.savePrerequisites(input))
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, formState: { isDirty } } = useForm<PrerequisiteValues>({ resolver: zodResolver(prerequisiteSchema), mode: 'onBlur', defaultValues: value })
  //#endregion

  //#region Effects
  useEffect(() => { reset(value) }, [value, reset])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    save.mutate({ philosophyCredits: values.philosophyCredits ?? 0, theologyCredits: values.theologyCredits ?? 0 }, {
      onSuccess: (result) => { notify.result('Theology Prerequisites', result) },
      onError: (e) => { notify.failure('Theology Prerequisites', e) },
    })
  }, (errors) => { notify.error('Theology Prerequisites', collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Render
  return (
    <Form id="formPrerequisites" onSubmit={(e) => { void submit(e) }} dirty={isDirty} submitting={save.isPending}>
      <FormSection id="sectionPrerequisites" title="Theology Prerequisites" description="Needed before a seminarian moves from Discipleship to Configuration." icon={<Icon as={GraduationCap} />}>
        <FormGrid cols={2}>
          <FormTextField control={control} id="txtPhilosophyCredits" name="philosophyCredits" label="Philosophy Credit Hours" type="number" placeholder="Enter philosophy credit hours" min={SETTINGS_FIELD_LIMITS.creditsMin} max={SETTINGS_FIELD_LIMITS.creditsMax} endSymbol="Credits" autoFocus required />
          <FormTextField control={control} id="txtTheologyCredits" name="theologyCredits" label="Undergraduate Theology Credit Hours" type="number" placeholder="Enter undergraduate theology credit hours" min={SETTINGS_FIELD_LIMITS.creditsMin} max={SETTINGS_FIELD_LIMITS.creditsMax} endSymbol="Credits" required />
        </FormGrid>
      </FormSection>
      <FormActions variant="inline">
        <Button id="btnSavePrerequisites" type="submit" startIcon={<Icon as={Save} />} loading={save.isPending}>Save</Button>
        <Button id="btnCancelPrerequisites" variant="outline" startIcon={<Icon as={X} />} onClick={() => { reset(value) }}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/** Data Retention: how many years a closed record is kept before it is deleted. */
export function RetentionTab({ years }: { years: number }) {
  //#region Hooks
  const save = useSettingsChange((value: number) => settingsService.saveRetention(value))
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, formState: { isDirty } } = useForm<RetentionValues>({ resolver: zodResolver(retentionSchema), mode: 'onBlur', defaultValues: { retentionYears: years } })
  //#endregion

  //#region Effects
  useEffect(() => { reset({ retentionYears: years }) }, [years, reset])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    save.mutate(values.retentionYears ?? years, {
      onSuccess: (result) => { notify.result('Data Retention', result) },
      onError: (e) => { notify.failure('Data Retention', e) },
    })
  }, (errors) => { notify.error('Data Retention', collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Render
  return (
    <Form id="formRetention" onSubmit={(e) => { void submit(e) }} dirty={isDirty} submitting={save.isPending}>
      <FormSection id="sectionRetention" title="Data Retention" description="Closed records (returned applications, closed responses, ended staff) are deleted after this time." icon={<Icon as={Archive} />}>
        <FormGrid cols={2}>
          <FormTextField control={control} id="txtRetentionYears" name="retentionYears" label="Keep Closed Records For" type="number" placeholder="Enter years" min={SETTINGS_FIELD_LIMITS.retentionMin} max={SETTINGS_FIELD_LIMITS.retentionMax} endSymbol="Years" autoFocus required />
        </FormGrid>
      </FormSection>
      <FormActions variant="inline">
        <Button id="btnSaveRetention" type="submit" startIcon={<Icon as={Save} />} loading={save.isPending}>Save</Button>
        <Button id="btnCancelRetention" variant="outline" startIcon={<Icon as={X} />} onClick={() => { reset({ retentionYears: years }) }}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}
