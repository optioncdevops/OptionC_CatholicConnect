import { useMemo, useState } from 'react'
import { Clock, Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSpan, FormSwitch, FormTextField, FormTextarea } from '@app/components/formControls'
import { Row, Show } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCloneWorshipService, useCreateWorshipService, useUpdateWorshipService } from '../../hooks/useWorshipPlanner'
import type { WorshipService, WorshipServiceFormValues, WorshipSetting } from '../../types/WorshipPlanner.types'
import { defaultTimes, emptyWorshipService, hasDefaults, toWorshipServiceFormValues, toWorshipServiceInput } from '../../utils/worshipPlannerUtils'
import { WORSHIP_FIELD_LIMITS, worshipServiceSchema } from '../../validators/WorshipPlanner.validator'

export interface WorshipServiceDetailsFormProps {
  mode: 'add' | 'edit' | 'clone'
  /** The edited service, or the source of a copy. */
  service?: WorshipService
  sourceId?: number
  defaults?: WorshipSetting
  canWrite: boolean
  pageTitle: string
}

/**
 * The Service Details form (legacy "Service Details") in three sections: the title, the date, the place and Use As A Template (a saved service only, P50); the start
 * and end times (the default times of the settings applied on request, P48); and the worship schedule. A new service or a copy opens on its own edit page after the save.
 */
export function WorshipServiceDetailsForm({ mode, service, sourceId, defaults, canWrite, pageTitle }: WorshipServiceDetailsFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const create = useCreateWorshipService()
  const update = useUpdateWorshipService()
  const clone = useCloneWorshipService()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const values = useMemo(() => (service ? toWorshipServiceFormValues(service, mode === 'clone') : undefined), [service, mode])
  const { control, handleSubmit, getValues, setValue, formState: { isSubmitting } } = useForm<WorshipServiceFormValues>({
    resolver: zodResolver(worshipServiceSchema),
    defaultValues: values ?? emptyWorshipService(),
  })
  //#endregion

  //#region Handlers
  const applyDefaults = (special: boolean) => {
    const times = defaultTimes(defaults, getValues('serviceDate'), 'mass', special)
    setValue('startsAt', times.startsAt, { shouldValidate: true })
    setValue('endsAt', times.endsAt, { shouldValidate: true })
  }

  const handleValid = async (v: WorshipServiceFormValues) => {
    setFormError(undefined)
    try {
      if (mode === 'edit' && service) {
        notify.result(pageTitle, await update.mutateAsync({ ...toWorshipServiceInput(v), id: service.id, isTemplate: v.isTemplate }))
        return
      }
      const created = mode === 'clone' && sourceId !== undefined
        ? await clone.mutateAsync({ ...toWorshipServiceInput(v), sourceId })
        : await create.mutateAsync(toWorshipServiceInput(v))
      notify.result(pageTitle, created)
      void navigate('/edit-worship-service', { state: { id: created.data, tab: mode === 'clone' ? 'schedules' : 'teams' }, replace: true })
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<WorshipServiceFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formWorshipService" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRequiredNote id="txtRequiredNote" />
      <FormSection id="sectionWorshipService" title="Service Details">
        <FormGrid>
          <FormTextField control={control} id="txtServiceTitle" name="title" label="Service Title" required autoFocus placeholder="Enter service title" maxLength={WORSHIP_FIELD_LIMITS.serviceTitle} disabled={!canWrite} />
          <FormTextField control={control} id="dtpServiceDate" name="serviceDate" label="Date Of Service" type="date" required placeholder="Select date of service" disabled={!canWrite} />
          <FormTextField control={control} id="txtServicePlace" name="place" label="Place" required placeholder="Enter place" maxLength={WORSHIP_FIELD_LIMITS.place} disabled={!canWrite} />
          <Show when={mode === 'edit'}>
            <FormSpan>
              <FormSwitch control={control} id="chkUseAsTemplate" name="isTemplate" label="Use As A Template" description="A template is listed on the Templates page and can be copied into a new service." disabled={!canWrite} />
            </FormSpan>
          </Show>
        </FormGrid>
      </FormSection>

      <FormSection id="sectionWorshipServiceTime" title="Service Time">
        <FormGrid>
          <FormTextField control={control} id="txtServiceStartsAt" name="startsAt" label="Service Start Time" type="time" required placeholder="Select service start time" disabled={!canWrite} />
          <FormTextField control={control} id="txtServiceEndsAt" name="endsAt" label="Service End Time" type="time" required placeholder="Select service end time" disabled={!canWrite} />
          <Show when={canWrite && hasDefaults(defaults)}>
            <FormSpan>
              <Row gap={2} wrap>
                <Button id="btnApplyDefaultTimes" variant="outline" startIcon={<Icon as={Clock} />} onClick={() => { applyDefaults(false) }}>Apply Default Times</Button>
                <Button id="btnApplySpecialDayTimes" variant="outline" startIcon={<Icon as={Clock} />} onClick={() => { applyDefaults(true) }}>Apply Special Day Times</Button>
              </Row>
            </FormSpan>
          </Show>
        </FormGrid>
      </FormSection>

      <FormSection id="sectionWorshipSchedule" title="Schedule Notes">
        <FormTextarea control={control} id="txtaWorshipSchedule" name="scheduleMemo" label="Worship Schedule" placeholder="Enter worship schedule" rows={6} maxLength={WORSHIP_FIELD_LIMITS.scheduleMemo} disabled={!canWrite} />
      </FormSection>
      <FormActions>
        <Show when={canWrite}>
          <Button startIcon={<Icon as={Save} />} id="btnSaveWorshipService" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        </Show>
        <Button startIcon={<Icon as={X} />} id="btnCancelWorshipService" variant="outline" onClick={() => { void navigate('/worship-services') }} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}