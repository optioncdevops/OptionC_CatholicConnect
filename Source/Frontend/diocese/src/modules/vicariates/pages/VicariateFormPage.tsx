import { useState } from 'react'
import { Save, X } from 'lucide-react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { useNavigate, useParams } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Form, FormActions, FormGrid, FormSection, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/form'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, PageSpinner, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { VicariateParishGrid } from '@modules/parishes/components/VicariateParishGrid'
import { useSaveVicariate, useVicariate, useVicariateOptions } from '../hooks/useVicariates'
import { emptyVicariate, toFormValues, toInput, vicariateSchema, type VicariateFormValues } from '../schema'

/** Add (`/vicariates/new`) and edit (`/vicariates/:id/edit`) a vicariate (legacy `/add-vicariate-profile[/:id]`). */
export default function VicariateFormPage() {
  const params = useParams()
  const id = params.id ? Number(params.id) : undefined
  const navigate = useNavigate()
  const access = useFeatureAccess('/vicariates')
  const parishAccess = useFeatureAccess('/parishes')
  const existing = useVicariate(id)
  const options = useVicariateOptions()
  const save = useSaveVicariate(id)
  const pageTitle = id ? 'Edit Vicariate Details' : 'Add Vicariate Details'
  const [formError, setFormError] = useState<string>()

  const { control, handleSubmit, formState: { isSubmitting } } = useForm<VicariateFormValues>({
    resolver: zodResolver(vicariateSchema),
    defaultValues: emptyVicariate(),
    values: existing.data ? toFormValues(existing.data) : undefined,
  })

  const submit = handleSubmit(async (values) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toInput(values, !id)))
      void navigate('/vicariates')
    } catch (e) {
      setFormError(errorMessage(e))
    }
  })

  if ((id && existing.isLoading) || options.isLoading) return <PageSpinner />
  if (id && existing.error) return <Alert tone="danger" title={pageTitle}>{errorMessage(existing.error)}</Alert>
  if (options.error) return <Alert tone="danger" title={pageTitle}>{errorMessage(options.error)}</Alert>
  const { vicars = [], isAutoCode = false } = options.data ?? {}
  const showCode = Boolean(id) || !isAutoCode

  return (
    <Stack gap={6}>
      <PageHeader title={pageTitle} breadcrumbs={[{ label: 'Home', to: '/' }, { label: 'Vicariate Details', to: '/vicariates' }, { label: id ? 'Edit' : 'New' }]} />
      <Form onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={pageTitle}>
        <FormSection title="Basic Information" description={isAutoCode && !id ? 'The Id is generated when the vicariate is saved.' : undefined}>
          <FormGrid>
            <Show when={showCode}>
              <FormTextField control={control} name="code" label="Id" required={!id} disabled={Boolean(id)} maxLength={20} />
            </Show>
            <FormTextField control={control} name="name" label="Name" required maxLength={100} />
            <FormSelect control={control} name="vicarId" label="Vicar General" required placeholder="Select a pastor" options={vicars.map((vicar) => ({ value: String(vicar.id), label: vicar.name }))} />
            <FormTextField control={control} name="startedOn" label="Start Date" type="date" required />
            <FormTextField control={control} name="establishedOn" label="Establishment Date" type="date" required />
          </FormGrid>
        </FormSection>

        <FormSection title="Contact Details">
          <FormGrid cols={3}>
            <FormTextField control={control} name="mobile" label="Mobile Number" type="tel" required placeholder="(555) 555-5555" maxLength={14} />
            <FormTextField control={control} name="landline" label="Phone (Landline)" type="tel" maxLength={20} />
            <FormTextField control={control} name="email" label="Email" type="email" required maxLength={50} />
          </FormGrid>
        </FormSection>

        <FormSection title="Notes">
          <FormSpan><FormTextarea control={control} name="notes" label="Notes" rows={5} /></FormSpan>
        </FormSection>

        <Show when={id && parishAccess.canRead}>
          <FormSection title="Parish Details">
            <VicariateParishGrid vicariateId={id ?? 0} title={pageTitle} />
          </FormSection>
        </Show>

        <FormActions>
          <Button startIcon={<Icon as={X} />} variant="outline" onClick={() => { void navigate('/vicariates') }}>Cancel</Button>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} type="submit" loading={isSubmitting}>{id ? 'Save Changes' : 'Save'}</Button>
          </Show>
        </FormActions>
      </Form>
    </Stack>
  )
}
