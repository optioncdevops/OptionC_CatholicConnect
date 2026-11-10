import { useCallback, useState } from 'react'
import { Save, X } from 'lucide-react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch } from 'react-hook-form'
import { useLocation, useNavigate, useParams } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Form, FormActions, FormGrid, FormSection, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/form'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, PageSpinner, Tabs, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { asOptions, useStateOptions } from '@modules/parishes/hooks/usePlaceOptions'
import { useMissionParish, useMissionParishOptions, useSaveMissionParish } from '../hooks/useMissionParishes'
import { emptyMissionParish, missionParishSchema, toFormValues, toInput, type MissionParishFormValues } from '../schema'

/** What the parish edit page passes when it opens a new mission parish: the parish to preselect and the page to return to. */
const fromState = (state: unknown) => {
  const value = typeof state === 'object' && state !== null ? (state as Record<string, unknown>) : {}
  return {
    mainParishId: typeof value.mainParishId === 'number' ? String(value.mainParishId) : '',
    back: typeof value.returnTo === 'string' && value.returnTo.startsWith('/') ? value.returnTo : '/mission-parishes',
  }
}

/**
 * Add (`/mission-parishes/new`) and edit (`/mission-parishes/:id/edit`) a mission parish (legacy `/add-sub-parish`, `/sub-parish/:id`).
 * The mission parish keeps its own address: choosing a parish no longer overwrites the state and country (a legacy defect).
 */
export default function MissionParishFormPage() {
  const params = useParams()
  const id = params.id ? Number(params.id) : undefined
  const navigate = useNavigate()
  const { mainParishId, back } = fromState(useLocation().state)
  const access = useFeatureAccess('/mission-parishes')
  const existing = useMissionParish(id)
  const options = useMissionParishOptions()
  const save = useSaveMissionParish(id)
  const pageTitle = id ? 'Edit Mission Parish' : 'Add Mission Parish'
  const [formError, setFormError] = useState<string>()
  const [tab, setTab] = useState<'notes' | 'history'>('notes')

  const { control, handleSubmit, setValue, formState: { isSubmitting } } = useForm<MissionParishFormValues>({
    resolver: zodResolver(missionParishSchema),
    defaultValues: emptyMissionParish(mainParishId),
    values: existing.data ? toFormValues(existing.data) : undefined,
  })
  const countryId = useWatch({ control, name: 'countryId' })
  const stateId = useWatch({ control, name: 'stateId' })
  const clearState = useCallback(() => { setValue('stateId', '', { shouldDirty: true }) }, [setValue])
  const stateOptions = useStateOptions(options.data?.states, countryId, stateId, clearState)

  const submit = handleSubmit(async (values) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toInput(values, !id)))
      void navigate(back)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  })

  if ((id && existing.isLoading) || options.isLoading) return <PageSpinner />
  if (id && existing.error) return <Alert tone="danger" title={pageTitle}>{errorMessage(existing.error)}</Alert>
  if (options.error) return <Alert tone="danger" title={pageTitle}>{errorMessage(options.error)}</Alert>
  const { parishes = [], countries = [], isAutoCode = false } = options.data ?? {}
  const showCode = Boolean(id) || !isAutoCode

  return (
    <Stack gap={6}>
      <PageHeader title={pageTitle} breadcrumbs={[{ label: 'Home', to: '/' }, { label: 'Mission Parish Details', to: '/mission-parishes' }, { label: id ? 'Edit' : 'New' }]} />
      <Form onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={pageTitle}>
        <FormSection title="Basic Information" description={isAutoCode && !id ? 'The Id is generated when the mission parish is saved.' : undefined}>
          <FormGrid>
            <Show when={showCode}>
              <FormTextField control={control} name="code" label="Id" required={!id} disabled={Boolean(id)} maxLength={20} />
            </Show>
            <FormTextField control={control} name="name" label="Name" required maxLength={250} />
            <FormSelect control={control} name="mainParishId" label="Parish" required searchable placeholder="Select a parish" options={asOptions(parishes)} />
            <FormTextField control={control} name="patron" label="Patron" required maxLength={250} />
            <FormTextField control={control} name="startedOn" label="Start Date" type="date" required />
            <FormTextField control={control} name="establishedOn" label="Establishment Date" type="date" required />
          </FormGrid>
        </FormSection>

        <FormSection title="Contact Details">
          <FormGrid>
            <FormSpan><FormTextField control={control} name="addressLine1" label="Address Line 1" required maxLength={255} /></FormSpan>
            <FormSpan><FormTextField control={control} name="addressLine2" label="Address Line 2" maxLength={255} /></FormSpan>
            <FormTextField control={control} name="city" label="City" required maxLength={100} />
            <FormSelect control={control} name="countryId" label="Country" required placeholder="Select a country" options={asOptions(countries)} />
            <FormSelect control={control} name="stateId" label="State" required placeholder="Select a state" options={stateOptions} />
            <FormTextField control={control} name="zipCode" label="Zip Code" required placeholder="12345 or 12345-6789" maxLength={10} />
            <FormTextField control={control} name="mobile" label="Mobile Number" type="tel" required maxLength={20} />
            <FormTextField control={control} name="landline" label="Phone (Landline)" type="tel" maxLength={20} />
            <FormTextField control={control} name="email" label="Email" type="email" required maxLength={255} />
            <FormTextField control={control} name="website" label="Website" type="url" placeholder="https://" maxLength={255} />
          </FormGrid>
        </FormSection>

        <FormSection title="Notes And History">
          <Stack gap={3}>
            <Tabs items={[{ key: 'notes', label: 'Notes' }, { key: 'history', label: 'History' }]} value={tab} onChange={setTab} />
            <Show when={tab === 'notes'}><FormTextarea control={control} name="notes" label="Notes" rows={6} /></Show>
            <Show when={tab === 'history'}><FormTextarea control={control} name="history" label="History" rows={6} /></Show>
          </Stack>
        </FormSection>

        <FormActions>
          <Button startIcon={<Icon as={X} />} variant="outline" onClick={() => { void navigate(back) }}>Cancel</Button>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} type="submit" loading={isSubmitting}>{id ? 'Save Changes' : 'Save'}</Button>
          </Show>
        </FormActions>
      </Form>
    </Stack>
  )
}
