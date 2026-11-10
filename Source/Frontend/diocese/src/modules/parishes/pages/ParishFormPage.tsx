import { useCallback, useMemo, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Plus, Save, X } from 'lucide-react'
import { useForm, useWatch } from 'react-hook-form'
import { useLocation, useNavigate, useParams } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import {
  Form, FormActions, FormGrid, FormMultiSelect, FormRadioGroup, FormSection, FormSelect, FormSpan, FormTextField, FormTextarea,
} from '@app/components/form'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner, Tabs } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { MissionParishGrid } from '../components/MissionParishGrid'
import { asOptions, useStateOptions } from '../hooks/usePlaceOptions'
import { useParish, useParishOptions, useSaveParish } from '../hooks/useParishes'
import { emptyParish, parishSchema, toFormValues, toInput, type ParishFormValues } from '../schema'

const GENDERS = [{ value: '0', label: 'Male' }, { value: '1', label: 'Female' }]

/** Where the page returns after a save or a cancel: the page that opened it (the vicariate edit page), else the parish list. */
const returnPath = (state: unknown) => (typeof state === 'object' && state !== null && 'returnTo' in state && typeof state.returnTo === 'string' && state.returnTo.startsWith('/') ? state.returnTo : '/parishes')

/**
 * Add (`/parishes/new`) and edit (`/parishes/:id/edit`) a parish (legacy `/add-parish-details`, `/edit-parish-details/:id`). An add also
 * creates the parish administrator's login and sets the pastor and clergy; an edit never shows a password and keeps it unless a new one
 * is typed. The edit page lists the parish's mission parishes.
 */
export default function ParishFormPage() {
  const params = useParams()
  const id = params.id ? Number(params.id) : undefined
  const isNew = !id
  const navigate = useNavigate()
  const back = returnPath(useLocation().state)
  const access = useFeatureAccess('/parishes')
  const missionAccess = useFeatureAccess('/mission-parishes')
  const existing = useParish(id)
  const options = useParishOptions()
  const save = useSaveParish(id)
  const pageTitle = id ? 'Edit Parish Details' : 'Add Parish Details'
  const [formError, setFormError] = useState<string>()
  const [tab, setTab] = useState<'history' | 'landmark' | 'notes'>('history')
  const schema = useMemo(() => parishSchema(isNew), [isNew])

  const { control, handleSubmit, setValue, formState: { isSubmitting } } = useForm<ParishFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyParish(),
    values: existing.data ? toFormValues(existing.data) : undefined,
  })
  const countryId = useWatch({ control, name: 'countryId' })
  const stateId = useWatch({ control, name: 'stateId' })
  const clearState = useCallback(() => { setValue('stateId', '', { shouldDirty: true }) }, [setValue])
  const stateOptions = useStateOptions(options.data?.states, countryId, stateId, clearState)

  const submit = handleSubmit(async (values) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toInput(values, isNew)))
      void navigate(back)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  })

  if ((id && existing.isLoading) || options.isLoading) return <PageSpinner />
  if (id && existing.error) return <Alert tone="danger" title={pageTitle}>{errorMessage(existing.error)}</Alert>
  if (options.error) return <Alert tone="danger" title={pageTitle}>{errorMessage(options.error)}</Alert>
  const { vicariates = [], freePastors = [], clergy = [], countries = [], isAutoCode = false } = options.data ?? {}
  const showCode = !isNew || !isAutoCode

  return (
    <Stack gap={6}>
      <PageHeader title={pageTitle} breadcrumbs={[{ label: 'Home', to: '/' }, { label: 'Parish Details', to: '/parishes' }, { label: id ? 'Edit' : 'New' }]} />
      <Form onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={pageTitle}>
        <FormSection title="Basic Information" description={isAutoCode && isNew ? 'The Id is generated when the parish is saved.' : undefined}>
          <FormGrid>
            <Show when={showCode}>
              <FormTextField control={control} name="code" label="Id" required={isNew} disabled={!isNew} maxLength={20} />
            </Show>
            <FormTextField control={control} name="name" label="Name" required maxLength={250} />
            <FormTextField control={control} name="patron" label="Patron" required maxLength={250} />
            <FormSelect control={control} name="vicariateId" label="Vicariate Name" placeholder="Select a vicariate" clearable options={asOptions(vicariates)} />
            <FormTextField control={control} name="startedOn" label="Start Date" type="date" required />
            <FormTextField control={control} name="establishedOn" label="Establishment Date" type="date" required />
            <Show when={isNew}>
              <FormSelect control={control} name="pastorId" label="Pastor" placeholder="Select a pastor" clearable options={asOptions(freePastors)} hint="Only pastors without a parish are listed." />
              <FormMultiSelect control={control} name="associatePastorIds" label="Associate Pastors" placeholder="Select priests" options={asOptions(clergy)} />
              <FormMultiSelect control={control} name="assistantPastorIds" label="Assistant Pastors" placeholder="Select priests" options={asOptions(clergy)} />
            </Show>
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

        <FormSection title="User Account" description={isNew ? 'The login of the parish administrator. It signs in to the Parish portal, not to this portal.' : 'Leave the password empty to keep the current one.'}>
          <FormGrid>
            <FormTextField control={control} name="adminFirstName" label="First Name" required maxLength={100} />
            <FormTextField control={control} name="adminLastName" label="Last Name" required maxLength={100} />
            <FormRadioGroup control={control} name="adminGender" legend="Gender" required inline options={GENDERS} />
            <FormTextField control={control} name="adminEmail" label="Email" type="email" required maxLength={255} autoComplete="off" />
            <FormTextField control={control} name="adminPassword" label={isNew ? 'Password' : 'New Password'} type="password" required={isNew} maxLength={40} autoComplete="new-password" />
            <FormTextField control={control} name="adminConfirmPassword" label="Confirm Password" type="password" required={isNew} maxLength={40} autoComplete="new-password" />
          </FormGrid>
        </FormSection>

        <FormSection title="History And Landmark">
          <Stack gap={3}>
            <Tabs items={[{ key: 'history', label: 'History' }, { key: 'landmark', label: 'Landmark' }, { key: 'notes', label: 'Notes' }]} value={tab} onChange={setTab} />
            <Show when={tab === 'history'}><FormTextarea control={control} name="history" label="History" rows={6} /></Show>
            <Show when={tab === 'landmark'}><FormTextField control={control} name="landmark" label="Landmark" maxLength={255} /></Show>
            <Show when={tab === 'notes'}><FormTextarea control={control} name="notes" label="Notes" rows={6} /></Show>
          </Stack>
        </FormSection>

        <Show when={existing.data}>
          <FormSection title="Mission Parish Details">
            <Stack gap={3}>
              <MissionParishGrid rows={existing.data?.missionParishes ?? []} canOpen={missionAccess.canRead} />
              <Show when={missionAccess.canWrite}>
                <Button variant="outline" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/mission-parishes/new', { state: { mainParishId: id, returnTo: `/parishes/${String(id)}/edit` } }) }}>Add Mission Parish</Button>
              </Show>
            </Stack>
          </FormSection>
        </Show>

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
