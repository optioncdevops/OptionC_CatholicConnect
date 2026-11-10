import { useEffect, useState } from 'react'
import { Save } from 'lucide-react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Form, FormActions, FormGrid, FormSection, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/form'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, PageSpinner, Tabs, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import type { LookupOption } from '@app/types/diocese'
import { useDioceseOptions, useDioceseProfile, useUpdateDiocese } from '../hooks/useDiocese'
import { dioceseSchema, toFormValues, toInput, type DioceseFormValues } from '../schema'

const PAGE_TITLE = 'Diocese Details'
const asOptions = (list: LookupOption[]) => list.map((item) => ({ value: String(item.id), label: item.name }))

/** The signed-in user's diocese (legacy `/diocese-details`): edit only, the diocese is the one in the user's token. */
export default function DioceseDetailsPage() {
  const access = useFeatureAccess('/diocese')
  const profile = useDioceseProfile()
  const options = useDioceseOptions()
  const save = useUpdateDiocese()
  const [formError, setFormError] = useState<string>()
  const [tab, setTab] = useState<'history' | 'notes'>('history')

  const { control, handleSubmit, setValue, formState: { isSubmitting } } = useForm<DioceseFormValues>({
    resolver: zodResolver(dioceseSchema),
    values: profile.data ? toFormValues(profile.data) : undefined,
  })
  const countryId = useWatch({ control, name: 'countryId' })
  const stateId = useWatch({ control, name: 'stateId' })
  const states = options.data?.states

  // A state belongs to one country: when the country changes, a state of another country is cleared.
  useEffect(() => {
    if (stateId && states && !states.some((state) => String(state.id) === stateId && String(state.countryId) === countryId)) setValue('stateId', '', { shouldDirty: true })
  }, [countryId, stateId, states, setValue])

  const submit = handleSubmit(async (values) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await save.mutateAsync(toInput(values)))
    } catch (e) {
      setFormError(errorMessage(e))
    }
  })

  if (profile.isLoading || options.isLoading) return <PageSpinner />
  if (profile.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(profile.error)}</Alert>
  if (options.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>
  const { bishops = [], priests = [], countries = [] } = options.data ?? {}
  const stateOptions = asOptions((states ?? []).filter((state) => String(state.countryId) === countryId))

  return (
    <Stack gap={6}>
      <PageHeader title={PAGE_TITLE} breadcrumbs={[{ label: 'Home', to: '/' }, { label: PAGE_TITLE }]} />
      <Form onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={PAGE_TITLE}>
        <FormSection title="Basic Information">
          <FormGrid>
            <FormTextField control={control} name="code" label="Id" disabled />
            <FormTextField control={control} name="name" label="Diocese Name" required maxLength={250} />
            <FormTextField control={control} name="motto" label="Motto" maxLength={50} />
            <FormSelect control={control} name="bishopId" label="Bishop" placeholder="Select a bishop" options={asOptions(bishops)} />
            <FormSelect control={control} name="bishopSecretaryId" label="Bishop's Secretary" placeholder="Select a priest" options={asOptions(priests)} />
            <FormSelect control={control} name="vicarGeneralId" label="Vicar General" placeholder="Select a priest" options={asOptions(priests)} />
            <FormSelect control={control} name="administratorId" label="Administrator" placeholder="Select a bishop" options={asOptions(bishops)} />
            <FormTextField control={control} name="startedOn" label="Start Date" type="date" required />
            <FormTextField control={control} name="establishedOn" label="Establishment Date" type="date" required />
          </FormGrid>
        </FormSection>

        <FormSection title="Address Details">
          <FormGrid>
            <FormSpan><FormTextField control={control} name="addressLine1" label="Address Line 1" required maxLength={255} /></FormSpan>
            <FormSpan><FormTextField control={control} name="addressLine2" label="Address Line 2" maxLength={255} /></FormSpan>
            <FormTextField control={control} name="city" label="City" required maxLength={50} />
            <FormSelect control={control} name="countryId" label="Country" required placeholder="Select a country" options={asOptions(countries)} />
            <FormSelect control={control} name="stateId" label="State" required placeholder="Select a state" options={stateOptions} />
            <FormTextField control={control} name="zipCode" label="Zip Code" required placeholder="12345 or 12345-6789" maxLength={10} />
            <FormTextField control={control} name="email" label="Email" type="email" required maxLength={255} />
            <FormTextField control={control} name="mobile" label="Mobile Number" type="tel" required maxLength={20} />
            <FormTextField control={control} name="phone" label="Phone (Landline)" type="tel" maxLength={20} />
            <FormTextField control={control} name="fax" label="Fax" maxLength={15} />
            <FormSpan><FormTextField control={control} name="website" label="Website" type="url" placeholder="https://" maxLength={255} /></FormSpan>
          </FormGrid>
        </FormSection>

        <FormSection title="History And Notes">
          <Stack gap={3}>
            <Tabs items={[{ key: 'history', label: 'History' }, { key: 'notes', label: 'Notes' }]} value={tab} onChange={setTab} />
            <Show when={tab === 'history'}><FormTextarea control={control} name="history" label="History" rows={6} /></Show>
            <Show when={tab === 'notes'}><FormTextarea control={control} name="notes" label="Notes" rows={6} /></Show>
          </Stack>
        </FormSection>

        <Show when={access.canWrite}>
          <FormActions>
            <Button startIcon={<Icon as={Save} />} type="submit" loading={isSubmitting}>Save Changes</Button>
          </FormActions>
        </Show>
      </Form>
    </Stack>
  )
}
